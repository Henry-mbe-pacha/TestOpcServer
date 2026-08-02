using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace TestServerJanitza
{
    enum AoiSimulationMode
    {
        Tcp,
        Aptool,
        Mixed
    }

    sealed class AoiSimulationHost : IDisposable
    {
        private static readonly object TraceLock = new();

        private sealed class EndpointSession
        {
            public string StationName { get; init; } = "";
            public string Host { get; init; } = "";
            public int Port { get; init; }
            public TcpListener? Listener { get; set; }
            public Task? WorkerTask { get; set; }
            public string LastEvent { get; set; } = "idle";
            public string LastError { get; set; } = "-";
            public string LastProgram { get; set; } = "-";
            public bool Connected { get; set; }
        }

        private readonly CancellationTokenSource lifetimeCts = new();
        private readonly object stateLock = new();
        private readonly Dictionary<string, EndpointSession> sessions =
            new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, AoiStationConfig> stationConfig =
            SimulationConfig.AoiStationsConfig.ToDictionary(x => x.StationName, StringComparer.OrdinalIgnoreCase);

        public AoiSimulationHost()
        {
            foreach (var endpoint in SimulationConfig.AoiTcpEndpoints)
            {
                sessions[endpoint.Name] = new EndpointSession
                {
                    StationName = endpoint.Name,
                    Host = endpoint.Host,
                    Port = endpoint.Port
                };
            }
        }

        public string StateSummary
        {
            get
            {
                if (sessions.Count == 0)
                {
                    return $"AOI mode = {SimulationConfig.AoiMode} (TCP server idle)";
                }

                lock (stateLock)
                {
                    int online = sessions.Values.Count(x => x.Connected);
                    return $"AOI mode = {SimulationConfig.AoiMode} ({online}/{sessions.Count} TCP connected)";
                }
            }
        }

        public void Start()
        {
            if (sessions.Count == 0)
            {
                return;
            }

            foreach (var session in sessions.Values)
            {
                session.WorkerTask ??= Task.Run(() => RunEndpointAsync(session, lifetimeCts.Token));
            }
        }

        public async Task StopAsync()
        {
            lifetimeCts.Cancel();

            foreach (var session in sessions.Values)
            {
                try
                {
                    session.Listener?.Stop()
                ;}
                catch
                {
                }
            }

            var tasks = sessions.Values
                .Select(x => x.WorkerTask)
                .Where(x => x is not null)
                .Cast<Task>()
                .ToArray();

            if (tasks.Length > 0)
            {
                try
                {
                    await Task.WhenAll(tasks).ConfigureAwait(false);
                }
                catch
                {
                }
            }
        }

        public void Dispose()
        {
            lifetimeCts.Cancel();
            foreach (var session in sessions.Values)
            {
                try
                {
                    session.Listener?.Stop();
                }
                catch
                {
                }
            }
            lifetimeCts.Dispose();
        }

        private async Task RunEndpointAsync(EndpointSession session, CancellationToken cancellationToken)
        {
            IPAddress bindIp = IPAddress.Parse(session.Host);
            session.Listener = new TcpListener(bindIp, session.Port);
            session.Listener.Start();
            UpdateState(session, "listening", "-", false, "-");
            WriteTrace(session.StationName, $"LISTEN {session.Host}:{session.Port}");

            while (!cancellationToken.IsCancellationRequested)
            {
                TcpClient? client = null;
                try
                {
                    client = await session.Listener.AcceptTcpClientAsync(cancellationToken).ConfigureAwait(false);
                    UpdateState(session, "client-connected", "-", true, "-");
                    WriteTrace(session.StationName, "CLIENT CONNECTED");

                    using (client)
                    using (var stream = client.GetStream())
                    {
                        stream.ReadTimeout = 1000;
                        using var reader = new StreamReader(stream, Encoding.UTF8, false, 4096, leaveOpen: true);
                        using var writer = new StreamWriter(stream, Encoding.UTF8, 4096, leaveOpen: true) { AutoFlush = true };

                        while (!cancellationToken.IsCancellationRequested && client.Connected)
                        {
                            string? line = null;
                            try
                            {
                                line = await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false);
                            }
                            catch (OperationCanceledException)
                            {
                                throw;
                            }
                            catch
                            {
                                await Task.Delay(100, cancellationToken).ConfigureAwait(false);
                            }

                            if (string.IsNullOrWhiteSpace(line))
                            {
                                if (!client.Connected)
                                {
                                    break;
                                }
                                continue;
                            }

                            var trimmed = line.Trim();
                            UpdateState(session, "request", "-", true, trimmed);
                            WriteTrace(session.StationName, $"RECV {trimmed}");

                            if (!trimmed.StartsWith("#;PRG=", StringComparison.OrdinalIgnoreCase))
                            {
                                WriteTrace(session.StationName, "IGNORE non-AOI line");
                                continue;
                            }

                            var parts = trimmed.Split(';', StringSplitOptions.None);
                            if (parts.Length < 7)
                            {
                                UpdateState(session, "malformed-request", "AOI request length < 7", true, trimmed);
                                WriteTrace(session.StationName, $"MALFORMED len={parts.Length}");
                                continue;
                            }

                            string program = parts[1].Replace("PRG=", string.Empty, StringComparison.OrdinalIgnoreCase);
                            string baseCode = parts[2].Replace("BaseCode=", string.Empty, StringComparison.OrdinalIgnoreCase);
                            string serials = parts[3];
                            string locked = parts[4];

                            var cfg = stationConfig.TryGetValue(session.StationName, out var stationValue)
                                ? stationValue
                                : new AoiStationConfig { StationName = session.StationName };
                            // Henry: AOI test simulation can now override detailed LOCK/RESULT arrays per SN.
                            // If the configured array length does not match the received serial count, keep the
                            // legacy fallback so normal tests continue to work.
                            string lockedPayload = ResolveLockedPayload(session.StationName, serials, locked, cfg);
                            string results = ResolveResultPayload(session.StationName, serials, cfg);
                            LogConfiguredResultMismatch(session.StationName, cfg);

                            await Task.Delay(cfg.ResponseDelayMs, cancellationToken).ConfigureAwait(false);

                            string response = $"#;PRG={program};BaseCode={baseCode};{serials};{lockedPayload};{results};#";
                            await writer.WriteAsync(response + "\r\n").ConfigureAwait(false);
                            UpdateState(session, "response-sent", "-", true, program);
                            WriteTrace(session.StationName, $"SEND {response}");
                        }
                    }
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    UpdateState(session, "error", ex.Message, false, session.LastProgram);
                    WriteTrace(session.StationName, $"ERROR {ex.Message}");
                    await Task.Delay(500, cancellationToken).ConfigureAwait(false);
                }
                finally
                {
                    client?.Close();
                    UpdateState(session, "client-disconnected", "-", false, session.LastProgram);
                    WriteTrace(session.StationName, "CLIENT DISCONNECTED");
                }
            }
        }

        private static void WriteTrace(string stationName, string message)
        {
            try
            {
                // Henry: Add a plain file trace for AOI TCP direct so we can correlate
                // Janitza send/receive timing with the simulator without relying on the console only.
                string baseDir = AppContext.BaseDirectory;
                string filePath = Path.Combine(baseDir, $"AoiTrace_{stationName}.log");
                string line = $"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}";
                lock (TraceLock)
                {
                    File.AppendAllText(filePath, line, Encoding.UTF8);
                }
            }
            catch
            {
            }
        }

        private static string ResolveLockedPayload(string stationName, string serials, string fallbackLocked, AoiStationConfig config)
        {
            if (TryBuildConfiguredPayload(serials, config.Locks, out string configuredPayload, out string mismatchReason))
            {
                return configuredPayload;
            }

            if (!string.IsNullOrWhiteSpace(mismatchReason))
            {
                WriteTrace(stationName, $"LOCK CONFIG FALLBACK {mismatchReason}");
            }

            return fallbackLocked;
        }

        private static string ResolveResultPayload(string stationName, string serials, AoiStationConfig config)
        {
            if (TryBuildConfiguredPayload(serials, config.Results, out string configuredPayload, out string mismatchReason))
            {
                return configuredPayload;
            }

            if (!string.IsNullOrWhiteSpace(mismatchReason))
            {
                WriteTrace(stationName, $"RESULT CONFIG FALLBACK {mismatchReason}");
            }

            return BuildUniformPayload(serials, config.Result);
        }

        private static string BuildUniformPayload(string serials, string result)
        {
            string resultValue = string.Equals(result, "OK", StringComparison.OrdinalIgnoreCase) ? "1" : "0";
            var groups = serials.Split('/', StringSplitOptions.None);
            var resultGroups = new List<string>(groups.Length);

            foreach (var group in groups)
            {
                var parts = group.Split(',', StringSplitOptions.None);
                resultGroups.Add(string.Join(",", parts.Select(_ => resultValue)));
            }

            return string.Join("/", resultGroups);
        }

        private static bool TryBuildConfiguredPayload(string serials, IReadOnlyList<string> configuredValues, out string payload, out string mismatchReason)
        {
            payload = "";
            mismatchReason = "";

            if (configuredValues.Count <= 0)
            {
                return false;
            }

            var groupSizes = GetGroupSizes(serials);
            int serialCount = groupSizes.Sum();
            if (serialCount <= 0)
            {
                return FalseWithReason("request serial count is 0", out mismatchReason);
            }

            if (configuredValues.Count != serialCount)
            {
                return FalseWithReason($"configured={configuredValues.Count} requestSerials={serialCount}", out mismatchReason);
            }

            payload = BuildGroupedPayload(groupSizes, configuredValues);
            return true;
        }

        private static int[] GetGroupSizes(string serials)
        {
            return serials
                .Split('/', StringSplitOptions.None)
                .Select(group => group
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Length)
                .ToArray();
        }

        private static string BuildGroupedPayload(IReadOnlyList<int> groupSizes, IReadOnlyList<string> values)
        {
            var resultGroups = new List<string>(groupSizes.Count);
            int valueIndex = 0;

            foreach (int groupSize in groupSizes)
            {
                if (groupSize <= 0)
                {
                    resultGroups.Add("");
                    continue;
                }

                var groupValues = new List<string>(groupSize);
                for (int i = 0; i < groupSize; i++)
                {
                    groupValues.Add(values[valueIndex]);
                    valueIndex += 1;
                }

                resultGroups.Add(string.Join(",", groupValues));
            }

            return string.Join("/", resultGroups);
        }

        private static bool FalseWithReason(string reason, out string mismatchReason)
        {
            mismatchReason = reason;
            return false;
        }

        private static void LogConfiguredResultMismatch(string stationName, AoiStationConfig config)
        {
            if (config.Results.Length <= 0)
            {
                return;
            }

            bool effectiveOk = !config.Results.Any(value => string.Equals(value, "0", StringComparison.OrdinalIgnoreCase));
            bool configuredOk = string.Equals(config.Result, "OK", StringComparison.OrdinalIgnoreCase);

            if (effectiveOk != configuredOk)
            {
                WriteTrace(
                    stationName,
                    $"RESULT CONFIG WARNING Result={config.Result} Results={string.Join(",", config.Results)} effectiveGlobal={(effectiveOk ? "OK" : "NOK")}");
            }
        }

        private void UpdateState(EndpointSession session, string evt, string error, bool connected, string program)
        {
            lock (stateLock)
            {
                session.LastEvent = evt;
                session.LastError = error;
                session.Connected = connected;
                session.LastProgram = string.IsNullOrWhiteSpace(program) ? "-" : program;
            }
        }
    }
}
