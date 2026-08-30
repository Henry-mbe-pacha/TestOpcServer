using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace TestServerJanitza;

// Henry: MODIFIED 2026-08-06 — restore the historical PowerShell SerialPort worker for direct
// SEHO commissioning. This is the version family which recorded raw 2B bytes from SEHO.
sealed class SehoRs232TestConfig
{
    public string PortName { get; init; } = "";
    public int BaudRate { get; init; } = 9600;
    public string Program { get; init; } = "";
    public string TagId { get; init; } = "";
    // Henry: MODIFIED 2026-08-18 — final SEHO code is TAG_ID.SMprog with seven characters.
    public int ProgramFixedLength { get; init; } = 7;
    public int StartTimeoutMs { get; init; } = 30000;
    public int ResultTimeoutMs { get; init; } = 30000;
    public bool DtrEnable { get; init; }
    public bool RtsEnable { get; init; }
}

sealed class SehoRs232DirectTestHost : IDisposable
{
    // Henry: MODIFIED 2026-08-17 — SEHO no longer sends RS232 2/3 after the Fluxer start.
    // A test is complete once '+' is received and the final programme/tag frame has been written.
    private enum TestState { Idle, WaitingForStart, ProgramSent, Failed }

    private readonly object syncRoot = new();
    private readonly SehoRs232TestConfig config;
    private readonly string scriptPath;
    private Process? workerProcess;
    private TestState state = TestState.Idle;
    private CancellationTokenSource? timeoutCancellation;

    public SehoRs232DirectTestHost(SehoRs232TestConfig config)
    {
        this.config = config;
        scriptPath = Path.Combine(Path.GetTempPath(), $"janitza-seho-direct-{SanitizeFileName(config.PortName)}.ps1");
    }

    public bool Start(out string message) => BeginCycle("START", out message);
    public bool Restart(out string message) => BeginCycle("RESTART", out message);

    private bool BeginCycle(string action, out string message)
    {
        lock (syncRoot)
        {
            CancelTimeout();
            if (!EnsureWorkerStarted(out message))
            {
                state = TestState.Failed;
                Report($"{action} failed state={state}: {message}");
                return false;
            }

            try
            {
                if (!TryBuildPayload(out string payloadText, out string payloadError))
                {
                    state = TestState.Failed;
                    message = payloadError;
                    Report($"{action} failed state={state}: {message}");
                    return false;
                }
                workerProcess!.StandardInput.WriteLine("RESET");
                workerProcess.StandardInput.Flush();
                state = TestState.WaitingForStart;
                StartTimeout(config.StartTimeoutMs, TestState.WaitingForStart, "START '+' (raw hex 2B)");
                message = $"{config.PortName}@{config.BaudRate}; program={config.Program}; tag={config.TagId}; waiting for START '+'";
                Report($"{action} state={state} port={config.PortName}@{config.BaudRate} expectedStart=2B payloadTextBytes={Encoding.ASCII.GetByteCount(payloadText)} wireBytes={Encoding.ASCII.GetByteCount(payloadText) + 2}");
                return true;
            }
            catch (Exception ex)
            {
                state = TestState.Failed;
                message = $"cannot reset PowerShell worker: {ex.Message}";
                Report($"{action} failed state={state}: {message}");
                return false;
            }
        }
    }

