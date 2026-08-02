using System;
using System.Linq;

namespace TestServerJanitza
{
    static class ConsoleDashboard
    {
        public static void PrintStartupHeader()
        {
            Console.WriteLine($"=== {SimulationConfig.SimulatorTitle} ===");
            Console.WriteLine("VTest 2: OPC UA + minimal WPT login clients active.");
            Console.WriteLine();
            Console.WriteLine($"Config target: {SimulationConfig.ActiveProfileTargetDescription}");
            Console.WriteLine("Station runtime config:");
            foreach (var line in SimulationConfig.StationModeDisplayLines)
            {
                Console.WriteLine($"  {line}");
            }

            if (SimulationConfig.ConfigurationWarnings.Count > 0)
            {
                Console.WriteLine();
                Console.WriteLine("Configuration warnings:");
                foreach (var warning in SimulationConfig.ConfigurationWarnings)
                {
                    Console.WriteLine($"  {warning}");
                }
            }

            Console.WriteLine();
        }

        public static void PrintStatus(SimulationRuntime runtime, string mode)
        {
            Console.WriteLine("Status:");
            Console.WriteLine($"  OPC  : {(runtime.OpcReady ? "READY" : "OFF")}");
            Console.WriteLine($"  WPT  : {runtime.Wpt.StateSummary}");
            Console.WriteLine($"  APtool CAM : {runtime.AptoolCamera.StateSummary}");
            Console.WriteLine($"  AOI  : {runtime.Aoi.StateSummary}");
            Console.WriteLine($"  RFID : {runtime.Rfid.StateSummary}");
            Console.WriteLine($"  Mode : {mode}");
            Console.WriteLine();

            var wptSnapshots = runtime.Wpt.GetSnapshots();
            if (wptSnapshots.Count > 0)
            {
                Console.WriteLine("WPT Clients:");
                foreach (var snapshot in wptSnapshots.OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase))
                {
                    string connected = snapshot.Connected ? "ONLINE " : "OFFLINE";
                    Console.WriteLine($"  {connected} {snapshot.Name} | {snapshot.LastEvent} | last={snapshot.LastServerCommand} | error={snapshot.LastError}");
                }

                Console.WriteLine();
            }

            var aptoolSnapshots = runtime.AptoolCamera.GetSnapshots();
            if (aptoolSnapshots.Count > 0)
            {
                Console.WriteLine("APtool Camera Clients:");
                foreach (var snapshot in aptoolSnapshots.OrderBy(x => x.StationName, StringComparer.OrdinalIgnoreCase))
                {
                    string connected = snapshot.Connected ? "ONLINE " : "OFFLINE";
                    string ready = snapshot.ReadyForStart2 ? "ready" : "wait";
                    // Henry: Show pending IVP repair state explicitly so the operator knows
                    // whether F6 can send the simulated GÖPEL Command 1 result.
                    string ivpRepair = snapshot.IvpRepairPending ? "pending" : "none";
                    Console.WriteLine($"  {connected} {snapshot.StationName} ({snapshot.CameraName}) | {snapshot.LastEvent} | prog={snapshot.LastProgram} | start2={ready} | ivp-repair={ivpRepair} | error={snapshot.LastError}");
                }

                Console.WriteLine();
            }

            var rfidSnapshots = runtime.Rfid.GetSnapshots();
            if (rfidSnapshots.Count > 0)
            {
                Console.WriteLine("RFID Readers:");
                foreach (var snapshot in rfidSnapshots.OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase))
                {
                    string state = snapshot.ClientConnected
                        ? "ONLINE "
                        : (snapshot.Listening ? "LISTEN " : "OFFLINE");
                    Console.WriteLine($"  {state} {snapshot.Name} {snapshot.Endpoint} | cmd={snapshot.LastCommand} | tag={snapshot.CurrentTag} | slots={snapshot.SlotTags}");
                }

                Console.WriteLine();
            }
        }
    }
}
