using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace TestServerJanitza
{
    sealed class RfidSimulationHost
    {
        // Henry: Keyed by original reader index (0–3) so SetCurrentTag(readerIndex, ...) still
        // hits the right reader when some are disabled. A List would shift indices after filtering.
        private readonly Dictionary<int, RfidReaderServer> readers;
        private bool started;

        public RfidSimulationHost()
        {
            readers = new Dictionary<int, RfidReaderServer>();
            var allReaders = SimulationConfig.RfidReaders;
            for (int i = 0; i < allReaders.Count; i++)
            {
                var reader = allReaders[i];
                if (SimulationConfig.DisabledRfidReaders.Contains(reader.Name))
                {
                    continue;
                }

                readers[i] = new RfidReaderServer(
                    reader.Name,
                    reader.Host,
                    reader.Port,
                    i,
                    41,
                    SimulationConfig.GetRfidAntennas(reader.Name),
                    $"JAN{i + 1:00000}");
            }
        }

        public string StateSummary
        {
            get
            {
                var snapshots = GetSnapshots();
                int listening = snapshots.Count(x => x.Listening);
                int connected = snapshots.Count(x => x.ClientConnected);
                string mode = started ? "ACTIVE" : "OFF";
                return $"{mode} listen={listening}/{snapshots.Count} conn={connected}/{snapshots.Count}";
            }
        }

        public IReadOnlyList<RfidReaderSnapshot> GetSnapshots()
            => readers.Values.Select(x => x.Snapshot()).ToList();

        public void SetCurrentTag(int readerIndex, string tag)
        {
            if (!readers.TryGetValue(readerIndex, out var reader))
            {
                return;
            }

            reader.SetCurrentTag(tag);
        }

        public void SetCurrentTag(int readerIndex, int antennaOffset, string tag)
        {
            if (!readers.TryGetValue(readerIndex, out var reader))
            {
                return;
            }

            reader.SetCurrentTag(antennaOffset, tag);
        }

        public void Start()
        {
            if (started)
            {
                return;
            }

            started = true;
            foreach (var reader in readers.Values)
            {
                reader.Start();
            }
        }

        public async Task StopAsync()
        {
            if (!started)
            {
                return;
            }

            started = false;
            foreach (var reader in readers.Values)
            {
                await reader.StopAsync().ConfigureAwait(false);
            }
        }
    }
}
