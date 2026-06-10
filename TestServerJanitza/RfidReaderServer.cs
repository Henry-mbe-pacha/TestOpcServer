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
    sealed class RfidReaderSnapshot
    {
        public string Name { get; init; } = "";
        public string Endpoint { get; init; } = "";
        public bool Listening { get; init; }
        public bool ClientConnected { get; init; }
        public string LastCommand { get; init; } = "-";
        public string LastResponse { get; init; } = "-";
        public string LastError { get; init; } = "-";
        public string CurrentTag { get; init; } = "";
        public string SlotTags { get; init; } = "";
    }

    sealed class RfidReaderServer : IDisposable
    {
        private readonly CancellationTokenSource lifetimeCts = new();
        private readonly object stateLock = new();
        private readonly int controllerIndex;
        private readonly int antennaBase;
        private readonly IReadOnlyList<int> antennas;

        private TcpListener? listener;
        private Task? serverTask;
        private bool listening;
        private bool clientConnected;
        private string lastCommand = "-";
        private string lastResponse = "-";
        private string lastError = "-";
        private string currentTag;
        private readonly Dictionary<int, string> antennaTags = new();
        private readonly HashSet<int> pollingAntennas = new();
        private readonly SemaphoreSlim writerLock = new(1, 1);
        private StreamWriter? activeWriter;
        private int activeAntenna;

        public string Name { get; }
        public string Host { get; }
        public int Port { get; }

        public RfidReaderServer(
            string name,
            string host,
            int port,
            int controllerIndex,
            int antennaBase,
            IReadOnlyList<int> antennas,
            string initialTag)
        {
            Name = name;
            Host = host;
            Port = port;
            this.controllerIndex = controllerIndex;
            this.antennaBase = antennaBase;
            this.antennas = antennas.Count > 0
                ? antennas.Distinct().OrderBy(antenna => antenna).ToArray()
                : new[] { 65 };
            currentTag = initialTag;
            activeAntenna = this.antennas[0];
        }

        public void Start()
        {
            serverTask ??= Task.Run(() => RunAsync(lifetimeCts.Token));
        }

        public async Task StopAsync()
        {
            lifetimeCts.Cancel();

            try
            {
                listener?.Stop();
            }
            catch
            {
            }

            try
            {
                if (serverTask is not null)
                {
                    await serverTask.ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException)
            {
            }
        }

        public RfidReaderSnapshot Snapshot()
        {
            lock (stateLock)
            {
                return new RfidReaderSnapshot
                {
                    Name = Name,
                    Endpoint = $"{Host}:{Port}",
                    Listening = listening,
                    ClientConnected = clientConnected,
                    LastCommand = lastCommand,
                    LastResponse = lastResponse,
                    LastError = lastError,
                    CurrentTag = currentTag,
                    SlotTags = string.Join(", ", antennaTags.OrderBy(x => x.Key).Select(x => $"{controllerIndex}:{x.Key}={x.Value}"))
                };
            }
        }

        public void SetCurrentTag(string tag)
        {
            lock (stateLock)
            {
                currentTag = tag;
            }

            PushPollingSnapshot();
        }

        public void SetCurrentTag(int antennaOffset, string tag)
        {
            lock (stateLock)
            {
                // Henry: Simulate the same RI:offset addressing model PaVis uses internally.
                // Each antenna slot on a controller can hold a different carrier tag.
                antennaTags[antennaOffset] = tag;
                if (activeAntenna - antennaBase == antennaOffset)
                {
                    currentTag = tag;
                }
            }

            // PaVis reads its local polling buffer when a station trigger arrives. Push the exact
            // station antenna even if the controller currently polls another antenna.
            PushAntennaSnapshot(antennaOffset);
        }

        public void Dispose()
        {
            lifetimeCts.Cancel();
            try
            {
                listener?.Stop();
            }
            catch
            {
            }
            lifetimeCts.Dispose();
        }

        private async Task RunAsync(CancellationToken cancellationToken)
        {
            listener = new TcpListener(IPAddress.Parse(Host), Port);
            listener.Start();

            lock (stateLock)
            {
                listening = true;
                lastError = "-";
            }

            while (!cancellationToken.IsCancellationRequested)
            {
                TcpClient tcpClient;
                try
                {
                    tcpClient = await listener.AcceptTcpClientAsync(cancellationToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    SetError(ex.Message);
                    continue;
                }

                using (tcpClient)
                using (var networkStream = tcpClient.GetStream())
                using (var writer = new StreamWriter(networkStream, Encoding.ASCII, 1024, leaveOpen: true) { AutoFlush = true })
                {
                    using var clientCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

                    lock (stateLock)
                    {
                        clientConnected = true;
                        pollingAntennas.Clear();
                        activeAntenna = antennas[0];
                        activeWriter = writer;
                        lastError = "-";
                    }

                    // Henry: Each RFID TCP session needs its own poll lifetime.
                    // If we await a poll task that only stops on global shutdown, the reader stays stuck in CLOSE-WAIT
                    // after the first disconnect and never accepts the next PaVis reconnect.
                    var pollTask = Task.Run(() => PollLoopAsync(writer, clientCts.Token), clientCts.Token);

                    try
                    {
                        while (!cancellationToken.IsCancellationRequested && tcpClient.Connected)
                        {
                            string? line = await ReadCommandAsync(networkStream, cancellationToken).ConfigureAwait(false);
                            if (line is null)
                            {
                                break;
                            }

                            line = line.Trim('\0', '\r', '\n');
                            if (line.Length == 0)
                            {
                                continue;
                            }

                            SetCommand(line);
                            string response = HandleCommand(line);
                            if (!string.IsNullOrEmpty(response))
                            {
                                // Henry: PaVis waits synchronously for RFID replies during startup.
                                // Force the response onto the TCP stream immediately, otherwise buffered async writes
                                // can leave PaVis waiting until timeout and the whole GUI stays "Nicht Bereit".
                                await WriteResponseAsync(writer, response, cancellationToken).ConfigureAwait(false);
                                SetResponse(response);
                            }
                        }
                    }
                    catch (OperationCanceledException)
                    {
                    }
                    catch (IOException)
                    {
                    }
                    catch (Exception ex)
                    {
                        SetError(ex.Message);
                    }
                    finally
                    {
                        clientCts.Cancel();

                        lock (stateLock)
                        {
                            clientConnected = false;
                            pollingAntennas.Clear();
                            activeWriter = null;
                        }

                        try
                        {
                            await pollTask.ConfigureAwait(false);
                        }
                        catch
                        {
                        }
                    }
                }
            }

            lock (stateLock)
            {
                listening = false;
                clientConnected = false;
            }
        }

        private async Task PollLoopAsync(StreamWriter writer, CancellationToken cancellationToken)
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                string? response = BuildPollingSnapshot();

                if (response is not null)
                {
                    try
                    {
                        await WriteResponseAsync(writer, response, cancellationToken).ConfigureAwait(false);
                        SetResponse(response);
                    }
                    catch
                    {
                        return;
                    }
                }

                await Task.Delay(1000, cancellationToken).ConfigureAwait(false);
            }
        }

        private string? BuildPollingSnapshot()
        {
            lock (stateLock)
            {
                if (!clientConnected || pollingAntennas.Count == 0)
                {
                    return null;
                }

                var payload = new List<string> { "2" };
                foreach (int antenna in pollingAntennas.OrderBy(antenna => antenna))
                {
                    payload.Add($"A{antenna}");
                    payload.Add(ToHex(GetTagForAntenna_NoLock(antenna)));
                }

                return BuildMessage("pmstat", payload.ToArray());
            }
        }

        private void PushPollingSnapshot()
        {
            StreamWriter? writer;
            string? response;
            lock (stateLock)
            {
                writer = activeWriter;
                response = BuildPollingSnapshot();
            }

            PushResponse(writer, response);
        }

        private void PushAntennaSnapshot(int antennaOffset)
        {
            StreamWriter? writer;
            string? response = null;
            lock (stateLock)
            {
                writer = activeWriter;
                if (clientConnected && antennaOffset >= 0 && antennaOffset < antennas.Count)
                {
                    int antenna = antennas[antennaOffset];
                    response = BuildMessage(
                        "pmstat",
                        "2",
                        $"A{antenna}",
                        ToHex(GetTagForAntenna_NoLock(antenna)));
                }
            }

            PushResponse(writer, response);
        }

        private void PushResponse(StreamWriter? writer, string? response)
        {
            if (writer is null || response is null)
            {
                return;
            }

            // The station action is synchronous. Wait until the updated polling value is on the
            // wire before raising the OPC trigger, matching a real carrier already under the reader.
            try
            {
                WriteResponseAsync(writer, response, CancellationToken.None).GetAwaiter().GetResult();
                SetResponse(response);
            }
            catch (Exception ex)
            {
                // A disconnect between tag injection and the push must not abort the station action.
                SetError($"Immediate polling update failed: {ex.Message}");
            }
        }

        private async Task WriteResponseAsync(
            StreamWriter writer,
            string response,
            CancellationToken cancellationToken)
        {
            await writerLock.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                await writer.WriteAsync(response).ConfigureAwait(false);
                await writer.FlushAsync().ConfigureAwait(false);
            }
            finally
            {
                writerLock.Release();
            }
        }

        private string HandleCommand(string line)
        {
            string[] parts = line.Split(',', StringSplitOptions.None);
            string command = parts.Length > 0 ? parts[0].Trim() : string.Empty;

            return command switch
            {
                "scan" => BuildScanResponse(),
                "pmstart" => HandlePmStart(parts),
                "rdma" => HandleRdma(parts),
                "alive" => BuildMessage("alive", "0", "OK"),
                "pmstop" => HandlePmStop(),
                _ => BuildMessage("ack", "0", "OK")
            };
        }

        private string HandlePmStart(IReadOnlyList<string> parts)
        {
            int antenna = antennaBase;
            if (parts.Count >= 3 && int.TryParse(parts[2], out int parsedAntenna))
            {
                antenna = parsedAntenna;
            }

            lock (stateLock)
            {
                pollingAntennas.Add(antenna);
                activeAntenna = antenna;
                currentTag = GetTagForActiveAntenna_NoLock();
            }

            return BuildMessage("ack", "0", "0");
        }

        private string HandlePmStop()
        {
            lock (stateLock)
            {
                pollingAntennas.Clear();
            }

            return BuildMessage("ack", "0", "0");
        }

        private string BuildScanResponse()
        {
            var payload = new List<string> { "0", "0:2:0100:0100" };
            payload.AddRange(antennas.Select(antenna => $"{antenna}:6:0300:0203"));
            return BuildMessage("ack", payload.ToArray());
        }

        private string HandleRdma(IReadOnlyList<string> parts)
        {
            string tagHex;
            int antenna = antennaBase;

            // Henry: PaVis can request a direct read for a specific antenna.
            // The simulator must resolve the same controller+antenna slot model as PaVis (RI:offset),
            // otherwise SM/AOI reads can fall back to the reader default tag instead of the real carrier TAG_ID.
            if (parts.Count >= 3)
            {
                antenna = ParseAntennaArgument(parts[2], antennaBase);
            }

            lock (stateLock)
            {
                activeAntenna = antenna;
                currentTag = GetTagForActiveAntenna_NoLock();
                // Henry: WP/TS already build TAG_ID from the legacy short RFID payload path.
                // Keep rdma aligned with that same short form, otherwise SM/AOI read a different
                // (longer) TAG_ID than the one created earlier in WP/TS and reload the wrong carrier row.
                tagHex = ToLegacyShortHex(ToHex(currentTag));
            }

            return BuildMessage("ack", "0", tagHex);
        }

        private static int ParseAntennaArgument(string rawValue, int defaultValue)
        {
            if (string.IsNullOrWhiteSpace(rawValue))
            {
                return defaultValue;
            }

            string normalized = rawValue.Trim().TrimStart('A', 'a');
            return int.TryParse(normalized, out int parsedAntenna)
                ? parsedAntenna
                : defaultValue;
        }

        private string GetTagForActiveAntenna_NoLock()
            => GetTagForAntenna_NoLock(activeAntenna);

        private string GetTagForAntenna_NoLock(int antenna)
        {
            int antennaOffset = ResolveAntennaOffset(antenna, antennaBase);
            if (antennaTags.TryGetValue(antennaOffset, out var slotTag))
            {
                return slotTag;
            }

            return currentTag;
        }

        private static int ResolveAntennaOffset(int rawAntennaValue, int antennaBaseValue)
        {
            // Henry: PaVis does not use the raw AI value directly as offset.
            // It first applies ANTtoHEX(rawAI), then converts that HEX text back to a decimal number,
            // then subtracts RFIDminAnt. Example: 70 -> "46" -> 46 -> 46-41 = 5.
            string antennaAsHexText = rawAntennaValue.ToString("X");
            int normalizedAntennaValue = int.Parse(antennaAsHexText);
            return normalizedAntennaValue - antennaBaseValue;
        }

        private static string BuildMessage(string command, params string[] payload)
        {
            string body = string.Join(",", (new[] { command }).Concat(payload)) + ",#";
            int lrc = 0;
            foreach (char c in body)
            {
                lrc += c;
            }

            return body + lrc.ToString("x4") + "\r\n";
        }

        private static async Task<string?> ReadCommandAsync(NetworkStream stream, CancellationToken cancellationToken)
        {
            var buffer = new List<byte>(128);
            var oneByte = new byte[1];

            while (!cancellationToken.IsCancellationRequested)
            {
                int bytesRead = await stream.ReadAsync(oneByte.AsMemory(0, 1), cancellationToken).ConfigureAwait(false);
                if (bytesRead == 0)
                {
                    return buffer.Count == 0 ? null : Encoding.ASCII.GetString(buffer.ToArray());
                }

                byte value = oneByte[0];
                if (value == '\r')
                {
                    break;
                }

                if (value != '\n')
                {
                    buffer.Add(value);
                }
            }

            return Encoding.ASCII.GetString(buffer.ToArray());
        }

        private static string ToHex(string value)
        {
            var bytes = Encoding.ASCII.GetBytes(value);
            var builder = new StringBuilder(bytes.Length * 2);
            foreach (byte b in bytes)
            {
                builder.Append(b.ToString("x2"));
            }

            return builder.ToString();
        }

        private static string ToLegacyShortHex(string fullHex)
        {
            if (string.IsNullOrEmpty(fullHex))
            {
                return fullHex;
            }

            return fullHex.Length <= 8
                ? fullHex
                : fullHex.Substring(0, 8);
        }

        private void SetCommand(string value)
        {
            lock (stateLock)
            {
                lastCommand = value;
            }
        }

        private void SetResponse(string value)
        {
            lock (stateLock)
            {
                lastResponse = value.TrimEnd('\r', '\n');
            }
        }

        private void SetError(string value)
        {
            lock (stateLock)
            {
                lastError = value;
            }
        }
    }
}
