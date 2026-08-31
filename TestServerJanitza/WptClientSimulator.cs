using System;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace TestServerJanitza
{
    enum WptCommand
    {
        Login = 0,
        Logout = 1,
        Message = 2,
        GetScan = 3,
        SetScan = 4,
        GetCam = 5,
        CAMonline = 6,
        GetUserID = 7,
        SetUserID = 8,
        GetJOB = 9,
        SetJOB = 10,
        SetAmount = 11,
        GetINIT = 12,
        SetWPgoto = 13,
        SetLAgoto = 14,
        SetIMG = 15,
        SetBUD = 16,
        Null = 17
    }

    sealed class WptClientSnapshot
    {
        public string Name { get; init; } = "";
        public bool Connected { get; init; }
        public DateTimeOffset? LastConnectUtc { get; init; }
        public string LastEvent { get; init; } = "idle";
        public string LastServerCommand { get; init; } = "-";
        public string LastError { get; init; } = "-";
        public bool ReadyForStart2 { get; init; }
    }

    sealed class WptClientSimulator : IDisposable
    {
        private readonly string host;
        private readonly int port;
        private readonly CancellationTokenSource lifetimeCts = new();
        private readonly object stateLock = new();

        private TcpClient? client;
        private Task? workerTask;
        private DateTimeOffset? lastConnectUtc;
        private string lastEvent = "idle";
        private string lastServerCommand = "-";
        private string lastError = "-";
        private bool readyForStart2;
        private bool connected;
        private bool initRequested;
        private bool jobRequested;
        // Henry: Keep one allocated PCB dataset from DMC Lesen through Bauteilprüfung.
        // A retry must return the same SNno values, while the next DMC starts a new panel.
        private DmcDatasetConfig? activeDmcDataset;
        private bool activeDmcDatasetConsumed;

        public string Name { get; }

        public WptClientSimulator(string name, string host, int port)
        {
            Name = name;
            this.host = host;
            this.port = port;
        }

        public void Start()
        {
            workerTask ??= Task.Run(() => RunAsync(lifetimeCts.Token));
        }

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

        public WptClientSnapshot Snapshot()
        {
            lock (stateLock)
            {
                return new WptClientSnapshot
                {
                    Name = Name,
                    Connected = connected,
                    LastConnectUtc = lastConnectUtc,
                    LastEvent = lastEvent,
                    LastServerCommand = lastServerCommand,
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

        public void ForceReconnect()
        {
            lock (stateLock)
            {
                lastEvent = "reconnect-requested";
                lastError = "-";
                try
                {
                    client?.Close();
                }
                catch
                {
                }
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
                    var tcpClient = new TcpClient();
                    await tcpClient.ConnectAsync(host, port, cancellationToken).ConfigureAwait(false);

                    lock (stateLock)
                    {
                        client = tcpClient;
                        connected = true;
                        lastConnectUtc = DateTimeOffset.UtcNow;
                        lastError = "-";
                        lastEvent = "online";
                        initRequested = false;
                        jobRequested = false;
                    }
                    using var stream = tcpClient.GetStream();
                    await SendLoginAsync(stream, cancellationToken).ConfigureAwait(false);
                    await ReceiveLoopAsync(stream, cancellationToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    SetError(ex.Message);
                    await Task.Delay(2000, cancellationToken).ConfigureAwait(false);
                }
                finally
                {
                    CloseClient();
                }
            }
        }

        private async Task SendLoginAsync(NetworkStream stream, CancellationToken cancellationToken)
        {
            var message = ToWireBytes(WptCommand.Login, Name, string.Empty);
            await stream.WriteAsync(message, cancellationToken).ConfigureAwait(false);
            await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
            SetEvent("login-sent");
        }

        private async Task ReceiveLoopAsync(NetworkStream stream, CancellationToken cancellationToken)
        {
            var headerBuffer = new byte[12];

            while (!cancellationToken.IsCancellationRequested)
            {
                await ReadExactlyAsync(stream, headerBuffer, cancellationToken).ConfigureAwait(false);

                var command = (WptCommand)BitConverter.ToInt32(headerBuffer, 0);
                var nameLength = BitConverter.ToInt32(headerBuffer, 4);
                var messageLength = BitConverter.ToInt32(headerBuffer, 8);

                var payloadLength = Math.Max(0, nameLength) + Math.Max(0, messageLength);
                var payload = payloadLength > 0 ? new byte[payloadLength] : Array.Empty<byte>();

                if (payloadLength > 0)
                {
                    await ReadExactlyAsync(stream, payload, cancellationToken).ConfigureAwait(false);
                }

                string peerName = "";
                string peerMessage = "";

                if (nameLength > 0)
                {
                    peerName = Encoding.UTF8.GetString(payload, 0, nameLength);
                }

                if (messageLength > 0)
                {
                    peerMessage = Encoding.UTF8.GetString(payload, nameLength, messageLength);
                }

                SetServerCommand(command, peerName, peerMessage);

                if (command == WptCommand.Login)
                {
                    await SendCamOnlineAsync(stream, cancellationToken).ConfigureAwait(false);
                    await SendGetInitAsync(stream, cancellationToken).ConfigureAwait(false);
                }
                else if (command == WptCommand.GetINIT)
                {
                    await SendGetJobAsync(stream, cancellationToken).ConfigureAwait(false);
                }
                else if (command == WptCommand.GetCam)
                {
                    await SendCameraResultAsync(stream, peerMessage, cancellationToken).ConfigureAwait(false);
                }
            }
        }

        private async Task SendCamOnlineAsync(NetworkStream stream, CancellationToken cancellationToken)
        {
            await SendAsync(stream, WptCommand.CAMonline, "0;0;True;PAP", cancellationToken).ConfigureAwait(false);
            SetEvent("cam-online");
        }

        private async Task SendGetInitAsync(NetworkStream stream, CancellationToken cancellationToken)
        {
            if (initRequested)
            {
                return;
            }

            initRequested = true;
            await SendAsync(stream, WptCommand.GetINIT, "Synchronizing: parameter", cancellationToken).ConfigureAwait(false);
            SetEvent("getinit-sent");
        }

        private async Task SendGetJobAsync(NetworkStream stream, CancellationToken cancellationToken)
        {
            if (jobRequested)
            {
                return;
            }

            jobRequested = true;
            string message = $"0;0;;{Name};NONE;9999";
            await SendAsync(stream, WptCommand.GetJOB, message, cancellationToken).ConfigureAwait(false);
            SetEvent("getjob-sent");
        }

        private async Task SendCameraResultAsync(NetworkStream stream, string requestMessage, CancellationToken cancellationToken)
        {
            string program = ExtractProgram(requestMessage);
            string checkType = ExtractCheckType(requestMessage);
            string part = SimulationConfig.LateJobPart;
            string baseCode = part;
            string serialArray = part;
            string lockArray = "0";
            string resultArray = "1";

            // Henry: Göpel V3 uses command 1 for DMC as well as the later MLA programs.
            // Detect the empty DMC request payload while retaining command 5 compatibility.
            bool isDmcReadRequest = IsDmcReadRequest(requestMessage, program, checkType);
            bool isDownholderRequest = program.Contains("NIEDERHALTER", StringComparison.OrdinalIgnoreCase)
                || program.Contains("DOWNHOLDER", StringComparison.OrdinalIgnoreCase);
            if (isDmcReadRequest && SimulationConfig.DefaultDmcDataset.IsConfigured)
            {
                // Henry: mirror production Göpel: DMC Lesen returns BaseCode and one
                // placeholder result, not the later PCB dataset.
                var dataset = GetDatasetForDmcRead();
                baseCode = dataset.BaseCode;
                serialArray = dataset.BaseCode;
                lockArray = "0";
                resultArray = "1";
            }
            else if (isDownholderRequest)
            {
                // Henry: Niederhalter is a single overall result; its response has no serial or lock array.
                baseCode = ExtractBaseCode(requestMessage);
                serialArray = string.Empty;
                lockArray = string.Empty;
                resultArray = "1";
            }
            else if (SimulationConfig.DefaultDmcDataset.IsConfigured)
            {
                // Henry: direct WPT Bauteilprüfung receives empty arrays but returns
                // the complete configured PCB dataset, identical to the APtool camera path.
                var dataset = GetDatasetForPartInspection();
                baseCode = ExtractBaseCode(requestMessage);
                serialArray = dataset.SerialArray;
                lockArray = dataset.BuildLockArray();
                resultArray = dataset.BuildResultArray(true);
                activeDmcDatasetConsumed = true;
            }

            string response = $"0;1;#;{Name};0;PRG={program};{checkType};BaseCode={baseCode};{serialArray};{lockArray};{resultArray};#";
            await SendAsync(stream, WptCommand.GetCam, response, cancellationToken).ConfigureAwait(false);
            SetEvent($"cam-result {baseCode}");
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

        private async Task SendAsync(NetworkStream stream, WptCommand command, string message, CancellationToken cancellationToken)
        {
            var bytes = ToWireBytes(command, Name, message);
            await stream.WriteAsync(bytes, cancellationToken).ConfigureAwait(false);
            await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
        }

        private static string ExtractProgram(string requestMessage)
        {
            foreach (var part in requestMessage.Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                if (part.StartsWith("PRG=", StringComparison.OrdinalIgnoreCase))
                {
                    return part.Substring("PRG=".Length);
                }
            }

            return "DMC lesen";
        }

        private static string ExtractCheckType(string requestMessage)
        {
            bool programSeen = false;

            foreach (var part in requestMessage.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (part.StartsWith("PRG=", StringComparison.OrdinalIgnoreCase))
                {
                    programSeen = true;
                    continue;
                }

                if (part.StartsWith("SF=", StringComparison.OrdinalIgnoreCase))
                {
                    return part.Substring("SF=".Length);
                }

                if (programSeen && int.TryParse(part, out _))
                {
                    return part;
                }
            }

            return "1";
        }

        private static string ExtractBaseCode(string requestMessage)
        {
            // Henry: preserve the BaseCode from the LS request when simulating Niederhalter.
            foreach (var part in requestMessage.Split(';', StringSplitOptions.TrimEntries))
            {
                if (part.StartsWith("BaseCode=", StringComparison.OrdinalIgnoreCase))
                {
                    return part.Substring("BaseCode=".Length);
                }
            }

            return string.Empty;
        }

        private static bool IsDmcReadRequest(string requestMessage, string program, string checkType)
        {
            // Henry: keep old V10 test messages valid, but classify V3 DMC by program
            // or by the confirmed BaseCode=;;;; empty payload.
            if (checkType.Equals("5", StringComparison.OrdinalIgnoreCase)
                || program.Contains("DMC", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            string[] fields = requestMessage.Split(';', StringSplitOptions.TrimEntries);
            int baseIndex = Array.FindIndex(fields, token =>
                token.StartsWith("BaseCode=", StringComparison.OrdinalIgnoreCase)
                || token.StartsWith("BC=", StringComparison.OrdinalIgnoreCase));
            if (baseIndex < 0 || baseIndex + 3 >= fields.Length)
            {
                return false;
            }

            static string PayloadValue(string token)
            {
                int separator = token.IndexOf('=');
                return (separator >= 0 ? token.Substring(separator + 1) : token).Trim();
            }

            static bool IsEmptyOrZero(string value)
                => string.IsNullOrWhiteSpace(value) || value.Equals("0", StringComparison.OrdinalIgnoreCase);

            return IsEmptyOrZero(PayloadValue(fields[baseIndex]))
                && IsEmptyOrZero(PayloadValue(fields[baseIndex + 1]))
                && IsEmptyOrZero(PayloadValue(fields[baseIndex + 2]))
                && IsEmptyOrZero(PayloadValue(fields[baseIndex + 3]));
        }

        private static async Task ReadExactlyAsync(Stream stream, byte[] buffer, CancellationToken cancellationToken)
        {
            int offset = 0;

            while (offset < buffer.Length)
            {
                int bytesRead = await stream.ReadAsync(buffer.AsMemory(offset, buffer.Length - offset), cancellationToken).ConfigureAwait(false);
                if (bytesRead == 0)
                {
                    throw new IOException("Remote WPT server closed the connection.");
                }

                offset += bytesRead;
            }
        }

        private static byte[] ToWireBytes(WptCommand command, string name, string message)
        {
            byte[] nameBytes = Encoding.UTF8.GetBytes(name);
            byte[] messageBytes = Encoding.UTF8.GetBytes(message);
            var result = new byte[12 + nameBytes.Length + messageBytes.Length];
            BitConverter.GetBytes((int)command).CopyTo(result, 0);
            BitConverter.GetBytes(nameBytes.Length).CopyTo(result, 4);
            BitConverter.GetBytes(messageBytes.Length).CopyTo(result, 8);
            nameBytes.CopyTo(result, 12);
            messageBytes.CopyTo(result, 12 + nameBytes.Length);
            return result;
        }

        private void SetEvent(string value)
        {
            lock (stateLock)
            {
                lastEvent = value;
            }
        }

        private void SetServerCommand(WptCommand command, string peerName, string peerMessage)
        {
            lock (stateLock)
            {
                lastServerCommand = $"{command} {peerName}".Trim();
                lastEvent = string.IsNullOrWhiteSpace(peerMessage) ? "server-msg" : $"server-msg {peerMessage}";
                if (peerMessage.Contains("NIEDERHALTER", StringComparison.OrdinalIgnoreCase))
                {
                    readyForStart2 = true;
                }
            }
        }

        private void SetError(string value)
        {
            lock (stateLock)
            {
                connected = false;
                lastError = value;
                lastEvent = "retrying";
            }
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
    }
}
