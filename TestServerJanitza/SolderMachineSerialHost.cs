using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;

namespace TestServerJanitza
{
    sealed class SmSerialPortConfig
    {
        public int TransportIndex { get; init; }
        public string PortName { get; init; } = "";
        public int BaudRate { get; init; } = 9600;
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

        public bool TrySendSignal(int transportIndex, int signalValue, out string message)
        {
            message = "";

            if (!sessionsByTransport.TryGetValue(transportIndex, out var session))
            {
                message = $"no SM serial config for transport {transportIndex}";
                return false;
            }

            if (signalValue < 1 || signalValue > 3)
            {
                message = $"unsupported SM signal {signalValue}";
                return false;
            }

            return session.TrySendSignal(signalValue, out message);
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

            public SmSerialPortSession(SmSerialPortConfig config)
            {
                this.config = config;
                scriptPath = Path.Combine(
                    Path.GetTempPath(),
                    $"janitza-sm-serial-{config.TransportIndex}-{SanitizeFileName(config.PortName)}.ps1");
            }

            public bool TrySendSignal(int signalValue, out string message)
            {
                lock (syncRoot)
                {
                    if (!EnsureWorkerStarted(out message))
                    {
                        return false;
                    }

                    try
                    {
                        workerProcess!.StandardInput.WriteLine($"SEND {signalValue}");
                        workerProcess.StandardInput.Flush();
                        message = $"{config.PortName}@{config.BaudRate} <= {signalValue}";
                        return true;
                    }
                    catch (Exception ex)
                    {
                        message = $"{config.PortName}@{config.BaudRate} failed: {ex.Message}";
                        return false;
                    }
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
                    "$timer = New-Object System.Timers.Timer 100\n" +
                    "$timer.AutoReset = $true\n" +
                    "$subscription = Register-ObjectEvent -InputObject $timer -EventName Elapsed -Action {\n" +
                    "    try {\n" +
                    "        if ($port.BytesToRead -gt 0) {\n" +
                    "            $buffer = New-Object byte[] $port.BytesToRead\n" +
                    "            $read = $port.Read($buffer, 0, $buffer.Length)\n" +
                    "            if ($read -gt 0) {\n" +
                    "                $hex = [BitConverter]::ToString($buffer, 0, $read)\n" +
                    "                $chars = New-Object System.Collections.Generic.List[string]\n" +
                    "                for ($i = 0; $i -lt $read; $i++) {\n" +
                    "                    if ($buffer[$i] -ge 32 -and $buffer[$i] -le 126) { $chars.Add([char]$buffer[$i]) } else { $chars.Add('.') }\n" +
                    "                }\n" +
                    "                $ascii = [string]::Concat($chars.ToArray())\n" +
                    "                [Console]::Out.WriteLine('RX bytes=' + $read + ' hex=' + $hex + ' ascii=' + $ascii)\n" +
                    "            }\n" +
                    "        }\n" +
                    "    } catch {\n" +
                    "        [Console]::Out.WriteLine('RXERR ' + $_.Exception.Message)\n" +
                    "    }\n" +
                    "}\n" +
                    "$timer.Start()\n" +
                    "try {\n" +
                    "    while ($true) {\n" +
                    "        $line = [Console]::In.ReadLine()\n" +
                    "        if ($null -eq $line) { break }\n" +
                    "        if ($line -eq 'QUIT') { [Console]::Out.WriteLine('QUIT'); break }\n" +
                    "        if ($line -match '^SEND\\s+([123])$') {\n" +
                    "            $payload = [System.Text.Encoding]::ASCII.GetBytes($Matches[1])\n" +
                    "            $port.BaseStream.Write($payload, 0, $payload.Length)\n" +
                    "            $port.BaseStream.Flush()\n" +
                    "            [Console]::Out.WriteLine('TX value=' + $Matches[1])\n" +
                    "            continue\n" +
                    "        }\n" +
                    "        [Console]::Out.WriteLine('IGNORED ' + $line)\n" +
                    "    }\n" +
                    "} finally {\n" +
                    "    try { $timer.Stop() } catch {}\n" +
                    "    try { if ($subscription) { Unregister-Event -SubscriptionId $subscription.Id } } catch {}\n" +
                    "    try { $timer.Dispose() } catch {}\n" +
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
