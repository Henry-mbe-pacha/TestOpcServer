using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TestServerJanitza
{
    sealed class SmSerialPortConfig
    {
        public int TransportIndex { get; init; }
        public string PortName { get; init; } = "";
        public int BaudRate { get; init; } = 9600;
    }

    // Henry: ADDED 2026-08-26 - return the values actually received from PaVis. The RFID token
    // used by the simulator can differ from the MariaDB TAG_ID resolved and sent by the LS.
    sealed class SmModernPayloadResult
    {
        public bool Success { get; init; }
        public string Message { get; init; } = "";
        public string Program { get; init; } = "";
        public string TagId { get; init; } = "";
    }

    sealed class SolderMachineSerialHost : IDisposable
    {
        private readonly Dictionary<int, SmSerialPortSession> sessionsByTransport;

        public SolderMachineSerialHost(IEnumerable<SmSerialPortConfig> configs)
        {
            sessionsByTransport = configs
                .GroupBy(x => x.TransportIndex)
                .ToDictionary(
                    x => x.Key,
                    x => new SmSerialPortSession(x.Last()));
        }

        public bool IsConfigured(int transportIndex)
            => sessionsByTransport.ContainsKey(transportIndex);

        // Henry: Start each configured SEHO serial worker when the simulator starts, so the
        // simulated machine keeps its COM port open and is ready before PaVis sends its frame.
        public IReadOnlyList<string> StartAll()
        {
            var messages = new List<string>();

            foreach (var pair in sessionsByTransport.OrderBy(x => x.Key))
            {
                bool started = pair.Value.TryStart(out var details);
                messages.Add($"transport {pair.Key}: {(started ? "ready" : "failed")} - {details}");
            }

            return messages;
        }

        // Henry: ADDED 2026-08-25 - automatic Janitza cycles use the final SEHO protocol only.
        // Arm payload validation before sending '+' so a fast LS response cannot be missed.
        public bool TryBeginModernCycle(int transportIndex, out string message)
        {
            if (!sessionsByTransport.TryGetValue(transportIndex, out var session))
            {
                message = $"no SM serial config for transport {transportIndex}";
                return false;
            }

            return session.TryBeginModernCycle(out message);
        }

        public Task<SmModernPayloadResult> WaitForModernPayloadAsync(int transportIndex, int timeoutMs)
        {
            if (!sessionsByTransport.TryGetValue(transportIndex, out var session))
            {
                return Task.FromResult(new SmModernPayloadResult
                {
                    Success = false,
                    Message = $"no SM serial config for transport {transportIndex}"
                });
            }

            return session.WaitForModernPayloadAsync(timeoutMs);
        }

        public void Dispose()
        {
            foreach (var session in sessionsByTransport.Values)
            {
                session.Dispose();
            }
        }

        private sealed class SmSerialPortSession : IDisposable
        {
            private readonly object syncRoot = new();
            private readonly SmSerialPortConfig config;
            private readonly string scriptPath;
            private Process? workerProcess;
            private readonly List<byte> receivedBytes = new();
            private TaskCompletionSource<SmModernPayloadResult>? modernPayloadCompletion;

            public SmSerialPortSession(SmSerialPortConfig config)
            {
                this.config = config;
                scriptPath = Path.Combine(
                    Path.GetTempPath(),
                    $"janitza-sm-serial-{config.TransportIndex}-{SanitizeFileName(config.PortName)}.ps1");
            }

            public bool TryBeginModernCycle(out string message)
            {
                lock (syncRoot)
                {
                    if (!EnsureWorkerStarted(out message)) return false;

                    try
                    {
                        // Henry: Clear stale bytes from a previous aborted cycle before arming
                        // reception of the LS-resolved programme/TAG frame.
                        receivedBytes.Clear();
                        modernPayloadCompletion = new TaskCompletionSource<SmModernPayloadResult>(TaskCreationOptions.RunContinuationsAsynchronously);
                        workerProcess!.StandardInput.WriteLine("RESET");
                        workerProcess.StandardInput.WriteLine("SEND_START");
                        workerProcess.StandardInput.Flush();
                        message = $"{config.PortName}@{config.BaudRate} <= '+'; waiting for PRG_TAG from LS";
                        return true;
                    }
                    catch (Exception ex)
                    {
                        modernPayloadCompletion?.TrySetResult(new SmModernPayloadResult
                        {
                            Success = false,
                            Message = $"START send failed: {ex.Message}"
                        });
                        message = $"{config.PortName}@{config.BaudRate} failed: {ex.Message}";
                        return false;
                    }
                }
            }

            public async Task<SmModernPayloadResult> WaitForModernPayloadAsync(int timeoutMs)
            {
                Task<SmModernPayloadResult>? payloadTask;
                lock (syncRoot) payloadTask = modernPayloadCompletion?.Task;

                if (payloadTask is null)
                {
                    return new SmModernPayloadResult { Success = false, Message = "modern SEHO cycle was not armed" };
                }

                Task completedTask = await Task.WhenAny(payloadTask, Task.Delay(Math.Max(1, timeoutMs))).ConfigureAwait(false);
                if (completedTask != payloadTask)
                {
                    return new SmModernPayloadResult
                    {
                        Success = false,
                        Message = $"timeout after {timeoutMs} ms waiting for STX+programme+'-'+TagId+ETX"
                    };
                }

                return await payloadTask.ConfigureAwait(false);
            }

            // Henry: Reuse the existing persistent serial worker without sending a SEHO signal.
            // This separates opening/listening on the COM port from the later F5/F6/F7 commands.
            public bool TryStart(out string message)
            {
                lock (syncRoot)
                {
                    return EnsureWorkerStarted(out message);
                }
            }

            private bool EnsureWorkerStarted(out string message)
            {
                message = "";

                if (workerProcess is { HasExited: false })
                {
                    return true;
                }

                try
                {
                    // Henry: The simulator must keep the paired COM port open and actively read incoming
                    // bytes, otherwise PaVis Write() can time out because the other side never consumes data.
                    File.WriteAllText(scriptPath, BuildWorkerScript(config), Encoding.UTF8);

                    var startInfo = new ProcessStartInfo
                    {
                        FileName = "powershell",
                        Arguments = "-NoProfile -ExecutionPolicy Bypass -File \"" + scriptPath.Replace("\"", "\"\"") + "\"",
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        RedirectStandardInput = true,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true
                    };

                    workerProcess = Process.Start(startInfo);
                    if (workerProcess is null)
                    {
                        message = $"{config.PortName}@{config.BaudRate} failed: PowerShell worker not started";
                        return false;
                    }

                    workerProcess.OutputDataReceived += (_, e) =>
                    {
                        if (!string.IsNullOrWhiteSpace(e.Data))
                        {
                            Program.WriteDiagnostics($"SM serial worker {config.PortName} OUT {e.Data}");
                            HandleWorkerOutput(e.Data);
                        }
                    };
                    workerProcess.ErrorDataReceived += (_, e) =>
                    {
                        if (!string.IsNullOrWhiteSpace(e.Data))
                        {
                            Program.WriteDiagnostics($"SM serial worker {config.PortName} ERR {e.Data}");
                        }
                    };
                    workerProcess.BeginOutputReadLine();
                    workerProcess.BeginErrorReadLine();

                    System.Threading.Thread.Sleep(400);
                    if (workerProcess.HasExited)
                    {
                        message = $"{config.PortName}@{config.BaudRate} failed: worker exited immediately";
                        return false;
                    }

                    Program.WriteDiagnostics($"SM serial worker active {config.PortName}@{config.BaudRate}");
                    return true;
                }
                catch (Exception ex)
                {
                    message = $"{config.PortName}@{config.BaudRate} failed: {ex.Message}";
                    return false;
                }
            }

            // Henry: ADDED 2026-08-25 - reconstruct the binary frame even when SerialPort splits
            // it across multiple reads, then validate the programme/TAG contract used by the LS.
            private void HandleWorkerOutput(string line)
            {
                const string hexMarker = "hex=";
                int hexStart = line.IndexOf(hexMarker, StringComparison.OrdinalIgnoreCase);
                if (hexStart < 0) return;
                hexStart += hexMarker.Length;
                int hexEnd = line.IndexOf(" ascii=", hexStart, StringComparison.OrdinalIgnoreCase);
                string hex = (hexEnd >= 0 ? line.Substring(hexStart, hexEnd - hexStart) : line.Substring(hexStart)).Trim();

                byte[] chunk;
                try
                {
                    chunk = hex.Split('-', StringSplitOptions.RemoveEmptyEntries)
                        .Select(value => Convert.ToByte(value, 16))
                        .ToArray();
                }
                catch (Exception ex)
                {
                    lock (syncRoot)
                    {
                        modernPayloadCompletion?.TrySetResult(new SmModernPayloadResult
                        {
                            Success = false,
                            Message = $"invalid worker hex output: {ex.Message}"
                        });
                    }
                    return;
                }

                lock (syncRoot)
                {
                    receivedBytes.AddRange(chunk);
                    int stxIndex = receivedBytes.IndexOf(0x02);
                    if (stxIndex < 0)
                    {
                        if (receivedBytes.Count > 256) receivedBytes.Clear();
                        return;
                    }
                    if (stxIndex > 0) receivedBytes.RemoveRange(0, stxIndex);

                    int etxIndex = receivedBytes.IndexOf(0x03, 1);
                    if (etxIndex < 0) return;

                    string payload = Encoding.ASCII.GetString(receivedBytes.Skip(1).Take(etxIndex - 1).ToArray());
                    receivedBytes.RemoveRange(0, etxIndex + 1);
                    int separatorIndex = payload.LastIndexOf('-');
                    if (separatorIndex <= 0 || separatorIndex >= payload.Length - 1)
                    {
                        modernPayloadCompletion?.TrySetResult(new SmModernPayloadResult
                        {
                            Success = false,
                            Message = $"invalid PRG_TAG payload '{payload}'"
                        });
                        return;
                    }

                    string program = payload.Substring(0, separatorIndex);
                    string tagId = payload.Substring(separatorIndex + 1);
                    if (string.IsNullOrWhiteSpace(program) || string.IsNullOrWhiteSpace(tagId))
                    {
                        modernPayloadCompletion?.TrySetResult(new SmModernPayloadResult
                        {
                            Success = false,
                            Message = $"empty programme or TagId in PRG_TAG payload '{payload}'"
                        });
                        return;
                    }

                    // Henry: The LS resolves the raw RFID into tag_db.TAG_ID before transmitting.
                    // Validate framing/content here, but never compare it with the raw scanner token.
                    modernPayloadCompletion?.TrySetResult(new SmModernPayloadResult
                    {
                        Success = true,
                        Program = program,
                        TagId = tagId,
                        Message = $"program={program}; TagId={tagId}; frame=STX+PRG+'-'+TAG+ETX"
                    });
                }
            }

            public void Dispose()
            {
                lock (syncRoot)
                {
                    if (workerProcess is null)
                    {
                        return;
                    }

                    try
                    {
                        if (!workerProcess.HasExited)
                        {
                            workerProcess.StandardInput.WriteLine("QUIT");
                            workerProcess.StandardInput.Flush();
                            if (!workerProcess.WaitForExit(1500))
                            {
                                workerProcess.Kill(entireProcessTree: true);
                            }
                        }
                    }
                    catch
                    {
                        try
                        {
                            if (!workerProcess.HasExited)
                            {
                                workerProcess.Kill(entireProcessTree: true);
                            }
                        }
                        catch
                        {
                        }
                    }
                    finally
                    {
                        workerProcess.Dispose();
                        workerProcess = null;
                    }
                }
            }

            private static string BuildWorkerScript(SmSerialPortConfig config)
            {
                string portName = EscapePowerShell(config.PortName);
                string baudRate = config.BaudRate.ToString();

                return
                    "$ErrorActionPreference = 'Stop'\n" +
                    "$port = New-Object System.IO.Ports.SerialPort '" + portName + "'," + baudRate + ",'None',8,'One'\n" +
                    "$port.Handshake = 'None'\n" +
                    "$port.ReadTimeout = 250\n" +
                    "$port.WriteTimeout = 1000\n" +
                    "$port.Open()\n" +
                    "[Console]::Out.WriteLine('OPEN " + portName + "@" + baudRate + "')\n" +
                    // Henry: FIXED 2026-08-26 - repeated ReadLineAsync calls on redirected stdin can
                    // hang after RESET in Windows PowerShell. A background runspace now owns only the
                    // blocking stdin read while this main loop remains the sole COM reader/writer.
                    "$cmdQueue = [System.Collections.Concurrent.ConcurrentQueue[string]]::new()\n" +
                    "$stdinRunspace = [runspacefactory]::CreateRunspace()\n" +
                    "$stdinRunspace.Open()\n" +
                    "$stdinRunspace.SessionStateProxy.SetVariable('cmdQueue', $cmdQueue)\n" +
                    "$stdinShell = [powershell]::Create()\n" +
                    "$stdinShell.Runspace = $stdinRunspace\n" +
                    "$stdinShell.AddScript({\n" +
                    "    while ($true) {\n" +
                    "        $command = [Console]::In.ReadLine()\n" +
                    "        if ($null -eq $command) { $cmdQueue.Enqueue('QUIT'); break }\n" +
                    "        $cmdQueue.Enqueue($command)\n" +
                    "        if ($command -eq 'QUIT') { break }\n" +
                    "    }\n" +
                    "}) | Out-Null\n" +
                    "$stdinHandle = $stdinShell.BeginInvoke()\n" +
                    "try {\n" +
                    "    while ($true) {\n" +
                    "        try {\n" +
                    "            if ($port.BytesToRead -gt 0) {\n" +
                    "                $buffer = New-Object byte[] $port.BytesToRead\n" +
                    "                $read = $port.Read($buffer, 0, $buffer.Length)\n" +
                    "                if ($read -gt 0) {\n" +
                    "                    $hex = [BitConverter]::ToString($buffer, 0, $read)\n" +
                    "                    $chars = New-Object System.Collections.Generic.List[string]\n" +
                    "                    for ($i = 0; $i -lt $read; $i++) {\n" +
                    "                        if ($buffer[$i] -ge 32 -and $buffer[$i] -le 126) { $chars.Add([char]$buffer[$i]) } else { $chars.Add('.') }\n" +
                    "                    }\n" +
                    "                    $ascii = [string]::Concat($chars.ToArray())\n" +
                    "                    [Console]::Out.WriteLine('RX bytes=' + $read + ' hex=' + $hex + ' ascii=' + $ascii)\n" +
                    "                }\n" +
                    "            }\n" +
                    "        } catch {\n" +
                    "            [Console]::Out.WriteLine('RXERR ' + $_.Exception.Message)\n" +
                    "        }\n" +
                    "        $line = $null\n" +
                    "        if ($cmdQueue.TryDequeue([ref]$line)) {\n" +
                    "            if ($null -eq $line -or $line -eq 'QUIT') { [Console]::Out.WriteLine('QUIT'); break }\n" +
                    "            if ($line -eq 'RESET') {\n" +
                    "                $port.DiscardInBuffer(); $port.DiscardOutBuffer(); [Console]::Out.WriteLine('RESET')\n" +
                    "            } elseif ($line -eq 'SEND_START') {\n" +
                    "                $payload = [byte[]](0x2B)\n" +
                    "                $port.Write($payload, 0, $payload.Length)\n" +
                    "                [Console]::Out.WriteLine('TX START + (0x2B)')\n" +
                    "            } else {\n" +
                    "                [Console]::Out.WriteLine('IGNORED ' + $line)\n" +
                    "            }\n" +
                    "        }\n" +
                    "        Start-Sleep -Milliseconds 15\n" +
                    "    }\n" +
                    "} finally {\n" +
                    "    try { $stdinShell.Stop() } catch {}\n" +
                    "    try { $stdinShell.Dispose() } catch {}\n" +
                    "    try { $stdinRunspace.Close() } catch {}\n" +
                    "    try { if ($port.IsOpen) { $port.Close() } } catch {}\n" +
                    "    [Console]::Out.WriteLine('CLOSED " + portName + "')\n" +
                    "}\n";
            }

            private static string EscapePowerShell(string value)
                => value.Replace("'", "''");

            private static string SanitizeFileName(string value)
            {
                var invalidChars = Path.GetInvalidFileNameChars();
                var builder = new StringBuilder(value.Length);
                foreach (var c in value)
                {
                    builder.Append(invalidChars.Contains(c) ? '_' : c);
                }
                return builder.ToString();
            }
        }
    }
}
