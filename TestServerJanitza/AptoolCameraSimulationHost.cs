using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace TestServerJanitza
{
    sealed class AptoolCameraSnapshot
    {
        public string StationName { get; init; } = "";
        public string CameraName { get; init; } = "";
        public bool Connected { get; init; }
        public DateTimeOffset? LastConnectUtc { get; init; }
        public string LastEvent { get; init; } = "idle";
        public string LastProgram { get; init; } = "-";
        public string LastError { get; init; } = "-";
        public bool ReadyForStart2 { get; init; }
    }

    sealed class AptoolCameraClientSimulator : IDisposable
    {
        private readonly AptoolCameraStationConfig config;
        private readonly CancellationTokenSource lifetimeCts = new();
        private readonly object stateLock = new();

        private TcpClient? client;
        private Task? workerTask;
        private DateTimeOffset? lastConnectUtc;
        private string lastEvent = "idle";
        private string lastProgram = "-";
        private string lastError = "-";
        private bool readyForStart2;
        private bool connected;
        private readonly string traceLogPath;

        public AptoolCameraClientSimulator(AptoolCameraStationConfig config)
        {
            this.config = config;
            traceLogPath = Path.Combine(AppContext.BaseDirectory, $"AptoolCamTrace_{config.StationName}.log");
            TryWriteTrace("trace-start");
        }

        public string StationName => config.StationName;
        public string CameraName => config.CameraName;

        public void Start()
            => workerTask ??= Task.Run(() => RunAsync(lifetimeCts.Token));

        public async Task StopAsync()
        {
            lifetimeCts.Cancel();
            CloseClient();

            try
            {
                if (workerTask is not null)
                {
                    await workerTask.ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException)
            {
            }
            finally
            {
                CloseClient();
            }
        }

        public AptoolCameraSnapshot Snapshot()
        {
            lock (stateLock)
            {
                return new AptoolCameraSnapshot
                {
                    StationName = config.StationName,
                    CameraName = config.CameraName,
                    Connected = connected,
                    LastConnectUtc = lastConnectUtc,
                    LastEvent = lastEvent,
                    LastProgram = lastProgram,
                    LastError = lastError,
                    ReadyForStart2 = readyForStart2
                };
            }
        }

        public void ClearStart2Ready()
        {
            lock (stateLock)
            {
                readyForStart2 = false;
            }
        }

        public void Dispose()
        {
            lifetimeCts.Cancel();
            CloseClient();
            lifetimeCts.Dispose();
        }

        private async Task RunAsync(CancellationToken cancellationToken)
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    SetEvent("connecting");
                    TryWriteTrace($"connecting host={config.Host} port={config.Port} camera={config.CameraName} baseDir={AppContext.BaseDirectory}");
                    var tcpClient = new TcpClient();
                    await tcpClient.ConnectAsync(config.Host, config.Port, cancellationToken).ConfigureAwait(false);

                    lock (stateLock)
                    {
                        client = tcpClient;
                        connected = true;
                        lastConnectUtc = DateTimeOffset.UtcNow;
                        lastError = "-";
                        lastEvent = "online";
                        lastProgram = "-";
                    }
                    TryWriteTrace($"connected local={tcpClient.Client.LocalEndPoint} remote={tcpClient.Client.RemoteEndPoint}");

                    using var stream = tcpClient.GetStream();
                    using var aliveCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                    var aliveTask = RunAliveLoopAsync(stream, aliveCts.Token);

                    await SendControlAsync(stream, "LOGIN", cancellationToken).ConfigureAwait(false);
                    await Task.Delay(150, cancellationToken).ConfigureAwait(false);
                    await SendControlAsync(stream, "RUN", cancellationToken).ConfigureAwait(false);
                    await ReceiveLoopAsync(stream, cancellationToken).ConfigureAwait(false);

                    aliveCts.Cancel();
                    await aliveTask.ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    TryWriteTrace("stopped by cancellation");
                    break;
                }
                catch (Exception ex)
                {
                    TryWriteTrace($"error type={ex.GetType().Name} hresult=0x{ex.HResult:X8} message={ex.Message}");
                    if (ex is SocketException socketException)
                    {
                        TryWriteTrace($"socket-error code={socketException.SocketErrorCode} native={socketException.NativeErrorCode}");
                    }

                    SetError($"{ex.GetType().Name}: {ex.Message}");
                    await Task.Delay(2000, cancellationToken).ConfigureAwait(false);
                }
                finally
                {
                    TryWriteTrace("closing-client");
                    CloseClient();
                }
            }
        }

        private async Task RunAliveLoopAsync(NetworkStream stream, CancellationToken cancellationToken)
        {
            try
            {
                while (!cancellationToken.IsCancellationRequested)
                {
                    await Task.Delay(config.AliveIntervalMs, cancellationToken).ConfigureAwait(false);
                    await SendControlAsync(stream, "ALIVE", cancellationToken).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException)
            {
                TryWriteTrace("alive-loop canceled");
            }
            catch (Exception ex)
            {
                TryWriteTrace($"alive-loop error: {ex.Message}");
            }
        }

        private async Task ReceiveLoopAsync(NetworkStream stream, CancellationToken cancellationToken)
        {
            var buffer = new byte[4096];
            var receiveText = new StringBuilder();

            while (!cancellationToken.IsCancellationRequested)
            {
                int bytesRead = await stream.ReadAsync(buffer.AsMemory(0, buffer.Length), cancellationToken).ConfigureAwait(false);
                if (bytesRead == 0)
                {
                    TryWriteTrace("receive EOF from APtool camera server");
                    throw new IOException("APtool camera server closed the connection.");
                }

                string chunk = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                TryWriteTrace($"recv-chunk {chunk.Replace(Environment.NewLine, "\\n")}");
                receiveText.Append(chunk);
                while (TryExtractMessage(receiveText, out var rawMessage))
                {
                    TryWriteTrace($"recv-msg {rawMessage}");
                    await HandleRequestAsync(stream, rawMessage, cancellationToken).ConfigureAwait(false);
                }
            }
        }

        private async Task HandleRequestAsync(NetworkStream stream, string rawMessage, CancellationToken cancellationToken)
        {
            var parts = rawMessage.Split(';', StringSplitOptions.None);
            if (parts.Length < 4)
            {
                SetEvent($"ignored {rawMessage}");
                TryWriteTrace($"ignored malformed message: {rawMessage}");
                return;
            }

            // Henry: respond with full camera name (e.g. T1L1L_WPL1=PAP) — APtool filters on
            // splitMessage(1).Contains("PAP") and PaVis expects "=PAP" in the response name.
            string cameraName = config.CameraName;
            // Henry: Janitza/Göpel target is V3. Keep a small fallback for V10-shaped input so
            // the simulator remains tolerant while we align all callers on the same contract.
            string userId = "0";
            string program = "DMC lesen";

            if (parts.Length >= 5 && parts[1].StartsWith("WP=", StringComparison.OrdinalIgnoreCase))
            {
                userId = parts[2].StartsWith("U=", StringComparison.OrdinalIgnoreCase)
                    ? parts[2].Substring("U=".Length)
                    : parts[2];
                program = parts[3].StartsWith("PRG=", StringComparison.OrdinalIgnoreCase)
                    ? parts[3].Substring("PRG=".Length)
                    : parts[3];
            }
            else
            {
                userId = parts[2];
                string programToken = parts[3];
                program = programToken.StartsWith("PRG=", StringComparison.OrdinalIgnoreCase)
                    ? programToken.Substring("PRG=".Length)
                    : programToken;
            }

            lock (stateLock)
            {
                lastProgram = program;
                lastEvent = $"request {program}";
                if (IsReadyForStart2Program(program))
                {
                    readyForStart2 = true;
                }
            }

            string part = SimulationConfig.LateJobPart;
            bool isSuccess = ResolveProgramResult(program);
            string baseCode = ExtractBaseCode(parts);
            string serialArray = BuildResponseSerialArray(parts, part);
            string lockArray = BuildResponseLockArray(parts, serialArray);
            string resultArray = BuildResponseResultArray(parts, serialArray, isSuccess);
            // Henry: emit the Göpel V3 response format because this is the contract confirmed for
            // Janitza AP / Bestueckkontrolle. The same string also serves as the process result.
            string response = $"#;{cameraName};{userId};PRG={program};1;BaseCode={baseCode};{serialArray};{lockArray};{resultArray};#";
            byte[] bytes = Encoding.UTF8.GetBytes(response);
            await stream.WriteAsync(bytes, cancellationToken).ConfigureAwait(false);
            await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
            TryWriteTrace($"sent-response {response}");

            SetEvent($"response {program} -> {part} ({(isSuccess ? "OK" : "FAIL")})");
        }

        private static string ExtractBaseCode(string[] parts)
        {
            if (parts.Length > 5 && parts[5].StartsWith("BaseCode=", StringComparison.OrdinalIgnoreCase))
            {
                string baseCode = parts[5].Substring("BaseCode=".Length).Trim();
                if (!string.IsNullOrWhiteSpace(baseCode) && baseCode != "0")
                {
                    return baseCode;
                }
            }

            return SimulationConfig.LateJobPart;
        }

        private static string BuildResponseSerialArray(string[] parts, string fallbackPart)
        {
            if (parts.Length > 6 && !string.IsNullOrWhiteSpace(parts[6]) && parts[6] != "0")
            {
                return parts[6].Trim();
            }

            return fallbackPart;
        }

        private static string BuildResponseLockArray(string[] parts, string serialArray)
        {
            if (parts.Length > 7 && HasSameArrayLength(parts[7], serialArray))
            {
                return parts[7].Trim();
            }

            return RepeatCsv("0", CountCsvItems(serialArray));
        }

        private static string BuildResponseResultArray(string[] parts, string serialArray, bool isSuccess)
        {
            int count = CountCsvItems(serialArray);
            if (count <= 1)
            {
                return isSuccess ? "1" : "0";
            }

            var results = Enumerable.Repeat("1", count).ToArray();
            if (!isSuccess)
            {
                // Henry: deterministic NOK simulation: mark the first Nutzen as failed while
                // keeping the full response length so APtool can paint the complete grid.
                results[0] = "0";
            }

            return string.Join(",", results);
        }

        private static bool HasSameArrayLength(string value, string reference)
            => CountCsvItems(value) == CountCsvItems(reference);

        private static int CountCsvItems(string value)
            => string.IsNullOrWhiteSpace(value)
                ? 1
                : value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Length;

        private static string RepeatCsv(string value, int count)
            => string.Join(",", Enumerable.Repeat(value, Math.Max(1, count)));

        private async Task SendControlAsync(NetworkStream stream, string verb, CancellationToken cancellationToken)
        {
            string message = $"#;{config.CameraName};{verb};#";
            byte[] bytes = Encoding.UTF8.GetBytes(message);
            await stream.WriteAsync(bytes, cancellationToken).ConfigureAwait(false);
            await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
            TryWriteTrace($"sent-control {message}");
            SetEvent($"{verb.ToLowerInvariant()}-sent");
        }

        private static bool TryExtractMessage(StringBuilder receiveText, out string message)
        {
            message = string.Empty;
            int start = receiveText.ToString().IndexOf('#');
            if (start < 0)
            {
                receiveText.Clear();
                return false;
            }

            if (start > 0)
            {
                receiveText.Remove(0, start);
            }

            int end = receiveText.ToString().IndexOf('#', 1);
            if (end < 0)
            {
                return false;
            }

            message = receiveText.ToString(0, end + 1).Replace("\r", string.Empty).Replace("\n", string.Empty).Trim('\0');
            receiveText.Remove(0, end + 1);
            return true;
        }

        private static bool IsReadyForStart2Program(string program)
        {
            if (program.Contains("DMC", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            return program.Contains("PART", StringComparison.OrdinalIgnoreCase)
                || program.Contains("ANALY", StringComparison.OrdinalIgnoreCase)
                || program.Contains("VERIFY", StringComparison.OrdinalIgnoreCase)
                || program.Contains("PRUEF", StringComparison.OrdinalIgnoreCase)
                || program.Contains("PRUF", StringComparison.OrdinalIgnoreCase)
                || !string.IsNullOrWhiteSpace(program);
        }

        private bool ResolveProgramResult(string program)
        {
            if (program.Contains("DMC", StringComparison.OrdinalIgnoreCase))
            {
                return config.DmcResult.Equals("OK", StringComparison.OrdinalIgnoreCase);
            }

            // Henry: AOI-over-APtool uses the same GetCam transport as PAP. The
            // business result must come from the AOI station config even when the
            // test program is named "Picture" and therefore does not contain "AOI".
            if (config.StationName.Contains("_AOI", StringComparison.OrdinalIgnoreCase)
                || program.Contains("AOI", StringComparison.OrdinalIgnoreCase))
            {
                return config.AoiResult.Equals("OK", StringComparison.OrdinalIgnoreCase);
            }

            if (program.Contains("PART", StringComparison.OrdinalIgnoreCase)
                || program.Contains("ANALY", StringComparison.OrdinalIgnoreCase))
            {
                return config.PartResult.Equals("OK", StringComparison.OrdinalIgnoreCase);
            }

            if (program.Contains("VERIFY", StringComparison.OrdinalIgnoreCase)
                || program.Contains("DOWN", StringComparison.OrdinalIgnoreCase)
                || program.Contains("PRUEF", StringComparison.OrdinalIgnoreCase)
                || program.Contains("PRUF", StringComparison.OrdinalIgnoreCase))
            {
                return config.DownholderResult.Equals("OK", StringComparison.OrdinalIgnoreCase);
            }

            return true;
        }

        private void SetEvent(string value)
        {
            lock (stateLock)
            {
                lastEvent = value;
            }
            TryWriteTrace($"event {value}");
        }

        private void SetError(string value)
        {
            lock (stateLock)
            {
                connected = false;
                lastError = value;
                lastEvent = "retrying";
            }
            TryWriteTrace($"set-error {value}");
        }

        private void CloseClient()
        {
            lock (stateLock)
            {
                connected = false;
                try
                {
                    client?.Close();
                }
                catch
                {
                }

                client = null;
            }
        }

        private void TryWriteTrace(string message)
        {
            try
            {
                File.AppendAllText(traceLogPath, $"[{DateTime.Now:HH:mm:ss.fff}] {config.StationName} {message}{Environment.NewLine}");
            }
            catch
            {
            }
        }
    }

    sealed class AptoolCameraSimulationHost
    {
        private readonly List<AptoolCameraClientSimulator> clients;
        private bool started;

        public AptoolCameraSimulationHost()
        {
            clients = SimulationConfig.AptoolCameraStations
                .Select(config => new AptoolCameraClientSimulator(config))
                .ToList();
        }

        public string StateSummary
        {
            get
            {
                var snapshots = GetSnapshots();
                int connectedCount = snapshots.Count(x => x.Connected);
                string mode = started ? "ACTIVE" : "OFF";
                return $"{mode} {connectedCount}/{snapshots.Count}";
            }
        }

        public IReadOnlyList<AptoolCameraSnapshot> GetSnapshots()
            => clients.Select(x => x.Snapshot()).ToList();

        public void ClearStart2Ready(string stationName)
        {
            var client = clients.FirstOrDefault(x => x.StationName.Equals(stationName, StringComparison.OrdinalIgnoreCase));
            client?.ClearStart2Ready();
        }

        public void Start()
        {
            if (started)
            {
                return;
            }

            started = true;
            foreach (var client in clients)
            {
                client.Start();
            }
        }

        public async Task StopAsync()
        {
            if (!started)
            {
                return;
            }

            started = false;
            foreach (var client in clients)
            {
                await client.StopAsync().ConfigureAwait(false);
            }
        }
    }
}
