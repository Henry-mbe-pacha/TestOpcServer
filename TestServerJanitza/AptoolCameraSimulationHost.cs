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
    // Henry: Runtime-selectable THT scenarios let us verify LS recovery paths
    // without editing production logic or rebuilding between each AOI test.
    enum AoiBoardResultScenario
    {
        Normal,
        ForceOk,
        ForceNok,
        DelayedPastTimeout,
        InvalidThenValid,
        Suppress
    }

    enum IvpRepairResultScenario
    {
        Ok,
        Nok
    }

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
        public bool IvpRepairPending { get; init; }
        public long AoiResultSequence { get; init; }
    }

    // Henry: IVP Command 3 only opens an existing GÖPEL Verify dataset. Keep the
    // received carrier data until the operator explicitly simulates repair completion.
    sealed class PendingIvpRepair
    {
        public string Response { get; init; } = "";
        public string Program { get; init; } = "";
        public string BaseCode { get; init; } = "";
    }

    sealed class AptoolCameraClientSimulator : IDisposable
    {
        private readonly AptoolCameraStationConfig config;
        private readonly CancellationTokenSource lifetimeCts = new();
        private readonly object stateLock = new();
        // Henry: Manual BOARD_REQUEST and the existing ALIVE/result writers share one
        // camera socket. Serialize writes so two TCP telegrams can never be interleaved.
        private readonly SemaphoreSlim sendLock = new(1, 1);

        private TcpClient? client;
        private Task? workerTask;
        private DateTimeOffset? lastConnectUtc;
        private string lastEvent = "idle";
        private string lastProgram = "-";
        private string lastError = "-";
        private bool readyForStart2;
        private bool connected;
        // Henry: Production simulation must retain a durable AOI-result acknowledgement.
        // LastEvent is display state and ALIVE heartbeats overwrite it before F1 can observe it.
        private long aoiResultSequence;
        // Henry: keep ALIVE diagnostics lightweight. Synchronous per-heartbeat file
        // writes delayed the next heartbeat and produced false APtool CAM timeouts.
        private int aliveHeartbeatCount;
        private AoiBoardResultScenario boardResultScenario = AoiBoardResultScenario.Normal;
        // Henry: Automatic end-to-end tests choose the IVP result independently from AOI.
        private IvpRepairResultScenario ivpRepairResultScenario = IvpRepairResultScenario.Ok;
        private PendingIvpRepair? pendingIvpRepair;
        // Henry: Retain one allocated PCB dataset for DMC retries and the following
        // Bauteilprüfung response, then allocate a fresh set for the next panel.
        private DmcDatasetConfig? activeDmcDataset;
        private bool activeDmcDatasetConsumed;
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
                    ReadyForStart2 = readyForStart2,
                    IvpRepairPending = pendingIvpRepair is not null,
                    AoiResultSequence = aoiResultSequence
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

        // Henry: Cycle a persistent per-station scenario. The operator selects it
        // before F11; every following Command-8 request uses that scenario.
        public AoiBoardResultScenario CycleBoardResultScenario()
        {
            lock (stateLock)
            {
                boardResultScenario = boardResultScenario switch
                {
                    AoiBoardResultScenario.Normal => AoiBoardResultScenario.DelayedPastTimeout,
                    AoiBoardResultScenario.DelayedPastTimeout => AoiBoardResultScenario.InvalidThenValid,
                    AoiBoardResultScenario.InvalidThenValid => AoiBoardResultScenario.Suppress,
                    _ => AoiBoardResultScenario.Normal
                };
                lastEvent = $"board-result scenario={boardResultScenario}";
                return boardResultScenario;
            }
        }

        // Henry: The F1 end-to-end macro is a nominal production test. Reset only this AOI
        // station to NORMAL so a previous manual F12 fault scenario cannot poison the run.
        public void SetBoardResultScenario(AoiBoardResultScenario scenario)
        {
            lock (stateLock)
            {
                boardResultScenario = scenario;
                lastEvent = $"board-result scenario={boardResultScenario}";
            }
        }

        public void SetIvpRepairResultScenario(IvpRepairResultScenario scenario)
        {
            lock (stateLock)
            {
                ivpRepairResultScenario = scenario;
                lastEvent = $"IVP repair-result scenario={scenario}";
            }
        }

        // Henry: Send the final station-specific BOARD_REQUEST without REQUEST_ID.
        // It remains manual so nominal and no-active-carrier cases are reproducible.
        public async Task<(bool Success, string Detail)> SendBoardRequestAsync()
        {
            TcpClient? activeClient;
            lock (stateLock)
            {
                activeClient = client;
            }

            if (activeClient is null || !activeClient.Connected)
            {
                return (false, "camera connection is not active");
            }

            string message = $"#;{config.StationName};0;BOARD_REQUEST;#";
            try
            {
                await WriteMessageAsync(activeClient.GetStream(), message, lifetimeCts.Token).ConfigureAwait(false);
                TryWriteTrace($"sent-board-request {message}");
                SetEvent("board-request");
                return (true, message);
            }
            catch (Exception ex)
            {
                TryWriteTrace($"board-request error: {ex.Message}");
                return (false, ex.Message);
            }
        }

        // Henry: Simulate the manual GÖPEL repair confirmation separately from
        // Command 3. Production sends Command 1 only after the repairer confirms the work.
        public async Task<(bool Success, string Detail)> CompleteIvpRepairAsync()
        {
            TcpClient? activeClient;
            PendingIvpRepair? pendingRepair;
            lock (stateLock)
            {
                activeClient = client;
                pendingRepair = pendingIvpRepair;
            }

            if (pendingRepair is null)
            {
                return (false, "no pending IVP Command 3 dataset");
            }

            if (activeClient is null || !activeClient.Connected)
            {
                return (false, "IVP Verify connection is not active");
            }

            try
            {
                await WriteMessageAsync(activeClient.GetStream(), pendingRepair.Response, lifetimeCts.Token).ConfigureAwait(false);
                lock (stateLock)
                {
                    if (ReferenceEquals(pendingIvpRepair, pendingRepair))
                    {
                        pendingIvpRepair = null;
                    }
                }
                TryWriteTrace($"sent-ivp-command1 {pendingRepair.Response}");
                SetEvent($"IVP repair completed program={pendingRepair.Program} base={pendingRepair.BaseCode}");
                return (true, pendingRepair.Response);
            }
            catch (Exception ex)
            {
                TryWriteTrace($"IVP Command 1 error: {ex.Message}");
                return (false, ex.Message);
            }
        }

        public void Dispose()
        {
            lifetimeCts.Cancel();
            CloseClient();
            sendLock.Dispose();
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
                // Henry: PeriodicTimer keeps the configured cadence independent from the
                // previous iteration's normal bookkeeping and avoids cumulative drift.
                using var aliveTimer = new PeriodicTimer(TimeSpan.FromMilliseconds(config.AliveIntervalMs));
                while (await aliveTimer.WaitForNextTickAsync(cancellationToken).ConfigureAwait(false))
                {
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
            string checkType = "1";

            if (parts.Length >= 5 && parts[1].StartsWith("WP=", StringComparison.OrdinalIgnoreCase))
            {
                userId = parts[2].StartsWith("U=", StringComparison.OrdinalIgnoreCase)
                    ? parts[2].Substring("U=".Length)
                    : parts[2];
                program = parts[3].StartsWith("PRG=", StringComparison.OrdinalIgnoreCase)
                    ? parts[3].Substring("PRG=".Length)
                    : parts[3];
                checkType = parts.Length > 4 ? parts[4].Trim() : "1";
            }
            else
            {
                userId = parts[2];
                string programToken = parts[3];
                program = programToken.StartsWith("PRG=", StringComparison.OrdinalIgnoreCase)
                    ? programToken.Substring("PRG=".Length)
                    : programToken;
                checkType = parts.Length > 4 ? parts[4].Trim() : "1";
            }

            // Henry: Command 9 is terminal for this simulated request. Göpel records
            // the LS error but must not fabricate an inspection result in response.
            if (checkType.Equals("9", StringComparison.OrdinalIgnoreCase))
            {
                string expectedError = "NO_ACTIVE_BOARD_DATA";
                bool validError = program.Equals(expectedError, StringComparison.OrdinalIgnoreCase);
                SetEvent(validError ? "board-no-active-data" : $"unexpected-command-9 program={program}");
                TryWriteTrace($"received-board-error valid={validError} message={rawMessage}");
                return;
            }

            // Henry: Command 8 now uses the normal V3/V5 positions. Göpel returns
            // the inspection through the same layout with Command 1.
            bool isBoardDataResponse = checkType.Equals("8", StringComparison.OrdinalIgnoreCase);
            int baseCodeIndex = 5;
            AoiBoardResultScenario activeBoardScenario;
            IvpRepairResultScenario activeIvpRepairScenario;
            lock (stateLock)
            {
                activeBoardScenario = boardResultScenario;
                activeIvpRepairScenario = ivpRepairResultScenario;
            }
            if (isBoardDataResponse)
            {
                TryWriteTrace("received-board-data v3-layout");
            }

            // Henry: Göpel V3 uses command 1 for every MLA step, so the simulator must identify
            // the business step from the program/request payload instead of command 5 or 7.
            bool isDmcReadRequest = IsDmcReadRequest(program, checkType, parts);
            bool isDownholderRequest = IsDownholderRequest(program, checkType);

            lock (stateLock)
            {
                lastProgram = program;
                lastEvent = $"request {program} type={checkType}";
                if (IsReadyForStart2Program(program, isDmcReadRequest))
                {
                    readyForStart2 = true;
                }
            }

            bool isSuccess = ResolveProgramResult(program, checkType, isDmcReadRequest, isDownholderRequest);
            string part = SimulationConfig.LateJobPart;
            string baseCode;
            string serialArray;
            string lockArray;
            string resultArray;

            // Henry: MODIFIED 2026-08-27 - a THT Command-8 response belongs to the
            // carrier currently supplied by LS. Echo its BaseCode, serials and locks;
            // DefaultDmcDataset is an MLA source and must never replace AOI TestMode data.
            if (isBoardDataResponse)
            {
                baseCode = ExtractBaseCode(parts, baseCodeIndex);
                serialArray = BuildResponseSerialArray(parts, baseCodeIndex, part);
                lockArray = BuildResponseLockArray(parts, baseCodeIndex, serialArray);
                resultArray = BuildResponseResultArray(parts, serialArray, isSuccess);
            }
            else if (isDmcReadRequest && SimulationConfig.DefaultDmcDataset.IsConfigured)
            {
                // Henry: production Göpel DMC Lesen identifies only BaseCode. Keep one
                // placeholder value in the remaining V3 fields; real PCB data follows later.
                var dataset = GetDatasetForDmcRead();
                baseCode = dataset.BaseCode;
                serialArray = dataset.BaseCode;
                lockArray = "0";
                resultArray = isSuccess ? "1" : "0";
            }
            else if (isDownholderRequest)
            {
                // Henry: Göpel confirmed that Niederhalter returns one overall result.
                // Keep serial and lock fields empty so simulation matches the production V3 contract.
                baseCode = ExtractBaseCode(parts, baseCodeIndex);
                serialArray = string.Empty;
                lockArray = string.Empty;
                resultArray = isSuccess ? "1" : "0";
            }
            else
            {
                baseCode = ExtractBaseCode(parts, baseCodeIndex);
                if (SimulationConfig.DefaultDmcDataset.IsConfigured)
                {
                    // Henry: Bauteilprüfung is the first authoritative PCB dataset even
                    // though its request intentionally contains empty PCB arrays.
                    var dataset = GetDatasetForPartInspection();
                    serialArray = dataset.SerialArray;
                    lockArray = dataset.BuildLockArray();
                    resultArray = dataset.BuildResultArray(isSuccess);
                    activeDmcDatasetConsumed = true;
                }
                else
                {
                    serialArray = BuildResponseSerialArray(parts, baseCodeIndex, part);
                    lockArray = BuildResponseLockArray(parts, baseCodeIndex, serialArray);
                    resultArray = BuildResponseResultArray(parts, serialArray, isSuccess);
                }
            }

            if (isBoardDataResponse && activeBoardScenario == AoiBoardResultScenario.ForceOk)
            {
                // Henry: Keep the automatic AOI-OK cycle deterministic regardless of the
                // manual result arrays currently configured in the simulator Base.xml.
                resultArray = BuildUniformResultArray(serialArray, "1");
            }
            else if (isBoardDataResponse && activeBoardScenario == AoiBoardResultScenario.ForceNok)
            {
                // Henry: One failed first PCB is enough to produce a realistic global AOI NOK.
                resultArray = BuildFirstNokResultArray(serialArray);
            }

            // Henry: Nils Fabian confirmed on 2026-08-05 that GÖPEL V5 uses
            // Command 3, not Command 4, to display the existing dataset in Verify.
            bool isIvpVerifyRequest =
                config.StationName.Contains("_IVPM", StringComparison.OrdinalIgnoreCase) &&
                checkType.Equals("3", StringComparison.OrdinalIgnoreCase);
            if (isIvpVerifyRequest)
            {
                // Henry: IVP must echo the actual Command-3 carrier dataset. Production simulation
                // allocates new SNno per panel, so using DefaultDmcDataset here would publish a
                // result for another product and make Cockpit correctly reject the IVP Nutzen.
                string ivpBaseCode = ExtractBaseCode(parts, baseCodeIndex);
                string ivpSerialArray = BuildResponseSerialArray(parts, baseCodeIndex, "");
                string ivpLockArray = BuildResponseLockArray(parts, baseCodeIndex, ivpSerialArray);
                int ivpSerialCount = ivpSerialArray.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Length;
                if (ivpSerialCount <= 0 || !HasSameArrayLength(ivpLockArray, ivpSerialArray))
                {
                    SetEvent($"IVP repair rejected invalid command-3 dataset base={ivpBaseCode}");
                    TryWriteTrace($"rejected-ivp-command3 request={rawMessage} serials={ivpSerialArray} locks={ivpLockArray}");
                    return;
                }

                // Henry: A repaired IVP result contains one result for each received serial.
                // Do not answer Command 3 here; F6 represents the worker confirmation.
                string repairedResults = activeIvpRepairScenario == IvpRepairResultScenario.Ok
                    ? BuildUniformResultArray(ivpSerialArray, "1")
                    : BuildFirstNokResultArray(ivpSerialArray);
                string command1Response =
                    $"#;{cameraName};{userId};PRG={program};1;BaseCode={ivpBaseCode};{ivpSerialArray};{ivpLockArray};{repairedResults};#";
                lock (stateLock)
                {
                    pendingIvpRepair = new PendingIvpRepair
                    {
                        Response = command1Response,
                        Program = program,
                        BaseCode = ivpBaseCode
                    };
                    lastEvent = $"IVP repair pending program={program} base={ivpBaseCode}";
                }
                TryWriteTrace($"stored-ivp-command3 request={rawMessage} pending-response={command1Response}");
                return;
            }
            // Henry: emit the Göpel V3 response format because this is the contract confirmed for
            // Janitza. A THT Command-8 request always produces a normal Command-1 result.
            string responseCheckType = isBoardDataResponse ? "1" : checkType;
            string response = $"#;{cameraName};{userId};PRG={program};{responseCheckType};BaseCode={baseCode};{serialArray};{lockArray};{resultArray};#";

            if (isBoardDataResponse && activeBoardScenario == AoiBoardResultScenario.Suppress)
            {
                // Henry: Deliberately omit the result to test the LS 30-second alarm.
                TryWriteTrace($"suppressed-board-result request={rawMessage}");
                SetEvent($"board-result suppressed program={program}");
                return;
            }

            if (isBoardDataResponse && activeBoardScenario == AoiBoardResultScenario.DelayedPastTimeout)
            {
                // Henry: Send a valid late result so LS must alarm first and then
                // recover automatically in the same physical carrier cycle.
                TryWriteTrace($"delaying-board-result ms={config.BoardDelayedResultMs}");
                SetEvent($"board-result delayed {config.BoardDelayedResultMs}ms");
                await Task.Delay(config.BoardDelayedResultMs, cancellationToken).ConfigureAwait(false);
            }

            if (isBoardDataResponse && activeBoardScenario == AoiBoardResultScenario.InvalidThenValid)
            {
                // Henry: First send a valid V3 shape with the wrong BaseCode, then
                // send the correct packet after LS has rejected and cleared its buffer.
                string invalidResponse =
                    $"#;{cameraName};{userId};PRG={program};1;BaseCode={baseCode}_INVALID;{serialArray};{lockArray};{resultArray};#";
                await WriteMessageAsync(stream, invalidResponse, cancellationToken).ConfigureAwait(false);
                TryWriteTrace($"sent-invalid-board-response {invalidResponse}");
                SetEvent($"invalid board-result sent program={program}");
                await Task.Delay(1500, cancellationToken).ConfigureAwait(false);
            }

            await WriteMessageAsync(stream, response, cancellationToken).ConfigureAwait(false);
            TryWriteTrace($"sent-response {response}");

            // Henry: Count only final AOI Command-1 results. F1 captures this value before
            // BOARD_REQUEST and waits for it to advance, so heartbeats cannot cause a false abort.
            if (isBoardDataResponse)
            {
                lock (stateLock)
                {
                    aoiResultSequence++;
                }
            }
            SetEvent($"response {program} type={responseCheckType} -> {part} ({(isSuccess ? "OK" : "FAIL")})");
        }

        private DmcDatasetConfig GetDatasetForDmcRead()
        {
            if (activeDmcDataset is null || activeDmcDatasetConsumed)
            {
                activeDmcDataset = SimulationConfig.AllocateDmcDataset();
                activeDmcDatasetConsumed = false;
            }

            return activeDmcDataset;
        }

        private DmcDatasetConfig GetDatasetForPartInspection()
            => activeDmcDataset ??= SimulationConfig.AllocateDmcDataset();

        private static string BuildUniformResultArray(string serialArray, string value)
        {
            // Henry: Keep the final simulated IVP result count aligned with the
            // serial count received in Command 3 so LS can validate the dataset.
            int serialCount = serialArray
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Length;
            return string.Join(",", Enumerable.Repeat(value, Math.Max(serialCount, 1)));
        }

        private static string BuildFirstNokResultArray(string serialArray)
        {
            // Henry: Preserve the exact serial count and fail only the first physical PCB.
            int serialCount = serialArray
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Length;
            serialCount = Math.Max(serialCount, 1);
            return string.Join(",", Enumerable.Range(0, serialCount)
                .Select(index => index == 0 ? "0" : "1"));
        }

        private static string ExtractBaseCode(string[] parts, int baseCodeIndex)
        {
            if (parts.Length > baseCodeIndex && parts[baseCodeIndex].StartsWith("BaseCode=", StringComparison.OrdinalIgnoreCase))
            {
                string baseCode = parts[baseCodeIndex].Substring("BaseCode=".Length).Trim();
                if (!string.IsNullOrWhiteSpace(baseCode) && baseCode != "0")
                {
                    return baseCode;
                }
            }

            return SimulationConfig.LateJobPart;
        }

        private static string BuildResponseSerialArray(string[] parts, int baseCodeIndex, string fallbackPart)
        {
            int serialIndex = baseCodeIndex + 1;
            if (parts.Length > serialIndex && !string.IsNullOrWhiteSpace(parts[serialIndex]) && parts[serialIndex] != "0")
            {
                return parts[serialIndex].Trim();
            }

            return fallbackPart;
        }

        private static string BuildResponseLockArray(string[] parts, int baseCodeIndex, string serialArray)
        {
            int lockIndex = baseCodeIndex + 2;
            if (parts.Length > lockIndex && HasSameArrayLength(parts[lockIndex], serialArray))
            {
                return parts[lockIndex].Trim();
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
            await WriteMessageAsync(stream, message, cancellationToken).ConfigureAwait(false);
            if (verb.Equals("ALIVE", StringComparison.OrdinalIgnoreCase))
            {
                lock (stateLock)
                {
                    lastEvent = "alive-sent";
                }

                // Henry: one sampled line per minute is sufficient to prove heartbeat
                // activity without blocking the two-second heartbeat on every disk write.
                int heartbeatCount = Interlocked.Increment(ref aliveHeartbeatCount);
                if (heartbeatCount % 30 == 0)
                {
                    TryWriteTrace($"alive-heartbeat count={heartbeatCount}");
                }
            }
            else
            {
                TryWriteTrace($"sent-control {message}");
                SetEvent($"{verb.ToLowerInvariant()}-sent");
            }
        }

        private async Task WriteMessageAsync(NetworkStream stream, string message, CancellationToken cancellationToken)
        {
            await sendLock.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                byte[] bytes = Encoding.UTF8.GetBytes(message);
                await stream.WriteAsync(bytes, cancellationToken).ConfigureAwait(false);
                await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                sendLock.Release();
            }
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

        private static bool IsDmcReadRequest(string program, string checkType, string[] parts)
        {
            // Henry: retain V10 compatibility for old test binaries, but prefer V3 semantics.
            if (checkType.Equals("5", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (program.Contains("DMC", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            int baseIndex = Array.FindIndex(parts, token =>
                token.StartsWith("BaseCode=", StringComparison.OrdinalIgnoreCase)
                || token.StartsWith("BC=", StringComparison.OrdinalIgnoreCase));
            if (baseIndex < 0 || baseIndex + 3 >= parts.Length)
            {
                return false;
            }

            static string PayloadValue(string token)
            {
                int separator = token.IndexOf('=');
                return (separator >= 0 ? token.Substring(separator + 1) : token).Trim();
            }

            // Henry: real V3 DMC requests use BaseCode= followed by three empty fields;
            // retain 0/0/0/0 compatibility for older local test binaries.
            static bool IsEmptyOrZero(string value)
                => string.IsNullOrWhiteSpace(value) || value.Equals("0", StringComparison.OrdinalIgnoreCase);

            return IsEmptyOrZero(PayloadValue(parts[baseIndex]))
                && IsEmptyOrZero(PayloadValue(parts[baseIndex + 1]))
                && IsEmptyOrZero(PayloadValue(parts[baseIndex + 2]))
                && IsEmptyOrZero(PayloadValue(parts[baseIndex + 3]));
        }

        private static bool IsDownholderRequest(string program, string checkType)
        {
            // Henry: command 7 remains accepted for legacy tests; V3 identifies this step by program.
            return checkType.Equals("7", StringComparison.OrdinalIgnoreCase)
                || program.Contains("NIEDERHALTER", StringComparison.OrdinalIgnoreCase)
                || program.Contains("DOWNHOLDER", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsReadyForStart2Program(string program, bool isDmcReadRequest)
        {
            // Henry: DMC acquisition must not announce that the later component check is complete.
            if (isDmcReadRequest)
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

        private bool ResolveProgramResult(string program, string checkType, bool isDmcReadRequest, bool isDownholderRequest)
        {
            // AOI-over-APtool can reuse generic check types, so station identity has
            // priority over the AP-specific protocol meanings below.
            if (config.StationName.Contains("_AOI", StringComparison.OrdinalIgnoreCase)
                || program.Contains("AOI", StringComparison.OrdinalIgnoreCase))
            {
                return config.AoiResult.Equals("OK", StringComparison.OrdinalIgnoreCase);
            }

            // Henry: V3 uses command 1 for DMC; use the previously classified business step.
            if (isDmcReadRequest)
            {
                return config.DmcResult.Equals("OK", StringComparison.OrdinalIgnoreCase);
            }

            // Henry: V3 uses command 1 for Niederhalter; keep its independently configurable result.
            if (isDownholderRequest)
            {
                return config.DownholderResult.Equals("OK", StringComparison.OrdinalIgnoreCase);
            }

            if (program.Contains("DMC", StringComparison.OrdinalIgnoreCase))
            {
                return config.DmcResult.Equals("OK", StringComparison.OrdinalIgnoreCase);
            }

            // Henry: after DMC and Niederhalter were classified, V3 command 1 is Bauteilprüfung.
            // Command 2 remains accepted so older simulator requests still work.
            if (checkType.Equals("1", StringComparison.OrdinalIgnoreCase)
                || checkType.Equals("2", StringComparison.OrdinalIgnoreCase))
            {
                return config.PartResult.Equals("OK", StringComparison.OrdinalIgnoreCase);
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

        // Henry: Route the final BOARD_REQUEST without REQUEST_ID only to the selected AOI simulator.
        public async Task<(bool Success, string Detail)> SendBoardRequestAsync(string stationName)
        {
            var client = clients.FirstOrDefault(x => x.StationName.Equals(stationName, StringComparison.OrdinalIgnoreCase));
            return client is null
                ? (false, $"no APtool camera simulator configured for {stationName}")
                : await client.SendBoardRequestAsync().ConfigureAwait(false);
        }

        // Henry: Route the manual IVP repair completion only to the selected station.
        public async Task<(bool Success, string Detail)> CompleteIvpRepairAsync(string stationName)
        {
            var client = clients.FirstOrDefault(x => x.StationName.Equals(stationName, StringComparison.OrdinalIgnoreCase));
            return client is null
                ? (false, $"no APtool camera simulator configured for {stationName}")
                : await client.CompleteIvpRepairAsync().ConfigureAwait(false);
        }

        // Henry: Keep F12 station-specific so AOI1 fault tests cannot change AOI2.
        public AoiBoardResultScenario CycleBoardResultScenario(string stationName)
        {
            var client = clients.FirstOrDefault(x => x.StationName.Equals(stationName, StringComparison.OrdinalIgnoreCase));
            return client?.CycleBoardResultScenario() ?? AoiBoardResultScenario.Normal;
        }

        // Henry: Keep nominal scenario selection station-specific; AOI1 automation must not
        // alter a parallel manual fault test running on AOI2.
        public bool SetBoardResultScenario(string stationName, AoiBoardResultScenario scenario)
        {
            var client = clients.FirstOrDefault(x => x.StationName.Equals(stationName, StringComparison.OrdinalIgnoreCase));
            if (client is null)
            {
                return false;
            }

            client.SetBoardResultScenario(scenario);
            return true;
        }

        public bool SetIvpRepairResultScenario(string stationName, IvpRepairResultScenario scenario)
        {
            // Henry: IVP1 and IVP2 keep separate test outcomes so parallel station tests
            // cannot overwrite each other's pending manual repair response.
            var client = clients.FirstOrDefault(x => x.StationName.Equals(stationName, StringComparison.OrdinalIgnoreCase));
            if (client is null)
            {
                return false;
            }

            client.SetIvpRepairResultScenario(scenario);
            return true;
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
