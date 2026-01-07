using Opc.UaFx;
using Opc.UaFx.Server;
using System;
using System.Threading;

namespace TestServerLoader
{
    class Program
    {
        // OPC UA variables (nodes) - shared across methods
        private static OpcDataVariableNode<string> productIdNode;
        private static OpcDataVariableNode<int> statusNode;
        private static OpcDataVariableNode<int> counterNode;
        private static OpcDataVariableNode<double> temperatureNode;

        // Simulation variables
        private static int currentCounter = 0;
        private static Random random = new Random();

        static void Main(string[] args)
        {
            Console.WriteLine("=== TestServerLoader - OPC UA Simulation ===");
            Console.WriteLine();

            // 1. Configure OPC UA license
            ConfigureLicense();
            Console.WriteLine("✓ License configured");

            // 2. Create OPC UA nodes
            CreateNodes();
            Console.WriteLine("✓ Nodes created");

            // 3. Create and start OPC UA server
            Console.WriteLine("Starting OPC UA server...");
            using (var server = new OpcServer(
                "opc.tcp://localhost:4840",
                productIdNode,
                statusNode,
                counterNode,
                temperatureNode))
            {
                server.Start();
                Console.WriteLine("✓ Server started successfully!");
                Console.WriteLine();
                Console.WriteLine("Server URL: opc.tcp://localhost:4840");
                Console.WriteLine();
                Console.WriteLine("Available nodes:");
                Console.WriteLine("  - ns=2;s=ProductID");
                Console.WriteLine("  - ns=2;s=Status");
                Console.WriteLine("  - ns=2;s=Counter");
                Console.WriteLine("  - ns=2;s=Temperature");
                Console.WriteLine();
                Console.WriteLine("Press CTRL+C to stop the server...");
                Console.WriteLine();

                // 4. Simulation loop - update variables every 3 seconds
                while (true)
                {
                    try
                    {
                        SimulateLoaderProcess(server);
                        Thread.Sleep(3000); // Wait 3 seconds before next update
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error in simulation: {ex.Message}");
                    }
                }
            }
        }

        /// <summary>
        /// Configure OPC UA license
        /// Note: For test servers, we use evaluation mode (no server license needed)
        /// The client license is from OpcUaBridge, but server runs in evaluation mode
        /// </summary>
        private static void ConfigureLicense()
        {
            // Client license (not used for this test server, but configured for consistency)
            string licenseCode2022 = "AALOERR5OO7EKFNQCABINGCH6TYOVHPLFC2QCU4BRLJY37ZH45D3MXUJXCHIOEGSDCZZBJWGHUWWXQ5HKWI7OFVYYMERDPQDC7ZW7ZTLKLMBGJAY4JMFD2QR6WVEEIC2YBBPBRGK6SBRI4DBXF4NGVKZUATMW3VI7EALG5FQNSETIIPJGXODOCL2FPO55TO5D4GPJROX5FHSUSALQX56E6NCBRCDX35VJBWLQDD4QANXIWUKO7D3Q7SWDDL55ZZCSN7NLHKB3W5O524VIXFPLVJIYKM5EXGIXGQGJMUU4UUFH35ZAWGYY2P3R3RMJVJLRSRSVMHPY4LGLHGFXDBMNGBQNN3WAK3WP73IGCJTPE3WCZLD34MDSFYJGDGL6VMXOALFWMT5OA6GSEI7JMMJGYDA62JH2RW6U4JESXQAHGR55RBJ36FOZXJQH2T4DQNOZDI2XWTNTRKH7LLH2CLCET2YNXF43EJSDZBTWX5MXJY52XDJS6FP4YBLELMLDH6VPAOOKWRAGGNI3ZUG64Q3ERU2X4724A5TF2QGZCDW6KPV6ZFW5OTAETZOQKST4ZIHQGP5TADYOC6T26LWTVID7FK6FN75NKD6O775QB5GKSBNXYMHJIN4Y75OPFK656E2HFWK66TMFYJV4OYXRHWMYNLOEAZLL2SRKYWNXLPHPF5NLRSOFQVSK54SEKU5XM2KSN3VZRYFIU7ZAPP3X67CUAPF2Q42VEASPZZ3HT33JJYIQI3LJMBBSSRQ3EYRX4RM4EQHTXFVUSKH3SNLPJJINK7EZ5EMYUES5FCQBQEAXPWXMYMX72DWIQC4SHDPDRYAIYR5ZZXNICHTRH2BP6TYFVYBBRHMW7CCM4VV7FB64LXSHE44XUN6TM2KD4NVAD3RZWCNORNKJMKX2KNE642LBYG5OX6J64OWBWUENNM32TORRVNKNGCSAHTOIWBEHVHGGHTKYTUKYAGQJR2WBEE3MUORIOANUVDG4GZXO7V5SLXDNJ7QBXV4QJDJHDQDU4G777KIJ7AZQANDGYLGXRO4N7ZVXLC4HFZAS6MTDR5M5BBJNTWIGBWDGGGJQLK3C7A3G4YSCVUVEJ6NTDUAZORHKEHAGCGY7ZELERZ4FNEWQS3FA4TNCUKGLG2EU52ZWVFYJOIOULRZEVUJ6EKRUMWUP2E6UWYPCR6E55MWUZULJGMADB7BTSOKNBSU6X5JO7J6P5MGH7ABDVIHBRT22OAYMLIWRTXTHK6BGNWOUUVFACTE4RB";

            Opc.UaFx.Client.Licenser.LicenseKey = licenseCode2022;

            // Server runs in EVALUATION MODE (no license configured)
            // This is sufficient for test servers - has some limitations but fully functional
            // Opc.UaFx.Server.Licenser.LicenseKey is NOT set (evaluation mode)
        }

