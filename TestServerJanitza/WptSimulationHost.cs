using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace TestServerJanitza
{
    sealed class WptSimulationHost
    {
        private readonly List<WptClientSimulator> clients;
        private bool started;

        public WptSimulationHost()
        {
            clients = SimulationConfig.WptStations
                .Select(name => new WptClientSimulator(name, SimulationConfig.WptServerHost, SimulationConfig.WptServerPort))
                .ToList();
        }

        public string StateSummary
        {
            get
            {
                var snapshots = GetSnapshots();
                int connected = snapshots.Count(x => x.Connected);
                string mode = started ? "ACTIVE" : "OFF";
                return $"{mode} {connected}/{snapshots.Count} -> {SimulationConfig.WptServerHost}:{SimulationConfig.WptServerPort}";
            }
        }

        public IReadOnlyList<WptClientSnapshot> GetSnapshots()
            => clients.Select(x => x.Snapshot()).ToList();

        public void ClearStart2Ready(string stationName)
        {
            var client = clients.FirstOrDefault(x => x.Name.Equals(stationName, StringComparison.OrdinalIgnoreCase));
            client?.ClearStart2Ready();
        }

        public void ForceReconnect(string stationName)
        {
            var index = clients.FindIndex(x => x.Name.Equals(stationName, StringComparison.OrdinalIgnoreCase));
            if (index < 0)
            {
                return;
            }

            var oldClient = clients[index];
            oldClient.Dispose();

            var newClient = new WptClientSimulator(stationName, SimulationConfig.WptServerHost, SimulationConfig.WptServerPort);
            clients[index] = newClient;

            if (started)
            {
                newClient.Start();
            }
        }

        public async Task RestartClientAsync(string stationName)
        {
            var index = clients.FindIndex(x => x.Name.Equals(stationName, StringComparison.OrdinalIgnoreCase));
            if (index < 0)
            {
                return;
            }

            var oldClient = clients[index];
            await oldClient.StopAsync().ConfigureAwait(false);
            oldClient.Dispose();

            var newClient = new WptClientSimulator(stationName, SimulationConfig.WptServerHost, SimulationConfig.WptServerPort);
            clients[index] = newClient;

            if (started)
            {
                newClient.Start();
            }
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
