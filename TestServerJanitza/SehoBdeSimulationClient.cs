// Henry: CREATED 2026-08-26 - client half of the local BDE bridge. It does not emulate FTP or
// OPC itself; those responsibilities stay in TestServerSEHO, matching the real SEHO boundaries.

using System.Net.Sockets;
using System.Text;

namespace TestServerJanitza;

internal static class SehoBdeSimulationClient
{
    // Henry: ADDED 2026-09-01 — TestServerSEHO owns the Welle/Fluxer OPC nodes, so Janitza
    // asks it to drain counters before raising the SPS Feierabend request to the LS.
    public static async Task<(bool Success, string Detail)> StartFeierabendDrainAsync(
        SehoBdeSimulationConfig config, FeierabendSimulationConfig simulation)
    {
        if (!config.Active) return (false, "SehoBdeSimulation control is inactive in Base.xml");
        try
        {
            using var timeout = new CancellationTokenSource(Math.Max(1, config.TimeoutMs));
            using var client = new TcpClient();
            await client.ConnectAsync(config.Host, config.Port, timeout.Token).ConfigureAwait(false);
            using var stream = client.GetStream();
            using var writer = new StreamWriter(stream, new UTF8Encoding(false), leaveOpen: true) { AutoFlush = true, NewLine = "\n" };
            using var reader = new StreamReader(stream, Encoding.UTF8, leaveOpen: true);
            await writer.WriteLineAsync($"FEIERABEND;WELLE={simulation.InitialWelleFrames};FLUXER={simulation.InitialFluxerFrames};STEPMS={simulation.StepDelayMs}").ConfigureAwait(false);
            string? response = await reader.ReadLineAsync(timeout.Token).ConfigureAwait(false);
            return response is not null && response.StartsWith("OK;FEIERABEND_STARTED", StringComparison.OrdinalIgnoreCase)
                ? (true, response)
                : (false, response ?? "FEIERABEND control closed without response");
        }
        catch (Exception exception)
        {
            return (false, exception.Message);
        }
    }

    public static async Task<(bool Success, string Detail)> CreateResultAsync(
        SehoBdeSimulationConfig config,
        string tagId)
    {
        if (!config.Active) return (false, "SehoBdeSimulation is inactive in Base.xml");
        if (string.IsNullOrWhiteSpace(tagId)) return (false, "TagId is empty");

        try
        {
            using var timeout = new CancellationTokenSource(Math.Max(1, config.TimeoutMs));
            using var client = new TcpClient();
            await client.ConnectAsync(config.Host, config.Port, timeout.Token).ConfigureAwait(false);
            using var stream = client.GetStream();
            using var writer = new StreamWriter(stream, new UTF8Encoding(false), leaveOpen: true) { AutoFlush = true, NewLine = "\n" };
            using var reader = new StreamReader(stream, Encoding.UTF8, leaveOpen: true);
            await writer.WriteLineAsync($"CREATE;TAG={tagId.Trim()};STATE={config.State.Trim()}").ConfigureAwait(false);
            var response = await reader.ReadLineAsync(timeout.Token).ConfigureAwait(false);
            return response is not null && response.StartsWith("OK;", StringComparison.OrdinalIgnoreCase)
                ? (true, response)
                : (false, response ?? "BDE control closed without response");
        }
        catch (Exception exception)
        {
            return (false, exception.Message);
        }
    }
}