        /// <summary>
        /// Create OPC UA nodes (variables) for the Loader module
        /// </summary>
        private static void CreateNodes()
        {
            // Create data variable nodes with initial values
            // NodeId format: ns=2;s=VariableName
            productIdNode = new OpcDataVariableNode<string>("ProductID", "PROD-0000");
            statusNode = new OpcDataVariableNode<int>("Status", 0); // 0 = Idle
            counterNode = new OpcDataVariableNode<int>("Counter", 0);
            temperatureNode = new OpcDataVariableNode<double>("Temperature", 22.5);
        }

        /// <summary>
        /// Simulate the loader process by updating variable values
        /// </summary>
        private static void SimulateLoaderProcess(OpcServer server)
        {
            // Cycle through statuses: Idle (0) → Loading (1) → Ready (2) → Idle
            int currentStatus = statusNode.Value;
            int nextStatus = (currentStatus + 1) % 3;

            // Update status
            statusNode.Value = nextStatus;

            // If status becomes "Ready", increment counter and change ProductID
            if (nextStatus == 2) // Ready
            {
                currentCounter++;
                counterNode.Value = currentCounter;
                productIdNode.Value = $"PROD-{currentCounter:D4}";
            }

            // Simulate temperature fluctuation (22°C ± 2°C)
            temperatureNode.Value = 22.0 + (random.NextDouble() * 4.0 - 2.0);

            // Apply changes to notify clients (important for OPC UA subscriptions)
            productIdNode.ApplyChanges(server.SystemContext);
            statusNode.ApplyChanges(server.SystemContext);
            counterNode.ApplyChanges(server.SystemContext);
            temperatureNode.ApplyChanges(server.SystemContext);

            // Log current state
            string statusText = nextStatus switch
            {
                0 => "Idle",
                1 => "Loading",
                2 => "Ready",
                _ => "Unknown"
            };

            Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Status: {statusText,-8} | " +
                              $"ProductID: {productIdNode.Value,-10} | " +
                              $"Counter: {counterNode.Value,4} | " +
                              $"Temp: {temperatureNode.Value:F1}°C");
        }
    }
}