    private bool EnsureWorkerStarted(out string message)
    {
        message = "";
        if (workerProcess is { HasExited: false }) return true;

        try
        {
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
                message = "PowerShell worker could not start";
                return false;
            }

            workerProcess.OutputDataReceived += (_, eventArgs) =>
            {
                if (!string.IsNullOrWhiteSpace(eventArgs.Data)) HandleWorkerOutput(eventArgs.Data);
            };
            workerProcess.ErrorDataReceived += (_, eventArgs) =>
            {
                if (!string.IsNullOrWhiteSpace(eventArgs.Data)) Report($"worker error {eventArgs.Data}");
            };
            workerProcess.BeginOutputReadLine();
            workerProcess.BeginErrorReadLine();
            Thread.Sleep(400);
            if (workerProcess.HasExited)
            {
                message = "PowerShell worker exited immediately";
                return false;
            }

            message = $"{config.PortName}@{config.BaudRate} worker opened";
            Report($"worker active port={config.PortName}@{config.BaudRate} DTR={config.DtrEnable} RTS={config.RtsEnable}");
            return true;
        }
        catch (Exception ex)
        {
            message = ex.Message;
            return false;
        }
    }

    // Henry: MODIFIED 2026-08-06 — Register-ObjectEvent/Timer only fired its RX callback when
    // the main thread yielded back to the PowerShell event queue, which barely happened while
    // blocked on Console.In.ReadLine(). A first fix replaced it with BytesToRead polling plus
    // Console.In.ReadLineAsync()/IsCompleted for commands — but a local COM15<->COM16 test with
    // per-iteration markers proved BytesToRead itself works fine (iter=1 completed cleanly) and
    // the hang is the SECOND ReadLineAsync() call issued right after RESET, which never
    // returns and never throws (known Console.In.ReadLineAsync() re-entry issue in Windows
    // PowerShell on redirected stdin). Fix: stop calling ReadLineAsync() at all. A dedicated
    // background runspace only reads stdin with a plain blocking ReadLine() and pushes lines
    // into a thread-safe queue; it never touches $port, so the main loop remains the sole
    // reader/writer of the serial port (no race with RESET's DiscardInBuffer).
    private static string BuildWorkerScript(SehoRs232TestConfig config)
    {
        string portName = EscapePowerShell(config.PortName);
        // Henry: MODIFIED 2026-08-18 — the test wire payload exactly mirrors PaVis PRG_TAG:
        // STX + 7-character TAG_ID.SMprog + '-' + fixed RFID TagId + ETX.
        string payloadText = EscapePowerShell(config.Program + "-" + config.TagId);
        string dtr = config.DtrEnable ? "$true" : "$false";
        string rts = config.RtsEnable ? "$true" : "$false";
        return $$"""
$ErrorActionPreference = 'Stop'
$port = New-Object System.IO.Ports.SerialPort '{{portName}}',{{config.BaudRate}},'None',8,'One'
$port.Handshake = 'None'
$port.DtrEnable = {{dtr}}
$port.RtsEnable = {{rts}}
$port.ReadTimeout = 250
$port.WriteTimeout = 1000
$port.Open()
[Console]::Out.WriteLine('OPEN {{portName}}@{{config.BaudRate}}')

# Henry: stdin-only background runspace. It never references $port — it only calls
# Console.In.ReadLine() (blocking, on its own thread) and enqueues each line. The main loop
# below is the only code that ever touches $port.
$cmdQueue = [System.Collections.Concurrent.ConcurrentQueue[string]]::new()
$stdinRunspace = [runspacefactory]::CreateRunspace()
$stdinRunspace.Open()
$stdinRunspace.SessionStateProxy.SetVariable('cmdQueue', $cmdQueue)
$stdinShell = [powershell]::Create()
$stdinShell.Runspace = $stdinRunspace
$stdinShell.AddScript({
  while ($true) {
    $l = [Console]::In.ReadLine()
    if ($null -eq $l) { $cmdQueue.Enqueue('QUIT'); break }
    $cmdQueue.Enqueue($l)
    if ($l -eq 'QUIT') { break }
  }
}) | Out-Null
$stdinHandle = $stdinShell.BeginInvoke()

$lastHeartbeat = Get-Date
try {
  while ($true) {
    try {
      $btr = $port.BytesToRead
      if ($btr -gt 0) {
        $buffer = New-Object byte[] $btr
        $read = $port.Read($buffer, 0, $buffer.Length)
        if ($read -gt 0) {
          [Console]::Out.WriteLine('RX hex=' + [BitConverter]::ToString($buffer, 0, $read))
          [Console]::Out.Flush()
        }
      }
      # Henry: was silently swallowing IOException here (a known .NET SerialPort/com0com
      # incompatibility on some IOCTLs); log it instead so a client-side failure is visible
      # in sim_diagnostics.log rather than looking like "no bytes ever arrived".
    } catch [System.IO.IOException] {
      [Console]::Out.WriteLine('RXERR IOException on BytesToRead/Read: ' + $_.Exception.Message)
    } catch { [Console]::Out.WriteLine('RXERR ' + $_.Exception.Message) }

    # Henry: heartbeat every ~2s proves the loop is alive and actually polling BytesToRead,
    # instead of just trusting silence during the 60s START wait.
    if (((Get-Date) - $lastHeartbeat).TotalMilliseconds -ge 2000) {
      try { [Console]::Out.WriteLine("HB IsOpen=$($port.IsOpen) BytesToRead=$($port.BytesToRead)") }
      catch { [Console]::Out.WriteLine('HB ERR ' + $_.Exception.Message) }
      $lastHeartbeat = Get-Date
    }

    $line = $null
    if ($cmdQueue.TryDequeue([ref]$line)) {
      if ($null -eq $line -or $line -eq 'QUIT') { break }
      if ($line -eq 'RESET') {
        $port.DiscardInBuffer(); $port.DiscardOutBuffer(); [Console]::Out.WriteLine('RESET')
      }
      if ($line -eq 'SEND_PROGRAM') {
        $payload = [byte[]](0x02) + [System.Text.Encoding]::ASCII.GetBytes('{{payloadText}}') + [byte[]](0x03)
        $port.BaseStream.Write($payload, 0, $payload.Length)
        $port.BaseStream.Flush()
        [Console]::Out.WriteLine('TX hex=' + [BitConverter]::ToString($payload))
      }
    }

    Start-Sleep -Milliseconds 15
  }
} finally {
  try { $stdinShell.Stop() } catch {}
  try { $stdinShell.Dispose() } catch {}
  try { $stdinRunspace.Close() } catch {}
  try { if ($port.IsOpen) { $port.Close() } } catch {}
  [Console]::Out.WriteLine('CLOSED')
}
""";
    }

    private void HandleWorkerOutput(string line)
    {
        lock (syncRoot)
        {
            Report($"worker {line}");
            if (!line.StartsWith("RX hex=", StringComparison.OrdinalIgnoreCase)) return;
            string hex = line.Substring("RX hex=".Length).Replace("-", "");

            if (state == TestState.WaitingForStart && hex.Contains("2B", StringComparison.OrdinalIgnoreCase))
            {
                CancelTimeout();
                workerProcess!.StandardInput.WriteLine("SEND_PROGRAM");
                workerProcess.StandardInput.Flush();
                state = TestState.ProgramSent;
                Report($"START detected in worker frame hex={hex}; final PRG_TAG payload requested; no RS232 2/3 reply is expected");
            }
        }
    }

    private void StartTimeout(int milliseconds, TestState expectedState, string waitingFor)
    {
        timeoutCancellation = new CancellationTokenSource();
        CancellationToken token = timeoutCancellation.Token;
        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(milliseconds, token).ConfigureAwait(false);
                lock (syncRoot)
                {
                    if (state == expectedState) { state = TestState.Failed; Report($"TIMEOUT waitingFor={waitingFor} timeoutMs={milliseconds}"); }
                }
            }
            catch (OperationCanceledException) { }
        });
    }

    private void CancelTimeout()
    {
        timeoutCancellation?.Cancel();
        timeoutCancellation?.Dispose();
        timeoutCancellation = null;
    }

    // Henry: ADDED 2026-08-17 — fail the isolated simulator cleanly when Base.xml cannot create
    // the agreed fixed wire message, instead of accidentally testing a different protocol.
    private bool TryBuildPayload(out string payloadText, out string error)
    {
        payloadText = config.Program + "-" + config.TagId;
        if (config.ProgramFixedLength <= 0)
        {
            error = "Base.xml ProgramFixedLength must be greater than zero";
            return false;
        }
        if (config.Program.Length != config.ProgramFixedLength)
        {
            error = $"Base.xml Program has {config.Program.Length} instead of {config.ProgramFixedLength} characters";
            return false;
        }
        if (config.TagId.Length != 8)
        {
            error = $"Base.xml TagId has {config.TagId.Length} instead of 8 characters";
            return false;
        }
        error = "";
        return true;
    }

    public void Dispose()
    {
        lock (syncRoot)
        {
            CancelTimeout();
            if (workerProcess is null) return;
            try
            {
                if (!workerProcess.HasExited)
                {
                    workerProcess.StandardInput.WriteLine("QUIT");
                    workerProcess.StandardInput.Flush();
                    if (!workerProcess.WaitForExit(1500)) workerProcess.Kill(entireProcessTree: true);
                }
            }
            catch { try { if (!workerProcess.HasExited) workerProcess.Kill(entireProcessTree: true); } catch { } }
            finally { workerProcess.Dispose(); workerProcess = null; }
        }
    }

    private void Report(string message)
    {
        string line = $"SEHO RS232 DIRECT {message}";
        Program.WriteDiagnostics(line);
        Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {line}");
    }

    private static string EscapePowerShell(string value) => value.Replace("'", "''");
    private static string SanitizeFileName(string value)
    {
        char[] invalidCharacters = Path.GetInvalidFileNameChars();
        var builder = new StringBuilder(value.Length);
        foreach (char character in value) builder.Append(Array.IndexOf(invalidCharacters, character) >= 0 ? '_' : character);
        return builder.ToString();
    }
}
