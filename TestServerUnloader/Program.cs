using Opc.UaFx;
using Opc.UaFx.Server;
using System;
using System.Threading;

namespace TestServerUnloader
{
    class Program
    {
        // OPC UA variables (nodes) - shared across methods
        private static OpcDataVariableNode<string> incomingProductIdNode;
        private static OpcDataVariableNode<int> incomingStatusNode;
        private static OpcDataVariableNode<int> receivedCountNode;
        private static OpcDataVariableNode<bool> readyToUnloadNode;

        // Tracking variables
        private static int receivedCount = 0;
        private static string lastProductId = "N/A";
        private static int lastStatus = 0;

        static void Main(string[] args)
        {
            Console.WriteLine("=== TestServerUnloader - OPC UA Simulation ===");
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
                "opc.tcp://localhost:4841",
                incomingProductIdNode,
                incomingStatusNode,
                receivedCountNode,
                readyToUnloadNode))
            {
                // Subscribe to value changes to detect when OpcUaBridge writes
                incomingProductIdNode.BeforeApplyChanges += OnProductIdChanged;
                incomingStatusNode.BeforeApplyChanges += OnStatusChanged;

                server.Start();
                Console.WriteLine("✓ Server started successfully!");
                Console.WriteLine();
                Console.WriteLine("Server URL: opc.tcp://localhost:4841");
                Console.WriteLine();
                Console.WriteLine("Available nodes:");
                Console.WriteLine("  - ns=2;s=IncomingProductID");
                Console.WriteLine("  - ns=2;s=IncomingStatus");
                Console.WriteLine("  - ns=2;s=ReceivedCount");
                Console.WriteLine("  - ns=2;s=ReadyToUnload");
                Console.WriteLine();
                Console.WriteLine("Waiting for data from OpcUaBridge...");
                Console.WriteLine("Press CTRL+C to stop the server...");
                Console.WriteLine();

                // Keep server running and update status every 5 seconds
                while (true)
                {
                    try
                    {
                        UpdateStatus(server);
                        Thread.Sleep(5000); // Wait 5 seconds before next update
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error: {ex.Message}");
                    }
                }
            }
        }

        /// <summary>
        /// Configure OPC UA license
        /// Note: For test servers, we use evaluation mode (no server license needed)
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
        /// Create OPC UA nodes (variables) for the Unloader module
        /// </summary>
        private static void CreateNodes()
        {
            // Create data variable nodes with initial values
            // These nodes will RECEIVE data from OpcUaBridge
            incomingProductIdNode = new OpcDataVariableNode<string>("IncomingProductID", "N/A");
            incomingStatusNode = new OpcDataVariableNode<int>("IncomingStatus", 0);
            receivedCountNode = new OpcDataVariableNode<int>("ReceivedCount", 0);
            readyToUnloadNode = new OpcDataVariableNode<bool>("ReadyToUnload", false);
        }

        /// <summary>
        /// Event handler called when ProductID changes (written by OpcUaBridge)
        /// </summary>
        private static void OnProductIdChanged(object sender, OpcNodeChangesEventArgs e)
        {
            string newProductId = incomingProductIdNode.Value;
            if (newProductId != lastProductId && newProductId != "N/A")
            {
                lastProductId = newProductId;
                receivedCount++;
                receivedCountNode.Value = receivedCount;

                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] ✓ NEW PRODUCT RECEIVED: {newProductId} (Total: {receivedCount})");
                Console.ResetColor();
            }
        }

        /// <summary>
        /// Event handler called when Status changes (written by OpcUaBridge)
        /// </summary>
        private static void OnStatusChanged(object sender, OpcNodeChangesEventArgs e)
        {
            int newStatus = incomingStatusNode.Value;
            if (newStatus != lastStatus)
            {
                lastStatus = newStatus;
                string statusText = newStatus switch
                {
                    0 => "Idle",
                    1 => "Loading",
                    2 => "Ready",
                    _ => "Unknown"
                };

                Console.ForegroundColor = ConsoleColor.Cyan;
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] ↻ Status changed: {statusText} ({newStatus})");
                Console.ResetColor();

                // Update ReadyToUnload based on status
                readyToUnloadNode.Value = (newStatus == 2);
            }
        }

        /// <summary>
        /// Update status display (called every 5 seconds)
        /// </summary>
        private static void UpdateStatus(OpcServer server)
        {
            // Apply any pending changes
            receivedCountNode.ApplyChanges(server.SystemContext);
            readyToUnloadNode.ApplyChanges(server.SystemContext);

            // Display current state (dimmed)
            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Current: ProductID={lastProductId}, " +
                              $"Status={lastStatus}, Count={receivedCount}, Ready={readyToUnloadNode.Value}");
            Console.ResetColor();
        }
    }
}
