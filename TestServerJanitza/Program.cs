using Opc.UaFx;
using Opc.UaFx.Server;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using System.Threading.Tasks;

namespace TestServerJanitza
{
    enum StationKind
    {
        WP,
        TS,
        Simple
    }

    abstract class StructuredOpcData : OpcData
    {
        protected StructuredOpcData(IOpcDataStore dataStore)
            : base(dataStore)
        {
        }

        protected T ReadField<T>(string name, T fallback = default!)
        {
            var value = DataStore.Get<T>(name);
            if (value is null)
            {
                return fallback;
            }

            return value;
        }

        protected void WriteField<T>(string name, T value)
            => DataStore.Set(name, value);
    }

    sealed class MemoryDataStore : IOpcDataStore
    {
        private readonly Dictionary<string, object?> values = new(StringComparer.Ordinal);

        public T Get<T>(string name)
        {
            if (values.TryGetValue(name, out var value) && value is T typedValue)
            {
                return typedValue;
            }

            return default!;
        }

        public void Set<T>(string name, T value)
            => values[name] = value;
    }

    [OpcDataType("JanitzaBaseStation", "urn:janitza-test-server")]
    [OpcDataTypeEncoding("JanitzaBaseStation.Binary", "urn:janitza-test-server")]
    [OpcDataTypeMembers(OpcMemberOrigins.Property | OpcMemberOrigins.Public)]
    class BaseStationData : StructuredOpcData
    {
        public BaseStationData(IOpcDataStore dataStore)
            : base(dataStore)
        {
        }

        public bool bTrigger
        {
            get => ReadField(nameof(bTrigger), false);
            set => WriteField(nameof(bTrigger), value);
        }

        public bool bTrigger2
        {
            get => ReadField(nameof(bTrigger2), false);
            set => WriteField(nameof(bTrigger2), value);
        }

        // Henry: Optional Janitza AP handshake output from PaVis.
        // PaVis sets this after consuming bTrigger2 so the SPS can safely reset the trigger for the next button step.
        public bool bTrigger2Ack
        {
            get => ReadField(nameof(bTrigger2Ack), false);
            set => WriteField(nameof(bTrigger2Ack), value);
        }

        public bool bTrigger3
        {
            get => ReadField(nameof(bTrigger3), false);
            set => WriteField(nameof(bTrigger3), value);
        }

        public bool bSensor
        {
            get => ReadField(nameof(bSensor), false);
            set => WriteField(nameof(bSensor), value);
        }

        public bool bSensor2
        {
            get => ReadField(nameof(bSensor2), false);
            set => WriteField(nameof(bSensor2), value);
        }

        public bool bSensor_gerade
        {
            get => ReadField(nameof(bSensor_gerade), false);
            set => WriteField(nameof(bSensor_gerade), value);
        }

        public bool bSensor_links
        {
            get => ReadField(nameof(bSensor_links), false);
            set => WriteField(nameof(bSensor_links), value);
        }

        public bool bSensor_rechts
        {
            get => ReadField(nameof(bSensor_rechts), false);
            set => WriteField(nameof(bSensor_rechts), value);
        }

        public bool bStau_gerade
        {
            get => ReadField(nameof(bStau_gerade), false);
            set => WriteField(nameof(bStau_gerade), value);
        }

        public bool bStau_links
        {
            get => ReadField(nameof(bStau_links), false);
            set => WriteField(nameof(bStau_links), value);
        }

        public bool bStau_rechts
        {
            get => ReadField(nameof(bStau_rechts), false);
            set => WriteField(nameof(bStau_rechts), value);
        }

        public bool bFreigabe
        {
            get => ReadField(nameof(bFreigabe), false);
            set => WriteField(nameof(bFreigabe), value);
        }

        public bool bFreigabe2
        {
            get => ReadField(nameof(bFreigabe2), false);
            set => WriteField(nameof(bFreigabe2), value);
        }

        public bool bFreigabe3
        {
            get => ReadField(nameof(bFreigabe3), false);
            set => WriteField(nameof(bFreigabe3), value);
        }

        public bool bFreigabe_SMEMA
        {
            get => ReadField(nameof(bFreigabe_SMEMA), false);
            set => WriteField(nameof(bFreigabe_SMEMA), value);
        }

        public bool bBereit
        {
            get => ReadField(nameof(bBereit), false);
            set => WriteField(nameof(bBereit), value);
        }

        public bool bFehler
        {
            get => ReadField(nameof(bFehler), false);
            set => WriteField(nameof(bFehler), value);
        }

        public bool bTaster
        {
            get => ReadField(nameof(bTaster), false);
            set => WriteField(nameof(bTaster), value);
        }

        public bool bTaster_LED
        {
            get => ReadField(nameof(bTaster_LED), false);
            set => WriteField(nameof(bTaster_LED), value);
        }

        public bool bNiederhalter
        {
            get => ReadField(nameof(bNiederhalter), false);
            set => WriteField(nameof(bNiederhalter), value);
        }

        public bool bAktiv
        {
            get => ReadField(nameof(bAktiv), false);
            set => WriteField(nameof(bAktiv), value);
        }

        // Henry: Expose the confirmed IVP PLC mode bit in the OPC simulation.
        // Keep it false by default because IVP/AP mode is a later, separate test case.
        public bool bAPModeEin
        {
            get => ReadField(nameof(bAPModeEin), false);
            set => WriteField(nameof(bAPModeEin), value);
        }

        // Henry: M_TSB must wait for the real IVP buffer-ready input before publishing
        // the IVP direction. Expose it explicitly so the simulator can test both states.
        public bool bBufferReady
        {
            get => ReadField(nameof(bBufferReady), false);
            set => WriteField(nameof(bBufferReady), value);
        }

        [DataMember(Name = "bBürsten")]
        public bool bBuersten
        {
            get => ReadField("bBürsten", false);
            set => WriteField("bBürsten", value);
        }

        public bool bTriggerP
        {
            get => ReadField(nameof(bTriggerP), false);
            set => WriteField(nameof(bTriggerP), value);
        }

        public bool bSensorP
        {
            get => ReadField(nameof(bSensorP), false);
            set => WriteField(nameof(bSensorP), value);
        }

        public bool bEinlaufAOI
        {
            get => ReadField(nameof(bEinlaufAOI), false);
            set => WriteField(nameof(bEinlaufAOI), value);
        }

        public bool bAOI_Ready
        {
            get => ReadField(nameof(bAOI_Ready), false);
            set => WriteField(nameof(bAOI_Ready), value);
        }

        public bool bAOI_IO
        {
            get => ReadField(nameof(bAOI_IO), false);
            set => WriteField(nameof(bAOI_IO), value);
        }

        public bool bAOI_NIO
        {
            get => ReadField(nameof(bAOI_NIO), false);
            set => WriteField(nameof(bAOI_NIO), value);
        }

        public bool bAOI_ERROR
        {
            get => ReadField(nameof(bAOI_ERROR), false);
            set => WriteField(nameof(bAOI_ERROR), value);
        }

        public bool bAOIaktiv
        {
            get => ReadField(nameof(bAOIaktiv), false);
            set => WriteField(nameof(bAOIaktiv), value);
        }

        // Henry: expose the exact Janitza SPS/OPC member name. AOItestMode is
        // reserved for the persistent TAG_ID database flag inside the LS.
        public bool bAOI_TestModeAktiv
        {
            get => ReadField(nameof(bAOI_TestModeAktiv), false);
            set => WriteField(nameof(bAOI_TestModeAktiv), value);
        }

        public bool bOK
        {
            get => ReadField(nameof(bOK), false);
            set => WriteField(nameof(bOK), value);
        }

        public bool bNOK
        {
            get => ReadField(nameof(bNOK), false);
            set => WriteField(nameof(bNOK), value);
        }

        [DataMember(Name = "bLEDgrün")]
        public bool bLEDgruen
        {
            get => ReadField("bLEDgrün", false);
            set => WriteField("bLEDgrün", value);
        }

        [DataMember(Name = "bLEDblau")]
        public bool bLEDblau
        {
            get => ReadField("bLEDblau", false);
            set => WriteField("bLEDblau", value);
        }

        [DataMember(Name = "bLEDweiss")]
        public bool bLEDweiss
        {
            get => ReadField("bLEDweiss", false);
            set => WriteField("bLEDweiss", value);
        }

        [DataMember(Name = "bLEDrot")]
        public bool bLEDrot
        {
            get => ReadField("bLEDrot", false);
            set => WriteField("bLEDrot", value);
        }

        public bool bStart_P
        {
            get => ReadField(nameof(bStart_P), false);
            set => WriteField(nameof(bStart_P), value);
        }

        public bool bBereit_P
        {
            get => ReadField(nameof(bBereit_P), false);
            set => WriteField(nameof(bBereit_P), value);
        }

        public bool bRun_P
        {
            get => ReadField(nameof(bRun_P), false);
            set => WriteField(nameof(bRun_P), value);
        }

        public bool bFertig_P
        {
            get => ReadField(nameof(bFertig_P), false);
            set => WriteField(nameof(bFertig_P), value);
        }

        public bool bOK_P
        {
            get => ReadField(nameof(bOK_P), false);
            set => WriteField(nameof(bOK_P), value);
        }

        public bool bNOK_P
        {
            get => ReadField(nameof(bNOK_P), false);
            set => WriteField(nameof(bNOK_P), value);
        }

        public string sLRID
        {
            get => ReadField(nameof(sLRID), "");
            set => WriteField(nameof(sLRID), value);
        }

        public ushort iRichtung
        {
            get => ReadField(nameof(iRichtung), (ushort)0);
            set => WriteField(nameof(iRichtung), value);
        }

        public ushort iRichtung2
        {
            get => ReadField(nameof(iRichtung2), (ushort)0);
            set => WriteField(nameof(iRichtung2), value);
        }

        public ushort iRichtungOK
        {
            get => ReadField(nameof(iRichtungOK), (ushort)0);
            set => WriteField(nameof(iRichtungOK), value);
        }

        public ushort iLage_unter_Antenne
        {
            get => ReadField(nameof(iLage_unter_Antenne), (ushort)0);
            set => WriteField(nameof(iLage_unter_Antenne), value);
        }

        public ushort iLage_beim_Ausfahren
        {
            get => ReadField(nameof(iLage_beim_Ausfahren), (ushort)0);
            set => WriteField(nameof(iLage_beim_Ausfahren), value);
        }
    }

    [OpcDataType("JanitzaDeviceStatus", "urn:janitza-test-server")]
    [OpcDataTypeEncoding("JanitzaDeviceStatus.Binary", "urn:janitza-test-server")]
    [OpcDataTypeMembers(OpcMemberOrigins.Property | OpcMemberOrigins.Public)]
    sealed class DeviceStatusData : StructuredOpcData
    {
        public DeviceStatusData(IOpcDataStore dataStore)
            : base(dataStore)
        {
        }

        public string Mode
        {
            get => ReadField(nameof(Mode), "RUN");
            set => WriteField(nameof(Mode), value);
        }
    }

    [OpcDataType("JanitzaWpStation", "urn:janitza-test-server")]
    [OpcDataTypeEncoding("JanitzaWpStation.Binary", "urn:janitza-test-server")]
    [OpcDataTypeMembers(OpcMemberOrigins.Property | OpcMemberOrigins.Public)]
    sealed class WpStationData : BaseStationData
    {
        public WpStationData(IOpcDataStore dataStore)
            : base(dataStore)
        {
        }
    }

    [OpcDataType("JanitzaTsStation", "urn:janitza-test-server")]
    [OpcDataTypeEncoding("JanitzaTsStation.Binary", "urn:janitza-test-server")]
    [OpcDataTypeMembers(OpcMemberOrigins.Property | OpcMemberOrigins.Public)]
    sealed class TsStationData : BaseStationData
    {
        public TsStationData(IOpcDataStore dataStore)
            : base(dataStore)
        {
        }
    }

    sealed class StationNodes
    {
        public string Name { get; }
        public StationKind Kind { get; }
        public OpcDataObject Data { get; }
        public OpcDataVariableNode Node { get; }
        public Dictionary<string, OpcDataVariableNode> FieldNodes { get; } = new(StringComparer.Ordinal);

        public StationNodes(string name, StationKind kind, OpcDataObject data)
        {
            Name = name;
            Kind = kind;
            Data = data;
            // Match the Omron production NodeIds used by Janitza (T1..., without the legacy "st" prefix).
            Node = new OpcDataVariableNode(name, data);

            foreach (var property in typeof(BaseStationData).GetProperties(BindingFlags.Instance | BindingFlags.Public))
            {
                var nodeId = $"{name}.{property.Name}";
                OpcDataVariableNode? fieldNode = property.PropertyType == typeof(bool)
                    ? new OpcDataVariableNode<bool>(nodeId, false)
                    : property.PropertyType == typeof(ushort)
                        ? new OpcDataVariableNode<ushort>(nodeId, 0)
                        : property.PropertyType == typeof(string)
                            ? new OpcDataVariableNode<string>(nodeId, string.Empty)
                            : null;

                if (fieldNode is not null)
                {
                    FieldNodes.Add(property.Name, fieldNode);
                }
            }
        }

        public IEnumerable<IOpcNode> GetNodes()
        {
            yield return Node;
            foreach (var fieldNode in FieldNodes.Values)
            {
                yield return fieldNode;
            }
        }
    }

    sealed class StationSelection
    {
        public char Selector { get; set; }
        public string Name { get; set; } = "";
        public StationKind Kind { get; set; }
    }

    class DummyNodeManager : OpcNodeManager
    {
        public DummyNodeManager(string namespaceUri)
            : base(namespaceUri, Array.Empty<string>()) { }

        protected override IEnumerable<IOpcNode> CreateNodes(OpcNodeReferenceCollection references)
            => Enumerable.Empty<IOpcNode>();
    }

    class JanitzaNodeManager : OpcNodeManager
    {
        private static readonly string[] WpStations =
        {
            "T1L1L_WPL1", "T1L1L_WPL2", "T1L1L_WPL3", "T1L1L_WPL4",
            "T2L1R_WPL1", "T2L1R_WPL2", "T2L1R_WPL3", "T2L1R_WPL4"
        };

        private static readonly string[] TsStations =
        {
            "T1L1L_TSFM1",
            "T2L1R_TSFM1",
            "T1L1L_TSBM1", "T1L1L_TSBM2", "T1L1L_TSBM3", "T1L1L_TSBM4",
            "T2L1R_TSBM1", "T2L1R_TSBM2", "T2L1R_TSBM3", "T2L1R_TSBM4",
            "T1L1M_TSBM1", "T2L1M_TSBM1"
        };

        private static readonly string[] SimpleStations =
        {
            "T1L0M_SMM1", "T2L0M_SMM1",
            "T1L0M_AOIM1", "T2L0M_AOIM1",
            "T1L1M_IVPM1", "T2L1M_IVPM1"
        };

        public OpcDataVariableNode DeviceStatusNode { get; private set; } = null!;
        public OpcDataVariableNode<string> DeviceStatusModeNode { get; private set; } = null!;
        public OpcDataVariableNode<bool> ToggleNode { get; private set; } = null!;
        public Dictionary<string, StationNodes> Stations { get; } = new(StringComparer.OrdinalIgnoreCase);

        public JanitzaNodeManager()
            : base("urn:janitza-test-server", Array.Empty<string>())
        {
            AfterWrite += HandleAfterWrite;
        }

        private void HandleAfterWrite(object sender, OpcNodeAccessEventArgs e)
        {
            foreach (var token in e.Tokens)
            {
                try
                {
                    var station = Stations.Values.FirstOrDefault(x =>
                        ReferenceEquals(token.Node, x.Node) ||
                        x.FieldNodes.Values.Any(node => ReferenceEquals(token.Node, node)));
                    if (station is null)
                    {
                        continue;
                    }

                    var rawValue = token.Value?.Value;
                    var field = station.FieldNodes.FirstOrDefault(x => ReferenceEquals(token.Node, x.Value));
                    if (!string.IsNullOrEmpty(field.Key))
                    {
                        Program.SetFieldValue(station.Data, field.Key, rawValue);
                        Program.WriteDiagnostics(
                            $"{station.Name} AfterWrite field={field.Key} valueType={rawValue?.GetType().Name ?? "null"} value={rawValue}");
                        continue;
                    }

                    Program.WriteDiagnostics(
                        $"{station.Name} AfterWrite attr={token.Attribute} valueType={rawValue?.GetType().Name ?? "null"} value={rawValue}");
                    Program.WriteIncomingStructuredDiagnostics(station.Name, rawValue, "AfterWrite.raw");

                    // Henry: PaVis writes CLR structured station objects (for example WpStationData),
                    // not only OpcDataObject instances. The simulator must sync from that incoming
                    // runtime object as well, otherwise local reads keep stale values like iRichtung=0.
                    Program.SyncStationDataFromStructuredValue(station, rawValue, "AfterWrite");
                    Program.WriteStationDiagnostics(station, "AfterWrite.synced");
                }
                catch (Exception ex)
                {
                    Program.WriteDiagnostics($"AfterWrite handler error: {ex.Message}");
                }
            }
        }

        private static OpcDataObject CreateStructuredValue<TData>()
        {
            var typeInfo = OpcData.GetTypeInfo(typeof(TData))
                ?? throw new InvalidOperationException($"No OPC type info registered for {typeof(TData).Name}.");
            return OpcData.New(typeInfo);
        }

        protected override IEnumerable<IOpcNode> CreateNodes(OpcNodeReferenceCollection references)
        {
            // Henry: PaVis uses two different OPC access patterns for the SPS mode.
            // It reads/writes the structured "DeviceStatus" object in SetOPCvalue/GetOPCvalue,
            // but subscribes separately to "DeviceStatus.Mode" as a scalar node for run mode events.
            // The simulator must therefore expose both representations and keep them synchronized.
            OpcData.RegisterType(typeof(DeviceStatusData));
            OpcData.RegisterType(typeof(BaseStationData));
            OpcData.RegisterType(typeof(WpStationData));
            OpcData.RegisterType(typeof(TsStationData));

            yield return OpcDataTypeNode.Create(typeof(DeviceStatusData));
            yield return OpcDataTypeNode.Create(typeof(BaseStationData));
            yield return OpcDataTypeNode.Create(typeof(WpStationData));
            yield return OpcDataTypeNode.Create(typeof(TsStationData));

            var deviceStatus = CreateStructuredValue<DeviceStatusData>();
            deviceStatus["Mode"].Value = "RUN";
            DeviceStatusNode = new OpcDataVariableNode("DeviceStatus", deviceStatus);
            yield return DeviceStatusNode;
            DeviceStatusModeNode = new OpcDataVariableNode<string>("DeviceStatus.Mode", "RUN");
            yield return DeviceStatusModeNode;

            ToggleNode = new OpcDataVariableNode<bool>("bLeitsystemToggleBit", false);
            yield return ToggleNode;

            foreach (var stationName in WpStations)
            {
                foreach (var node in BuildWPStation(stationName))
                {
                    yield return node;
                }
            }

            foreach (var stationName in TsStations)
            {
                foreach (var node in BuildTSStation(stationName))
                {
                    yield return node;
                }
            }

            foreach (var stationName in SimpleStations)
            {
                foreach (var node in BuildSimpleStation(stationName))
                {
                    yield return node;
                }
            }
        }

        private IEnumerable<IOpcNode> BuildWPStation(string name)
        {
            var station = new StationNodes(name, StationKind.WP, CreateStructuredValue<WpStationData>());
            Stations.Add(name, station);
            foreach (var node in station.GetNodes())
            {
                yield return node;
            }
        }

        private IEnumerable<IOpcNode> BuildTSStation(string name)
        {
            var station = new StationNodes(name, StationKind.TS, CreateStructuredValue<TsStationData>());
            Stations.Add(name, station);
            foreach (var node in station.GetNodes())
            {
                yield return node;
            }
        }

        private IEnumerable<IOpcNode> BuildSimpleStation(string name)
        {
            var station = new StationNodes(name, StationKind.Simple, CreateStructuredValue<BaseStationData>());
            Stations.Add(name, station);
            foreach (var node in station.GetNodes())
            {
                yield return node;
            }
        }
    }

    class Program
    {
        private static readonly char[] StationSelectors =
            "123456789ABCDEFGJKLNOPUVWYZ".ToCharArray();
        private static readonly Dictionary<string, string> ActiveWpCycleTags = new(StringComparer.Ordinal);
        private static readonly Dictionary<string, string> ActiveStandaloneCycleTags = new(StringComparer.Ordinal);
        private static string? LastReleasedWpTag;
        private static string? LastReleasedWpSource;
        private static readonly Dictionary<string, (int ReaderIndex, int AntennaOffset)> StationRfidSlots = new(StringComparer.OrdinalIgnoreCase)
        {
            // Henry: Mirrors the current Janitza Stations DB RI/AI mapping.
            // Slot = RI:(HEX(AI) - RFIDminAnt). With current Base.xml min antenna = 41 on all controllers.
            ["T2L1R_WPL1"] = (0, 0),
            ["T2L1R_TSBM1"] = (0, 1),
            ["T2L1M_IVPM1"] = (0, 2),
            ["T2L1M_TSBM1"] = (0, 3),
            ["T2L0M_AOIM1"] = (0, 4),
            ["T2L0M_SMM1"] = (0, 5),

            ["T1L1L_WPL4"] = (1, 0),
            ["T1L1L_TSBM4"] = (1, 1),
            ["T2L1R_TSFM1"] = (1, 2),
            ["T2L1R_WPL2"] = (1, 3),
            ["T2L1R_TSBM2"] = (1, 4),
            ["T1L1L_WPL3"] = (1, 5),
            ["T2L1R_TSBM3"] = (1, 6),

            ["T2L1R_WPL4"] = (2, 0),
            ["T2L1R_TSBM4"] = (2, 1),
            ["T1L1L_TSFM1"] = (2, 2),
            ["T1L1L_WPL2"] = (2, 3),
            ["T1L1L_TSBM2"] = (2, 4),
            ["T2L1R_WPL3"] = (2, 5),
            ["T1L1L_TSBM3"] = (2, 6),

            ["T1L1L_WPL1"] = (3, 0),
            ["T1L1L_TSBM1"] = (3, 1),
            ["T1L1M_IVPM1"] = (3, 2),
            ["T1L1M_TSBM1"] = (3, 3),
            ["T1L0M_AOIM1"] = (3, 4),
            ["T1L0M_SMM1"] = (3, 5)
        };
        private const int WpTagShortSeedModulo = 36 * 36;
        private static int nextWpTagSeed = 1;
        private static SimulationRuntime? Runtime;
        private static SolderMachineSerialHost? SmSerial;
        private static bool AutoPathToAoiRunning;
        private static readonly string DiagnosticsLogPath = Path.Combine(AppContext.BaseDirectory, "sim_diagnostics.log");
        // Henry: OPC callbacks and the redirected SEHO stdout/stderr callbacks run concurrently.
        // Serialize diagnostics writes so the log can never terminate the simulator with ERROR_SHARING_VIOLATION.
        private static readonly object DiagnosticsLogLock = new();
        private static readonly string WpTagSeedPath = Path.Combine(AppContext.BaseDirectory, "sim_wp_tag_seed.txt");

        static void Main(string[] args)
        {
            SimulationConfig.ApplyCommandLineArguments(args);

            var runtime = new SimulationRuntime();
            Runtime = runtime;
            SmSerial = new SolderMachineSerialHost(SimulationConfig.SmSerialPorts);
            Console.Title = SimulationConfig.SimulatorTitle;
            // Henry: Append a run marker instead of truncating a file that another local
            // simulator instance may still have open.
            WriteDiagnostics($"=== TestServerJanitza diagnostics start PID={Environment.ProcessId} {DateTime.Now:yyyy-MM-dd HH:mm:ss} ===");
            LoadPersistentWpTagSeed();

            Opc.UaFx.Client.Licenser.LicenseKey =
                "AALOERR5OO7EKFNQCABINGCH6TYOVHPLFC2QCU4BRLJY37ZH45D3MXUJXCHIOEGSDCZZB" +
                "JWGHUWWXQ5HKWI7OFVYYMERDPQDC7ZW7ZTLKLMBGJAY4JMFD2QR6WVEEIC2YBBPBRGK6" +
                "SBRI4DBXF4NGVKZUATMW3VI7EALG5FQNSETIIPJGXODOCL2FPO55TO5D4GPJROX5FHSUS" +
                "ALQX56E6NCBRCDX35VJBWLQDD4QANXIWUKO7D3Q7SWDDL55ZZCSN7NLHKB3W5O524VIXF" +
                "PLVJIYKM5EXGIXGQGJMUU4UUFH35ZAWGYY2P3R3RMJVJLRSRSVMHPY4LGLHGFXDBMNGBQ" +
                "NN3WAK3WP73IGCJTPE3WCZLD34MDSFYJGDGL6VMXOALFWMT5OA6GSEI7JMMJGYDA62JH2R" +
                "W6U4JESXQAHGR55RBJ36FOZXJQH2T4DQNOZDI2XWTNTRKH7LLH2CLCET2YNXF43EJSDZB" +
                "TWX5MXJY52XDJS6FP4YBLELMLDH6VPAOOKWRAGGNI3ZUG64Q3ERU2X4724A5TF2QGZCDW6" +
                "KPV6ZFW5OTAETZOQKST4ZIHQGP5TADYOC6T26LWTVID7FK6FN75NKD6O775QB5GKSBNXYM" +
                "HJIN4Y75OPFK656E2HFWK66TMFYJV4OYXRHWMYNLOEAZLL2SRKYWNXLPHPF5NLRSOFQVSK" +
                "54SEKU5XM2KSN3VZRYFIU7ZAPP3X67CUAPF2Q42VEASPZZ3HT33JJYIQI3LJMBBSSRQ3EY" +
                "RX4RM4EQHTXFVUSKH3SNLPJJINK7EZ5EMYUES5FCQBQEAXPWXMYMX72DWIQC4SHDPDRYA" +
                "IYR5ZZXNICHTRH2BP6TYFVYBBRHMW7CCM4VV7FB64LXSHE44XUN6TM2KD4NVAD3RZWCNO" +
                "RNKJMKX2KNE642LBYG5OX6J64OWBWUENNM32TORRVNKNGCSAHTOIWBEHVHGGHTKYTUKYAG" +
                "QJR2WBEE3MUORIOANUVDG4GZXO7V5SLXDNJ7QBXV4QJDJHDQDU4G777KIJ7AZQANDGYLG" +
                "XRO4N7ZVXLC4HFZAS6MTDR5M5BBJNTWIGBWDGGGJQLK3C7A3G4YSCVUVEJ6NTDUAZORHK" +
                "EHAGCGY7ZELERZ4FNEWQS3FA4TNCUKGLG2EU52ZWVFYJOIOULRZEVUJ6EKRUMWUP2E6UWYP" +
                "CR6E55MWUZULJGMADB7BTSOKNBSU6X5JO7J6P5MGH7ABDVIHBRT22OAYMLIWRTXTHK6BGN" +
                "WOUUVFACTE4RB";

            if (SimulationConfig.SimulateOpcSps)
            {
                RunFullSimulation(runtime);
            }
            else
            {
                RunProductionSimulation(runtime);
            }
        }

        private static void RunFullSimulation(SimulationRuntime runtime)
        {
            var janitzaMgr = new JanitzaNodeManager();
            StationSelection? selectedStation = null;

            using var server = new OpcServer(
                SimulationConfig.OpcEndpoint,
                new List<OpcNodeManager>
                {
                    new DummyNodeManager("urn:dummy-ns-1"),
                    new DummyNodeManager("urn:dummy-ns-2"),
                    janitzaMgr
                });

            try
            {
                server.Start();
                // Henry: Re-publish the SPS run mode after startup so PaVis receives a concrete data-change
                // on "DeviceStatus.Mode" when it subscribes, instead of relying on the initial in-memory value only.
                SetDeviceMode(janitzaMgr, server, "RUN");
                runtime.OpcReady = true;
                runtime.Wpt.Start();
                runtime.AptoolCamera.Start();
                runtime.Aoi.Start();
                runtime.Rfid.Start();

                var selections = BuildSelections(janitzaMgr);
                ConsoleDashboard.PrintStartupHeader();
                ConsoleDashboard.PrintStatus(runtime, GetDeviceMode(janitzaMgr));
                PrintHelp(selections, GetDeviceMode(janitzaMgr));

                bool running = true;
                while (running)
                {
                    var key = Console.ReadKey(intercept: true);
                    var keyChar = char.ToUpperInvariant(key.KeyChar);

                    switch (keyChar)
                    {
                        case 'M':
                            ToggleMode(janitzaMgr, server);
                            break;
                        case 'Q':
                            Console.WriteLine("Stopping server...");
                            running = false;
                            break;
                        case 'H':
                            ConsoleDashboard.PrintStatus(runtime, GetDeviceMode(janitzaMgr));
                            PrintHelp(selections, GetDeviceMode(janitzaMgr));
                            break;
                        default:
                            if (selectedStation is not null)
                            {
                                var currentStation = janitzaMgr.Stations[selectedStation.Name];
                                if (key.Key == ConsoleKey.F5 && IsIvpStation(currentStation))
                                {
                                    var ivpBufferData = GetMutableStationData(currentStation);
                                    // Henry: Keep IVP readiness under explicit operator control so a test
                                    // can first verify TSBM blocking, then release the same waiting carrier.
                                    var nextBufferReady = !GetFieldValue(ivpBufferData, "bBufferReady", false);
                                    SetFieldValue(ivpBufferData, "bBufferReady", nextBufferReady);
                                    ApplyStationChanges(currentStation, server);
                                    Console.WriteLine(
                                        $"[{DateTime.Now:HH:mm:ss}] {currentStation.Name} -> IVP bBufferReady={nextBufferReady}");
                                    continue;
                                }

                                if (key.Key == ConsoleKey.F6 && IsIvpStation(currentStation))
                                {
                                    // Henry: Command 4 only loads the Verify dataset. F6 represents
                                    // the repairer's confirmation and sends the deferred Command 1 result.
                                    var result = runtime.AptoolCamera
                                        .CompleteIvpRepairAsync(currentStation.Name)
                                        .GetAwaiter()
                                        .GetResult();
                                    Console.WriteLine(result.Success
                                        ? $"[{DateTime.Now:HH:mm:ss}] {currentStation.Name} -> IVP repair completed, GÖPEL Command 1 sent: {result.Detail}"
                                        : $"[{DateTime.Now:HH:mm:ss}] {currentStation.Name} -> IVP repair completion rejected: {result.Detail}");
                                    continue;
                                }

                                if (key.Key == ConsoleKey.F5 && IsSmStation(currentStation))
                                {
                                    HandleSmSerialSignal(currentStation, 1, "START");
                                    continue;
                                }

                                if (key.Key == ConsoleKey.F6 && IsSmStation(currentStation))
                                {
                                    HandleSmSerialSignal(currentStation, 2, "OK");
                                    continue;
                                }

                                if (key.Key == ConsoleKey.F7 && IsSmStation(currentStation))
                                {
                                    HandleSmSerialSignal(currentStation, 3, "NOK");
                                    continue;
                                }

                                if (key.Key == ConsoleKey.F8 && IsAoiStation(currentStation))
                                {
                                    ApplyAoiEinlauf(currentStation, server);
                                    continue;
                                }

                                if (key.Key == ConsoleKey.F9 && IsAoiStation(currentStation))
                                {
                                    ApplyAoiPositionReached(currentStation, server);
                                    continue;
                                }

                                if (key.Key == ConsoleKey.F10 && IsAoiStation(currentStation))
                                {
                                    var aoiClearData = GetMutableStationData(currentStation);
                                    // Henry: Manual AOI trigger clear so we can reproduce SPS
                                    // pulse/reset timing only when desired instead of forcing
                                    // a short automatic pulse.
                                    SetFieldValue(aoiClearData, "bTriggerP", false);
                                    ApplyStationChanges(currentStation, server);
                                    PrintAoiState(currentStation, "AOI bTriggerP=False");
                                    continue;
                                }

                                // Henry: Windows Terminal can reserve F11 for full-screen mode, so Enter
                                // provides the same BOARD_REQUEST action without conflicting with station selectors.
                                if ((key.Key == ConsoleKey.F11 || key.Key == ConsoleKey.Enter) && IsAoiStation(currentStation))
                                {
                                    // Henry: First BOARD_REQUEST integration slice is manual on purpose.
                                    // It tests GÖPEL simulator -> APtool -> LS without changing AOI_Routine yet.
                                    var requestId = Guid.NewGuid().ToString("N")[..8];
                                    var boardResult = runtime.AptoolCamera
                                        .SendBoardRequestAsync(currentStation.Name, requestId)
                                        .GetAwaiter()
                                        .GetResult();
                                    Console.WriteLine(boardResult.Success
                                        ? $"[{DateTime.Now:HH:mm:ss}] {currentStation.Name} -> BOARD_REQUEST sent REQUEST_ID={requestId}"
                                        : $"[{DateTime.Now:HH:mm:ss}] {currentStation.Name} -> BOARD_REQUEST failed: {boardResult.Detail}");
                                    continue;
                                }

                                if (key.Key == ConsoleKey.F12 && IsAoiStation(currentStation))
                                {
                                    // Henry: Select the THT result fault scenario before F11
                                    // without changing LS or restarting the simulator.
                                    var scenario = runtime.AptoolCamera.CycleBoardResultScenario(currentStation.Name);
                                    Console.WriteLine(
                                        $"[{DateTime.Now:HH:mm:ss}] {currentStation.Name} -> BOARD result scenario={scenario}");
                                    continue;
                                }

                                if (key.Key == ConsoleKey.F1)
                                {
                                    if (currentStation.Kind != StationKind.WP)
                                    {
                                        Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {currentStation.Name} -> F1 auto path is only valid from a WP station.");
                                        continue;
                                    }

                                    if (AutoPathToAoiRunning)
                                    {
                                        Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {currentStation.Name} -> F1 auto path ignored: another auto path is already running.");
                                        continue;
                                    }

                                    _ = RunAutoPathToAoiAsync(currentStation, janitzaMgr, server, runtime);
                                    continue;
                                }

                                if (key.Key == ConsoleKey.F2 && IsAoiStation(currentStation))
                                {
                                    var aoiSensorPClearData = GetMutableStationData(currentStation);
                                    // Henry: Manual AOI departure/cancel test step. This clears only
                                    // bSensorP so we can verify whether Janitza aborts the active AOI
                                    // wait on position loss, without also clearing TriggerP.
                                    SetFieldValue(aoiSensorPClearData, "bSensorP", false);
                                    ApplyStationChanges(currentStation, server);
                                    Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {currentStation.Name} -> AOI bSensorP=False");
                                    continue;
                                }

                                if (key.Key == ConsoleKey.F3 && IsAoiStation(currentStation))
                                {
                                    var aoiTestModeData = GetMutableStationData(currentStation);
                                    // Henry: F3 must toggle the real SPS bit consumed by AOI_Routine,
                                    // not the similarly named persistent TAG_ID database flag.
                                    var nextValue = !GetFieldValue(aoiTestModeData, "bAOI_TestModeAktiv", false);
                                    SetFieldValue(aoiTestModeData, "bAOI_TestModeAktiv", nextValue);
                                    ApplyStationChanges(currentStation, server);
                                    PrintAoiState(currentStation, $"AOI bAOI_TestModeAktiv={nextValue}");
                                    continue;
                                }

                                if (key.Key == ConsoleKey.F4 && IsIvpStation(currentStation))
                                {
                                    if (!TryApplyLastReleasedTagToStationReader(currentStation, out var ivpTrigger2Reason))
                                    {
                                        Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {currentStation.Name} -> IVP return trigger rejected: {ivpTrigger2Reason}");
                                        continue;
                                    }

                                    var ivpTrigger2Data = GetMutableStationData(currentStation);
                                    // Henry: IVP exit uses the second position, matching WP semantics.
                                    // bSensor belongs to the incoming/return side and must stay unchanged.
                                    SetFieldValue(ivpTrigger2Data, "bSensor2", true);
                                    SetFieldValue(ivpTrigger2Data, "bTrigger2", true);
                                    ApplyStationChanges(currentStation, server);
                                    Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {currentStation.Name} -> IVP exit request from tag {LastReleasedWpTag} (source {LastReleasedWpSource}) -> bSensor2=True, bTrigger2=True");
                                    _ = AutoResetNodeAsync(currentStation, server, 1500, data => SetFieldValue(data, "bTrigger2", false), "IVP bTrigger2=False");
                                    continue;
                                }

                                if ((currentStation.Kind == StationKind.WP || currentStation.Kind == StationKind.TS) &&
                                    TryGetManualDirectionAck(key.Key, out var manualDirectionAck))
                                {
                                    SetFieldValue(GetMutableStationData(currentStation), "iRichtungOK", manualDirectionAck);
                                    ApplyStationChanges(currentStation, server);
                                    if (currentStation.Kind == StationKind.WP)
                                    {
                                        PrintWpState(currentStation, $"manual iRichtungOK={manualDirectionAck}");
                                    }
                                    else
                                    {
                                        PrintTsState(currentStation, $"manual iRichtungOK={manualDirectionAck}");
                                    }
                                    continue;
                                }
                            }

                            if (TrySelectStation(selections, keyChar, out var newSelection))
                            {
                                selectedStation = newSelection;
                                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Selected station -> {newSelection!.Name} ({newSelection.Kind})");
                                continue;
                            }

                            if (selectedStation is null)
                            {
                                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Select a station first.");
                            }
                            else
                            {
                                HandleStationAction(janitzaMgr.Stations[selectedStation.Name], keyChar, server);
                            }
                            break;
                    }
                }
            }
            finally
            {
                // Henry: Dispose persistent SM serial workers on simulator shutdown so COM ports are released
                // cleanly before the next debug session or rebuild.
                SmSerial?.Dispose();
                runtime.AptoolCamera.StopAsync().GetAwaiter().GetResult();
                runtime.Aoi.StopAsync().GetAwaiter().GetResult();
                runtime.Wpt.StopAsync().GetAwaiter().GetResult();
                runtime.Rfid.StopAsync().GetAwaiter().GetResult();
            }
        }

        private static void RunProductionSimulation(SimulationRuntime runtime)
        {
            // Production profile: real SPS and all real RFID controllers are online.
            // Only WPT/device clients remain simulated.
        try
        {
            runtime.Wpt.Start();
            runtime.AptoolCamera.Start();
            runtime.Rfid.Start();

                ConsoleDashboard.PrintStartupHeader();
                var activeRfid = SimulationConfig.RfidReaders
                    .Where(r => !SimulationConfig.DisabledRfidReaders.Contains(r.Name))
                    .Select(r => r.Name);
                Console.WriteLine($"[PRODUCTION] OPC SPS simulation DISABLED — real SPS handles OPC UA.");
                Console.WriteLine($"[PRODUCTION] RFID disabled (real hardware): {string.Join(", ", SimulationConfig.DisabledRfidReaders.OrderBy(x => x))}");
                Console.WriteLine($"[PRODUCTION] RFID simulated: {string.Join(", ", activeRfid)}");
                Console.WriteLine($"[PRODUCTION] SimBindIp={SimulationConfig.SimBindIp}  PaVisHost={SimulationConfig.PaVisHost}");
                Console.WriteLine($"[PRODUCTION] WPT -> {SimulationConfig.WptServerHost}:{SimulationConfig.WptServerPort}");
                Console.WriteLine();
                ConsoleDashboard.PrintStatus(runtime, "N/A (OPC disabled)");
                Console.WriteLine("[H] Refresh status   [Q] Quit");

                bool running = true;
                while (running)
                {
                    var key = Console.ReadKey(intercept: true);
                    switch (char.ToUpperInvariant(key.KeyChar))
                    {
                        case 'Q':
                            Console.WriteLine("Stopping...");
                            running = false;
                            break;
                        case 'H':
                            ConsoleDashboard.PrintStatus(runtime, "N/A (OPC disabled)");
                            Console.WriteLine("[H] Refresh status   [Q] Quit");
                            break;
                    }
                }
            }
        finally
        {
            SmSerial?.Dispose();
            runtime.Wpt.StopAsync().GetAwaiter().GetResult();
            runtime.AptoolCamera.StopAsync().GetAwaiter().GetResult();
            runtime.Rfid.StopAsync().GetAwaiter().GetResult();
        }
        }

        private static List<StationSelection> BuildSelections(JanitzaNodeManager manager)
        {
            var names = manager.Stations.Keys.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList();
            var result = new List<StationSelection>(names.Count);

            for (int i = 0; i < names.Count; i++)
            {
                result.Add(new StationSelection
                {
                    Selector = StationSelectors[i],
                    Name = names[i],
                    Kind = manager.Stations[names[i]].Kind
                });
            }

            return result;
        }

        private static bool TrySelectStation(IEnumerable<StationSelection> selections, char keyChar, out StationSelection? selected)
        {
            selected = selections.FirstOrDefault(x => x.Selector == keyChar);
            return selected is not null;
        }

        private static void ApplyAoiEinlauf(StationNodes station, OpcServer server)
        {
            var aoiEinlaufData = GetMutableStationData(station);
            // Manual/AUTO AOI step for conveyor entry confirmation. Keep it separate from
            // arrival and position trigger so timeout/debug behavior stays visible in Janitza.
            SetFieldValue(aoiEinlaufData, "bAOIaktiv", true);
            SetFieldValue(aoiEinlaufData, "bEinlaufAOI", true);
            ApplyStationChanges(station, server);
            PrintAoiState(station, "AOI bEinlaufAOI=True");
        }

        private static void ApplyAoiPositionReached(StationNodes station, OpcServer server)
        {
            var aoiPosData = GetMutableStationData(station);
            // Janitza waits for both bits, so keep them latched until F10 or reset clears them.
            SetFieldValue(aoiPosData, "bAOIaktiv", true);
            SetFieldValue(aoiPosData, "bSensorP", true);
            SetFieldValue(aoiPosData, "bTriggerP", true);
            ApplyStationChanges(station, server);
            PrintAoiState(station, "AOI bTriggerP=True, bSensorP=True");
        }

        private static async Task RunAutoPathToAoiAsync(StationNodes wpStation, JanitzaNodeManager manager,
                                                        OpcServer server, SimulationRuntime runtime)
        {
            if (!TryResolveAutoPathStations(wpStation, manager, out var tsStation, out var smStation, out var aoiStation, out var rejectReason))
            {
                // Henry: The complete WP-to-AOI macro is bound to F1; keep diagnostics aligned
                // with the actual key so local test failures are not confused with BOARD_REQUEST F11.
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {wpStation.Name} -> F1 auto path rejected: {rejectReason}");
                return;
            }

            AutoPathToAoiRunning = true;
            try
            {
                // Henry: This macro intentionally reuses the same key-action handlers as the
                // manual test path so Janitza still sees the normal trigger sequence. Keep the
                // timing conservative so PaVis can acknowledge each phase like in manual use.
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {wpStation.Name} -> F1 auto path start: WP={wpStation.Name} TS={tsStation!.Name} SM={smStation!.Name} AOI={aoiStation!.Name}");

                HandleStationAction(wpStation, 'X', server);
                await Task.Delay(2000);

                if (!await WaitForWpStart2ReadyAsync(wpStation, 25000))
                {
                    Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {wpStation.Name} -> F1 auto path aborted: WP never became ready for Start2.");
                    return;
                }

                HandleStationAction(wpStation, 'Z', server);
                if (!await WaitForWpReleaseReadyAsync(wpStation, 20000))
                {
                    Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {wpStation.Name} -> F1 auto path aborted: WP never produced iRichtung/bFreigabe2 after Start2.");
                    return;
                }

                HandleStationAction(wpStation, 'I', server);
                await Task.Delay(1500);

                HandleStationAction(wpStation, '0', server);
                await Task.Delay(2000);

                HandleStationAction(tsStation!, 'T', server);
                await Task.Delay(2500);

                HandleStationAction(tsStation!, 'I', server);
                await Task.Delay(1200);

                HandleStationAction(tsStation!, '0', server);
                await Task.Delay(1800);

                HandleStationAction(smStation!, 'T', server);
                await Task.Delay(2500);

                HandleSmSerialSignal(smStation!, 1, "START");
                await Task.Delay(1800);

                HandleSmSerialSignal(smStation!, 2, "OK");
                await Task.Delay(1800);

                HandleStationAction(smStation!, '0', server);
                await Task.Delay(1500);

                HandleStationAction(aoiStation!, 'T', server);
                await Task.Delay(2500);

                // Henry: Janitza THT no longer receives bEinlaufAOI/bTriggerP/bSensorP
                // from SPS. F1 must exercise the real BOARD_REQUEST transport instead
                // of silently testing the obsolete intermediate-position helper.
                var requestId = Guid.NewGuid().ToString("N")[..8];
                var boardRequest = await runtime.AptoolCamera
                    .SendBoardRequestAsync(aoiStation!.Name, requestId)
                    .ConfigureAwait(false);
                if (!boardRequest.Success)
                {
                    Console.WriteLine(
                        $"[{DateTime.Now:HH:mm:ss}] {aoiStation.Name} -> F1 auto path aborted: BOARD_REQUEST failed: {boardRequest.Detail}");
                    return;
                }
                Console.WriteLine(
                    $"[{DateTime.Now:HH:mm:ss}] {aoiStation.Name} -> F1 BOARD_REQUEST sent REQUEST_ID={requestId}");
                await Task.Delay(7000);

                HandleStationAction(aoiStation!, '0', server);
                await Task.Delay(1500);

                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {wpStation.Name} -> F1 auto path finished: WP -> TS -> SM OK -> AOI OK completed. Continue Rücklauf/TSB manually.");
            }
            finally
            {
                AutoPathToAoiRunning = false;
            }
        }

        private static async Task<bool> WaitForWpStart2ReadyAsync(StationNodes wpStation, int timeoutMs)
        {
            var until = DateTime.UtcNow.AddMilliseconds(timeoutMs);
            while (DateTime.UtcNow < until)
            {
                if (IsWpReadyForStart2(wpStation, out _))
                {
                    return true;
                }

                await Task.Delay(500);
            }

            return IsWpReadyForStart2(wpStation, out _);
        }

        private static async Task<bool> WaitForWpReleaseReadyAsync(StationNodes wpStation, int timeoutMs)
        {
            var until = DateTime.UtcNow.AddMilliseconds(timeoutMs);
            while (DateTime.UtcNow < until)
            {
                var nodeData = GetStationNodeData(wpStation);
                if (GetFieldValue(nodeData, "bFreigabe2", false) ||
                    GetLiveDirection(wpStation) > 0 ||
                    GetFieldValue(nodeData, "iRichtungOK", (ushort)0) > 0)
                {
                    return true;
                }

                await Task.Delay(500);
            }

            var finalNodeData = GetStationNodeData(wpStation);
            return GetFieldValue(finalNodeData, "bFreigabe2", false) ||
                   GetLiveDirection(wpStation) > 0 ||
                   GetFieldValue(finalNodeData, "iRichtungOK", (ushort)0) > 0;
        }

        private static bool TryResolveAutoPathStations(
            StationNodes wpStation,
            JanitzaNodeManager manager,
            out StationNodes? tsStation,
            out StationNodes? smStation,
            out StationNodes? aoiStation,
            out string rejectReason)
        {
            tsStation = null;
            smStation = null;
            aoiStation = null;
            rejectReason = "";

            var branchPrefix = wpStation.Name.StartsWith("T1", StringComparison.OrdinalIgnoreCase) ? "T1" :
                wpStation.Name.StartsWith("T2", StringComparison.OrdinalIgnoreCase) ? "T2" :
                "";

            if (string.IsNullOrWhiteSpace(branchPrefix))
            {
                rejectReason = "unsupported WP naming pattern";
                return false;
            }

            var tsName = branchPrefix == "T1" ? "T1L1L_TSFM1" : "T2L1R_TSFM1";
            var smName = branchPrefix == "T1" ? "T1L0M_SMM1" : "T2L0M_SMM1";
            var aoiName = branchPrefix == "T1" ? "T1L0M_AOIM1" : "T2L0M_AOIM1";

            if (!manager.Stations.TryGetValue(tsName, out tsStation))
            {
                rejectReason = $"TS station {tsName} not found";
                return false;
            }

            if (!manager.Stations.TryGetValue(smName, out smStation))
            {
                rejectReason = $"SM station {smName} not found";
                return false;
            }

            if (!manager.Stations.TryGetValue(aoiName, out aoiStation))
            {
                rejectReason = $"AOI station {aoiName} not found";
                return false;
            }

            return true;
        }

        private static T GetFieldValue<T>(OpcDataObject data, string fieldName, T fallback = default!)
        {
            var field = data.GetField(fieldName);
            if (field is null || field.Value is null)
            {
                return fallback;
            }

            if (field.Value is T typedValue)
            {
                return typedValue;
            }

            return (T)Convert.ChangeType(field.Value, typeof(T));
        }

        internal static void SetFieldValue<T>(OpcDataObject data, string fieldName, T value)
        {
            var field = data.GetField(fieldName)
                ?? throw new InvalidOperationException($"Structured OPC field '{fieldName}' is missing.");
            field.Value = value;
        }

        private static string GetDeviceMode(JanitzaNodeManager manager)
            => manager.DeviceStatusModeNode.Value;

        private static string FormatDisabledWptStations()
            => SimulationConfig.DisabledWptStations.Count > 0
                ? string.Join(",", SimulationConfig.DisabledWptStations.OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
                : "none";

        private static string FormatAptoolCameraStations()
            => SimulationConfig.AptoolCameraStations.Count > 0
                ? string.Join(", ", SimulationConfig.AptoolCameraStations.Select(x => $"{x.StationName}@{x.Host}:{x.Port} ({x.Extension})"))
                : "none";

        private static void SetDeviceMode(JanitzaNodeManager manager, OpcServer server, string mode)
        {
            var deviceStatus = (OpcDataObject)manager.DeviceStatusNode.Value;
            SetFieldValue(deviceStatus, "Mode", mode);
            manager.DeviceStatusNode.ApplyChanges(server.SystemContext);
            manager.DeviceStatusModeNode.Value = mode;
            manager.DeviceStatusModeNode.ApplyChanges(server.SystemContext);
        }

        private static void ToggleMode(JanitzaNodeManager manager, OpcServer server)
        {
            var nextMode = GetDeviceMode(manager) == "RUN" ? "STOP" : "RUN";
            SetDeviceMode(manager, server, nextMode);
            Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] DeviceStatus.Mode -> {nextMode}");
        }

        private static void ApplyStationChanges(StationNodes station, OpcServer server)
        {
            WriteStationDiagnostics(station, "ApplyStationChanges.before");
            // Henry: Local key actions already edit station.Data first.
            // Do not refresh from station.Node here, otherwise stale node values can wipe out
            // the just-entered X/Z trigger fields before they are published to PaVis.
            station.Node.Value = station.Data;
            station.Node.ApplyChanges(server.SystemContext);
            foreach (var field in station.FieldNodes)
            {
                var value = station.Data.GetField(field.Key)?.Value;
                if (value is not null)
                {
                    field.Value.Value = value;
                    field.Value.ApplyChanges(server.SystemContext);
                }
            }
            WriteStationDiagnostics(station, "ApplyStationChanges.after");

        }

        private static OpcDataObject GetStationNodeData(StationNodes station)
            => station.Node.Value as OpcDataObject ?? station.Data;

        private static OpcDataObject GetMutableStationData(StationNodes station)
            => station.Data;

        private static ushort GetLiveDirection(StationNodes station)
            => GetFieldValue<ushort>(GetStationNodeData(station), "iRichtung", 0);

        private static bool TryGetManualDirectionAck(ConsoleKey key, out ushort directionAck)
        {
            directionAck = key switch
            {
                ConsoleKey.F2 => (ushort)1,
                ConsoleKey.F3 => (ushort)2,
                ConsoleKey.F4 => (ushort)3,
                ConsoleKey.F6 => (ushort)4,
                _ => (ushort)0
            };

            return directionAck > 0;
        }

        internal static void SyncStationDataFromStructuredValue(StationNodes station, object? source, string context)
        {
            if (source is null || ReferenceEquals(source, station.Data))
            {
                return;
            }

            WriteStationDiagnostics(station, context + ".before");
            var sourceProperties = source.GetType()
                .GetProperties(BindingFlags.Instance | BindingFlags.Public)
                .Where(x => x.CanRead && x.GetIndexParameters().Length == 0)
                .ToDictionary(x => x.Name, StringComparer.Ordinal);
            foreach (var sourceProperty in sourceProperties.Values)
            {
                try
                {
                    var value = sourceProperty.GetValue(source);
                    // Henry: station.Data is an OpcDataObject, not a CLR WpStationData/TsStationData instance.
                    // Copy incoming PaVis fields back through the OPC field API so live values like iRichtung=1
                    // are preserved for later simulator reads (KeyI/TS handoff).
                    if (station.Data.GetField(sourceProperty.Name) is not null)
                    {
                        SetFieldValue(station.Data, sourceProperty.Name, value);
                    }
                }
                catch
                {
                    // Ignore non-copyable properties; station actions only need the live OPC fields.
                }
            }
            WriteStationDiagnostics(station, context + ".after");
        }

        private static void SyncStationDataFromNode(StationNodes station)
        {
            var nodeData = station.Node.Value;
            SyncStationDataFromStructuredValue(station, nodeData, "SyncStationDataFromNode");
        }

        internal static void WriteDiagnostics(string message)
        {
            var line = $"[{DateTime.Now:HH:mm:ss.fff}] {message}{Environment.NewLine}";

            lock (DiagnosticsLogLock)
            {
                for (var attempt = 1; attempt <= 3; attempt++)
                {
                    try
                    {
                        using var stream = new FileStream(
                            DiagnosticsLogPath,
                            FileMode.Append,
                            FileAccess.Write,
                            FileShare.ReadWrite | FileShare.Delete);
                        using var writer = new StreamWriter(stream);
                        writer.Write(line);
                        return;
                    }
                    catch (IOException) when (attempt < 3)
                    {
                        // Henry: Antivirus, an editor or another simulator process may briefly
                        // hold the file. A diagnostic line may wait, but process logic must continue.
                        System.Threading.Thread.Sleep(20 * attempt);
                    }
                    catch
                    {
                        // Henry: Diagnostics are best-effort. Never crash the simulation because
                        // a log path is temporarily unavailable or read-only.
                        return;
                    }
                }
            }
        }

        internal static void WriteStationDiagnostics(StationNodes station, string context)
        {
            var nodeData = station.Node.Value as OpcDataObject;
            var dataRichtung = GetFieldValue<ushort>(station.Data, "iRichtung", 0);
            var dataRichtung2 = GetFieldValue<ushort>(station.Data, "iRichtung2", 0);
            var dataRichtungOk = GetFieldValue<ushort>(station.Data, "iRichtungOK", 0);
            var dataSensor = GetFieldValue(station.Data, "bSensor", false);
            var dataTrigger = GetFieldValue(station.Data, "bTrigger", false);
            var dataSensor2 = GetFieldValue(station.Data, "bSensor2", false);
            var dataTrigger2 = GetFieldValue(station.Data, "bTrigger2", false);
            var dataTrigger3 = GetFieldValue(station.Data, "bTrigger3", false);
            var dataFreigabe2 = GetFieldValue(station.Data, "bFreigabe2", false);
            var nodeRichtung = nodeData is null ? (ushort)0 : GetFieldValue<ushort>(nodeData, "iRichtung", 0);
            var nodeRichtung2 = nodeData is null ? (ushort)0 : GetFieldValue<ushort>(nodeData, "iRichtung2", 0);
            var nodeRichtungOk = nodeData is null ? (ushort)0 : GetFieldValue<ushort>(nodeData, "iRichtungOK", 0);
            var nodeSensor = nodeData is null ? false : GetFieldValue(nodeData, "bSensor", false);
            var nodeTrigger = nodeData is null ? false : GetFieldValue(nodeData, "bTrigger", false);
            var nodeSensor2 = nodeData is null ? false : GetFieldValue(nodeData, "bSensor2", false);
            var nodeTrigger2 = nodeData is null ? false : GetFieldValue(nodeData, "bTrigger2", false);
            var nodeTrigger3 = nodeData is null ? false : GetFieldValue(nodeData, "bTrigger3", false);
            var nodeFreigabe2 = nodeData is null ? false : GetFieldValue(nodeData, "bFreigabe2", false);
            WriteDiagnostics(
                $"{station.Name} {context} " +
                $"data[iR={dataRichtung},iR2={dataRichtung2},iRAck={dataRichtungOk},bSensor={dataSensor},bTrigger={dataTrigger},bSensor2={dataSensor2},bTrigger2={dataTrigger2},bTrigger3={dataTrigger3},bFreigabe2={dataFreigabe2}] " +
                $"node[iR={nodeRichtung},iR2={nodeRichtung2},iRAck={nodeRichtungOk},bSensor={nodeSensor},bTrigger={nodeTrigger},bSensor2={nodeSensor2},bTrigger2={nodeTrigger2},bTrigger3={nodeTrigger3},bFreigabe2={nodeFreigabe2}]");
        }

        internal static void WriteIncomingStructuredDiagnostics(string stationName, object? source, string context)
        {
            if (source is null)
            {
                WriteDiagnostics($"{stationName} {context} source=null");
                return;
            }

            // Henry: Temporary deep trace for incoming PaVis writes.
            // It lets us prove whether iRichtung=1 actually arrives in the simulator before KeyI reads it.
            var type = source.GetType();
            string ReadValue(string propertyName)
            {
                try
                {
                    var property = type.GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public);
                    return property?.GetValue(source)?.ToString() ?? "null";
                }
                catch
                {
                    return "err";
                }
            }

            WriteDiagnostics(
                $"{stationName} {context} type={type.Name} " +
                $"iRichtung={ReadValue("iRichtung")} " +
                $"iRichtung2={ReadValue("iRichtung2")} " +
                $"iRichtungOK={ReadValue("iRichtungOK")} " +
                $"bSensor2={ReadValue("bSensor2")} " +
                $"bTrigger2={ReadValue("bTrigger2")} " +
                $"bTrigger3={ReadValue("bTrigger3")} " +
                $"bFreigabe2={ReadValue("bFreigabe2")}");
        }

        private static WptClientSnapshot? GetWptSnapshot(StationNodes station)
            => Runtime?.Wpt.GetSnapshots().FirstOrDefault(x => x.Name.Equals(station.Name, StringComparison.OrdinalIgnoreCase));

        private static AptoolCameraSnapshot? GetAptoolCameraSnapshot(StationNodes station)
            => Runtime?.AptoolCamera.GetSnapshots().FirstOrDefault(x => x.StationName.Equals(station.Name, StringComparison.OrdinalIgnoreCase));

        private static bool IsWpReadyForStart1(StationNodes station, out string reason)
        {
            reason = "";

            if (station.Kind != StationKind.WP)
            {
                reason = "not a WP station";
                return false;
            }

            var wptSnapshot = GetWptSnapshot(station);
            if (wptSnapshot is not null && !wptSnapshot.Connected)
            {
                reason = $"WPT not connected yet (last event: {wptSnapshot.LastEvent}; error: {wptSnapshot.LastError})";
                return false;
            }

            return true;
        }

        private static bool IsWpReadyForStart2(StationNodes station, out string reason)
        {
            reason = "";

            if (station.Kind != StationKind.WP)
            {
                reason = "station is not a WP";
                return false;
            }

            var snapshot = GetWptSnapshot(station);
            if (snapshot is not null)
            {
                if (!snapshot.Connected)
                {
                    reason = "WPT client offline";
                    return false;
                }

                if (snapshot.ReadyForStart2)
                {
                    return true;
                }

                reason = $"station not ready for Start2 yet (last WPT event: {snapshot.LastEvent})";
                return false;
            }

            var aptoolCameraSnapshot = GetAptoolCameraSnapshot(station);
            if (aptoolCameraSnapshot is null)
            {
                if (SimulationConfig.UsesExternalCamera(station.Name))
                {
                    reason = "external APtool/Gopel camera path: Start2 timing is manual";
                    return true;
                }

                reason = "no WPT client or APtool camera snapshot available";
                return false;
            }

            if (!aptoolCameraSnapshot.Connected)
            {
                reason = "APtool camera client offline";
                return false;
            }

            if (aptoolCameraSnapshot.ReadyForStart2)
            {
                return true;
            }

            reason = $"station not ready for Start2 yet (last APtool camera event: {aptoolCameraSnapshot.LastEvent}, program: {aptoolCameraSnapshot.LastProgram})";
            return false;
        }

        private static void PrintWpState(StationNodes station, string actionLabel)
        {
            var nodeData = GetStationNodeData(station);
            Console.WriteLine(
                $"[{DateTime.Now:HH:mm:ss}] {station.Name} -> {actionLabel} | " +
                $"bSensor={GetFieldValue(nodeData, "bSensor", false)} " +
                $"bSensor2={GetFieldValue(nodeData, "bSensor2", false)} " +
                $"bTrigger2={GetFieldValue(nodeData, "bTrigger2", false)} " +
                $"bTrigger3={GetFieldValue(nodeData, "bTrigger3", false)} " +
                $"bFreigabe2={GetFieldValue(nodeData, "bFreigabe2", false)} " +
                $"iRichtung={GetFieldValue(nodeData, "iRichtung", (ushort)0)} " +
                $"iRichtung2={GetFieldValue(nodeData, "iRichtung2", (ushort)0)} " +
                $"iRichtungOK={GetFieldValue(nodeData, "iRichtungOK", (ushort)0)}");
        }

        private static void PrintTsState(StationNodes station, string actionLabel)
        {
            var nodeData = GetStationNodeData(station);
            Console.WriteLine(
                $"[{DateTime.Now:HH:mm:ss}] {station.Name} -> {actionLabel} | " +
                $"bSensor={GetFieldValue(nodeData, "bSensor", false)} " +
                $"bTrigger={GetFieldValue(nodeData, "bTrigger", false)} " +
                $"bFreigabe={GetFieldValue(nodeData, "bFreigabe", false)} " +
                $"iRichtung={GetFieldValue(nodeData, "iRichtung", (ushort)0)} " +
                $"iRichtung2={GetFieldValue(nodeData, "iRichtung2", (ushort)0)} " +
                $"iRichtungOK={GetFieldValue(nodeData, "iRichtungOK", (ushort)0)}");
        }

        private static void PrintAoiState(StationNodes station, string actionLabel)
        {
            var nodeData = GetStationNodeData(station);
            Console.WriteLine(
                $"[{DateTime.Now:HH:mm:ss}] {station.Name} -> {actionLabel} | " +
                $"bSensor={GetFieldValue(nodeData, "bSensor", false)} " +
                $"bTrigger={GetFieldValue(nodeData, "bTrigger", false)} " +
                $"bEinlaufAOI={GetFieldValue(nodeData, "bEinlaufAOI", false)} " +
                $"bSensorP={GetFieldValue(nodeData, "bSensorP", false)} " +
                $"bTriggerP={GetFieldValue(nodeData, "bTriggerP", false)} " +
                $"bAOI_TestModeAktiv={GetFieldValue(nodeData, "bAOI_TestModeAktiv", false)} " +
                $"bAOIaktiv={GetFieldValue(nodeData, "bAOIaktiv", false)} " +
                $"bBereit={GetFieldValue(nodeData, "bBereit", false)} " +
                $"bFreigabe={GetFieldValue(nodeData, "bFreigabe", false)} " +
                $"bFehler={GetFieldValue(nodeData, "bFehler", false)}");
        }

        private static string GetOrCreateWpCycleTag(StationNodes station)
        {
            if (ActiveWpCycleTags.TryGetValue(station.Name, out var existingTag))
            {
                WriteDiagnostics($"WP tag reuse {station.Name} existing={existingTag} nextSeed={nextWpTagSeed}");
                return existingTag;
            }

            var name = station.Name;
            var marker = name.LastIndexOf("WPL", StringComparison.Ordinal);
            var wpNo = marker >= 0 && marker + 3 < name.Length && int.TryParse(name[(marker + 3)..], out var parsedWpNo)
                ? parsedWpNo
                : 0;
            var side = name.Contains("_WPL", StringComparison.OrdinalIgnoreCase) && name.Contains("L1L", StringComparison.OrdinalIgnoreCase) ? "L" : "R";
            // Henry: Janitza currently reads the legacy short RFID hex path, which only keeps the
            // first four ASCII characters of the simulated tag as the effective TAG_ID in PaVis.
            // The seed must survive simulator restarts; otherwise JL01/JL02 can reload old TAG_ID
            // rows from previous tests and route the carrier to the wrong AP.
            var shortSeed = ToBase36TwoChars(nextWpTagSeed);
            var tag = $"J{side}{shortSeed}{wpNo:D2}{nextWpTagSeed:D4}";
            nextWpTagSeed += 1;
            SavePersistentWpTagSeed();
            ActiveWpCycleTags[station.Name] = tag;
            // Henry: Trace WP carrier tag creation/removal explicitly so repeated TAG_ID issues
            // can be diagnosed without guessing whether the simulator really generated a new carrier.
            WriteDiagnostics($"WP tag create {station.Name} tag={tag} nextSeed={nextWpTagSeed}");
            return tag;
        }

        private static string GetOrCreateStandaloneCycleTag(StationNodes station)
        {
            if (ActiveStandaloneCycleTags.TryGetValue(station.Name, out var existingTag))
            {
                WriteDiagnostics($"Standalone tag reuse {station.Name} existing={existingTag} nextSeed={nextWpTagSeed}");
                return existingTag;
            }

            var lineMarker = station.Name.StartsWith("T1", StringComparison.OrdinalIgnoreCase) ? "L" : "R";
            var shortSeed = ToBase36TwoChars(nextWpTagSeed);
            // Henry: AOI test mode must work with a frame that was never created by a WP cycle.
            // Create a dedicated synthetic carrier tag, inject it into the AOI RFID reader,
            // and keep it stable until the operator removes the frame again.
            var tag = $"J{lineMarker}{shortSeed}T0{nextWpTagSeed:D4}";
            nextWpTagSeed += 1;
            SavePersistentWpTagSeed();
            ActiveStandaloneCycleTags[station.Name] = tag;
            WriteDiagnostics($"Standalone tag create {station.Name} tag={tag} nextSeed={nextWpTagSeed}");
            return tag;
        }

        private static void LoadPersistentWpTagSeed()
        {
            try
            {
                if (File.Exists(WpTagSeedPath) &&
                    int.TryParse(File.ReadAllText(WpTagSeedPath).Trim(), out var savedSeed) &&
                    savedSeed > 0)
                {
                    nextWpTagSeed = savedSeed;
                    WriteDiagnostics($"WP tag seed load persisted nextSeed={nextWpTagSeed}");
                    return;
                }
            }
            catch (Exception ex)
            {
                WriteDiagnostics($"WP tag seed load failed path={WpTagSeedPath} error={ex.Message}");
            }

            // Use a time-derived start if no seed exists yet. This avoids immediately reusing JL01/JL02
            // after the first run on a fresh checkout while keeping the effective TAG_ID at four chars.
            nextWpTagSeed = (int)(DateTimeOffset.UtcNow.ToUnixTimeSeconds() % WpTagShortSeedModulo) + 1;
            SavePersistentWpTagSeed();
            WriteDiagnostics($"WP tag seed initialized nextSeed={nextWpTagSeed}");
        }

        private static void SavePersistentWpTagSeed()
        {
            try
            {
                File.WriteAllText(WpTagSeedPath, nextWpTagSeed.ToString());
            }
            catch (Exception ex)
            {
                WriteDiagnostics($"WP tag seed save failed path={WpTagSeedPath} nextSeed={nextWpTagSeed} error={ex.Message}");
            }
        }

        private static string ToBase36TwoChars(int value)
        {
            const string alphabet = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ";
            var normalized = value % WpTagShortSeedModulo;
            return new string(new[]
            {
                alphabet[normalized / 36],
                alphabet[normalized % 36]
            });
        }

        private static void ApplyWpCycleTagToRfidReader(StationNodes station)
        {
            if (Runtime is null || !StationRfidSlots.TryGetValue(station.Name, out var slot))
            {
                return;
            }

            var tag = GetOrCreateWpCycleTag(station);
            Runtime.Rfid.SetCurrentTag(slot.ReaderIndex, slot.AntennaOffset, tag);
            WriteDiagnostics($"RFID inject WP {station.Name} -> slot {slot.ReaderIndex}:{slot.AntennaOffset} tag={tag}");
        }

        private static void SetLastReleasedWpTag(StationNodes station)
        {
            if (!ActiveWpCycleTags.TryGetValue(station.Name, out var tag) || string.IsNullOrWhiteSpace(tag))
            {
                return;
            }

            LastReleasedWpTag = tag;
            LastReleasedWpSource = station.Name;
        }

        private static bool TryApplyLastReleasedTagToStationReader(StationNodes station, out string reason)
        {
            reason = "";

            if (Runtime is null)
            {
                reason = "runtime not initialized";
                return false;
            }

            if (!StationRfidSlots.TryGetValue(station.Name, out var slot))
            {
                reason = "no RFID slot mapping for this station";
                return false;
            }

            if (string.IsNullOrWhiteSpace(LastReleasedWpTag))
            {
                reason = "no released WP tag available";
                return false;
            }

            Runtime.Rfid.SetCurrentTag(slot.ReaderIndex, slot.AntennaOffset, LastReleasedWpTag);
            WriteDiagnostics($"RFID inject arrival {station.Name} -> slot {slot.ReaderIndex}:{slot.AntennaOffset} tag={LastReleasedWpTag}");
            return true;
        }

        private static bool TryApplyStandaloneCycleTagToStationReader(StationNodes station, out string tag, out string reason)
        {
            reason = "";
            tag = "";

            if (Runtime is null)
            {
                reason = "runtime not initialized";
                return false;
            }

            if (!StationRfidSlots.TryGetValue(station.Name, out var slot))
            {
                reason = "no RFID slot mapping for this station";
                return false;
            }

            tag = GetOrCreateStandaloneCycleTag(station);
            Runtime.Rfid.SetCurrentTag(slot.ReaderIndex, slot.AntennaOffset, tag);
            WriteDiagnostics($"RFID inject standalone {station.Name} -> slot {slot.ReaderIndex}:{slot.AntennaOffset} tag={tag}");
            return true;
        }

        private static void ClearStationRfidReader(StationNodes station)
        {
            if (Runtime is null || !StationRfidSlots.TryGetValue(station.Name, out var slot))
            {
                return;
            }

            Runtime.Rfid.SetCurrentTag(slot.ReaderIndex, slot.AntennaOffset, "");
            WriteDiagnostics($"RFID clear {station.Name} -> slot {slot.ReaderIndex}:{slot.AntennaOffset}");
        }

        private static bool IsSmStation(StationNodes station)
            => station.Kind == StationKind.Simple && station.Name.Contains("_SMM", StringComparison.OrdinalIgnoreCase);

        private static bool IsAoiStation(StationNodes station)
            => station.Kind == StationKind.Simple && station.Name.Contains("_AOIM", StringComparison.OrdinalIgnoreCase);

        private static bool IsIvpStation(StationNodes station)
            => station.Kind == StationKind.Simple && station.Name.Contains("_IVPM", StringComparison.OrdinalIgnoreCase);

        private static int GetTransportIndexForStation(StationNodes station)
        {
            if (station.Name.Length >= 2 &&
                station.Name[0] == 'T' &&
                char.IsDigit(station.Name[1]))
            {
                return station.Name[1] - '0';
            }

            return 0;
        }

        private static void HandleSmSerialSignal(StationNodes station, int signalValue, string signalLabel)
        {
            int transportIndex = GetTransportIndexForStation(station);

            if (SmSerial is null)
            {
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {station.Name} -> SM {signalLabel} rejected: serial host not initialized.");
                return;
            }

            if (SmSerial.TrySendSignal(transportIndex, signalValue, out var serialMessage))
            {
                WriteDiagnostics($"SM serial signal {station.Name} transport={transportIndex} value={signalValue} details={serialMessage}");
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {station.Name} -> SM {signalLabel} sent via {serialMessage}");
            }
            else
            {
                WriteDiagnostics($"SM serial signal failed {station.Name} transport={transportIndex} value={signalValue} details={serialMessage}");
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {station.Name} -> SM {signalLabel} rejected: {serialMessage}");
            }
        }

        private static void HandleStationAction(StationNodes station, char keyChar, OpcServer server)
        {
            switch (keyChar)
            {
                case 'T':
                    string simpleArrivalReason = "";
                    if (station.Kind == StationKind.TS)
                    {
                        if (!TryApplyLastReleasedTagToStationReader(station, out var tsTriggerRejectReason))
                        {
                            Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {station.Name} -> TS arrival rejected: {tsTriggerRejectReason}");
                            break;
                        }

                        var liveTsData = GetMutableStationData(station);
                        SetFieldValue(liveTsData, "bSensor", true);
                        SetFieldValue(liveTsData, "bTrigger", true);
                        ApplyStationChanges(station, server);
                        Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {station.Name} -> TS arrival from last WP tag {LastReleasedWpTag} (source {LastReleasedWpSource}) -> bSensor=True, bTrigger=True");
                        _ = AutoResetNodeAsync(station, server, 1500, data => SetFieldValue(data, "bTrigger", false));
                        break;
                    }

                    if (station.Kind == StationKind.Simple && TryApplyLastReleasedTagToStationReader(station, out simpleArrivalReason))
                    {
                        var simpleData = GetMutableStationData(station);
                        SetFieldValue(simpleData, "bSensor", true);
                        SetFieldValue(simpleData, "bTrigger", true);
                        if (IsAoiStation(station))
                        {
                            // Henry: AOI must keep manual per-step control so we can debug the
                            // legacy Janitza trigger sequence one OPC bit at a time.
                            SetFieldValue(simpleData, "bAOIaktiv", true);
                        }
                        ApplyStationChanges(station, server);
                        var simpleTriggerHoldMs = IsAoiStation(station) ? 3500 : 1500;
                        if (IsAoiStation(station))
                        {
                            PrintAoiState(station, $"simple arrival from last WP tag {LastReleasedWpTag} (source {LastReleasedWpSource}) -> bSensor=True, bTrigger=True");
                        }
                        else
                        {
                            Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {station.Name} -> simple arrival from last WP tag {LastReleasedWpTag} (source {LastReleasedWpSource}) -> bSensor=True, bTrigger=True");
                        }
                        _ = AutoResetNodeAsync(station, server, simpleTriggerHoldMs, data => SetFieldValue(data, "bTrigger", false), "T auto-reset -> bTrigger=False");
                        break;
                    }

                    var triggerData = GetMutableStationData(station);
                    SetFieldValue(triggerData, "sLRID", $"JANITZA_SIM_{station.Name}");
                    var shouldAutoResetAoiTestMode = false;
                    if (IsAoiStation(station) && GetFieldValue(triggerData, "bAOI_TestModeAktiv", false))
                    {
                        // Henry: In AOI test mode there is intentionally no released WP tag.
                        // Inject a synthetic RFID tag anyway, because Janitza must still read
                        // a physical-looking carrier ID and create the temporary DB row from it.
                        if (!TryApplyStandaloneCycleTagToStationReader(station, out var standaloneTag, out simpleArrivalReason))
                        {
                            PrintAoiState(station, $"AOI test arrival rejected: {simpleArrivalReason}");
                            break;
                        }
                        SetFieldValue(triggerData, "bSensor", true);
                        SetFieldValue(triggerData, "bAOIaktiv", true);
                        SetFieldValue(triggerData, "sLRID", standaloneTag);
                        shouldAutoResetAoiTestMode = true;
                    }
                    SetFieldValue(triggerData, "bTrigger", true);
                    ApplyStationChanges(station, server);
                    var reasonText = station.Kind == StationKind.Simple ? $" (fallback: {simpleArrivalReason})" : "";
                    var fallbackTriggerHoldMs = IsAoiStation(station) ? 3500 : 1500;
                    if (IsAoiStation(station))
                    {
                        PrintAoiState(station, $"bTrigger=True, sLRID={GetFieldValue(triggerData, "sLRID", "")}{reasonText}");
                    }
                    else
                    {
                        Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {station.Name} -> bTrigger=True, sLRID={GetFieldValue(triggerData, "sLRID", "")}{reasonText}");
                    }
                    _ = AutoResetNodeAsync(station, server, fallbackTriggerHoldMs, data => SetFieldValue(data, "bTrigger", false), "T auto-reset -> bTrigger=False");
                    if (shouldAutoResetAoiTestMode)
                    {
                        // Henry: AOI test mode is only the SPS-side admission bit for the incoming
                        // standalone test frame. Janitza persists the carrier-specific test state
                        // in TAG_ID.AOItestMode afterwards, so the SPS bit must fall back to False
                        // before the next production frame can arrive normally.
                        _ = AutoResetNodeAsync(station, server, fallbackTriggerHoldMs + 250, data => SetFieldValue(data, "bAOI_TestModeAktiv", false), "AOI bAOI_TestModeAktiv auto-reset -> False");
                    }
                    break;

                case 'S':
                    SetFieldValue(GetMutableStationData(station), "bSensor", true);
                    ApplyStationChanges(station, server);
                    if (station.Kind == StationKind.WP)
                    {
                        PrintWpState(station, "bSensor=True");
                    }
                    else
                    {
                        Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {station.Name} -> bSensor=True");
                    }
                    break;

                case '0':
                    var wpReleaseCompleted =
                        station.Kind == StationKind.WP &&
                        (GetFieldValue(GetStationNodeData(station), "bFreigabe2", false) ||
                         GetLiveDirection(station) > 0 ||
                         GetFieldValue(GetStationNodeData(station), "iRichtungOK", (ushort)0) > 0);
                    var resetData = GetMutableStationData(station);
                    SetFieldValue(resetData, "bSensor", false);
                    if (station.Kind == StationKind.WP)
                    {
                        if (wpReleaseCompleted)
                        {
                            SetLastReleasedWpTag(station);
                        }
                        Runtime?.Wpt.ClearStart2Ready(station.Name);
                        Runtime?.AptoolCamera.ClearStart2Ready(station.Name);
                        SetFieldValue(resetData, "bSensor2", false);
                        SetFieldValue(resetData, "bTrigger2", false);
                        SetFieldValue(resetData, "bTrigger3", false);
                        SetFieldValue(resetData, "bFreigabe2", false);
                        SetFieldValue(resetData, "iRichtung", (ushort)0);
                        SetFieldValue(resetData, "iRichtung2", (ushort)0);
                        SetFieldValue(resetData, "iRichtungOK", (ushort)0);
                        WriteDiagnostics($"WP tag remove {station.Name} existing={ActiveWpCycleTags.GetValueOrDefault(station.Name, "<missing>")}");
                        ActiveWpCycleTags.Remove(station.Name);
                    }
                    else if (station.Kind == StationKind.TS)
                    {
                        SetFieldValue(resetData, "bTrigger", false);
                        SetFieldValue(resetData, "bFreigabe", false);
                        SetFieldValue(resetData, "iRichtung", (ushort)0);
                        SetFieldValue(resetData, "iRichtung2", (ushort)0);
                        SetFieldValue(resetData, "iRichtungOK", (ushort)0);
                        ClearStationRfidReader(station);
                    }
                    else if (station.Kind == StationKind.Simple)
                    {
                        var nodeData = GetStationNodeData(station);
                        SetFieldValue(resetData, "bTrigger", false);
                        if (IsIvpStation(station))
                        {
                            // Henry: Key 0 confirms physical removal in AOI test mode and also
                            // completes a normal IVP exit by clearing all second-position signals.
                            SetFieldValue(resetData, "bSensor2", false);
                            SetFieldValue(resetData, "bTrigger2", false);
                            SetFieldValue(resetData, "bFreigabe2", false);
                            SetFieldValue(resetData, "iRichtung", (ushort)0);
                            SetFieldValue(resetData, "iRichtung2", (ushort)0);
                            SetFieldValue(resetData, "iRichtungOK", (ushort)0);
                        }
                        if (IsAoiStation(station))
                        {
                            var hasStandaloneTag = ActiveStandaloneCycleTags.TryGetValue(station.Name, out var standaloneTag) && !string.IsNullOrWhiteSpace(standaloneTag);
                            // Henry: By the time the operator removes the AOI test frame, the SPS-side
                            // bAOI_TestModeAktiv bit has already been auto-reset to False. The downstream
                            // TSBM1/IVP transfer must therefore depend on the persisted standalone
                            // carrier tag, not on the live OPC admission bit anymore.
                            var keepForTs = hasStandaloneTag;
                            if (keepForTs)
                            {
                                // Henry: Standalone AOI test carriers do not originate from a WP.
                                // Cache their RFID tag on removal so TSBM1/IVP can continue with
                                // the exact same temporary carrier later in the test flow.
                                LastReleasedWpTag = standaloneTag;
                                LastReleasedWpSource = station.Name;
                            }
                            // Henry: AOI local reset via key 0 must clear the same AOI OPC bits as the
                            // full station reset so Janitza returns visually to the idle/waiting state.
                            // Keep bBereit untouched, but clear bFreigabe/bFehler as well; otherwise
                            // the operator sees a half-finished AOI state after physically removing the frame.
                            // Do not clear bAOI_TestModeAktiv here: F3 controls that mode separately.
                            SetFieldValue(resetData, "bTriggerP", false);
                            SetFieldValue(resetData, "bSensorP", false);
                            SetFieldValue(resetData, "bEinlaufAOI", false);
                            SetFieldValue(resetData, "bAOI_IO", false);
                            SetFieldValue(resetData, "bAOI_NIO", false);
                            SetFieldValue(resetData, "bAOI_ERROR", false);
                            SetFieldValue(resetData, "bAOIaktiv", false);
                            SetFieldValue(resetData, "bFreigabe", false);
                            SetFieldValue(resetData, "bFehler", false);
                            ActiveStandaloneCycleTags.Remove(station.Name);
                        }
                        ClearStationRfidReader(station);
                    }
                    ApplyStationChanges(station, server);
                    if (station.Kind == StationKind.WP)
                    {
                        var suffix = wpReleaseCompleted && !string.IsNullOrWhiteSpace(LastReleasedWpTag)
                            ? $" -> released tag cached for TS: {LastReleasedWpTag}"
                            : " -> local reset/no released tag cached";
                        PrintWpState(station, "bSensor=False, bSensor2=False" + suffix);
                    }
                    else
                    {
                        var resetDescription = IsIvpStation(station)
                            ? "bSensor=False, bSensor2=False"
                            : "bSensor=False";
                        Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {station.Name} -> {resetDescription}");
                    }
                    break;

                case 'X':
                    if (station.Kind != StationKind.WP)
                    {
                        Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {station.Name} -> action only valid for WP stations.");
                        break;
                    }

                    if (!IsWpReadyForStart1(station, out var start1RejectReason))
                    {
                        PrintWpState(station, $"Start1 rejected -> {start1RejectReason}");
                        break;
                    }

                    ApplyWpCycleTagToRfidReader(station);
                    // The RFID simulator has pushed the new pmstat already. Give PaVis' RFID
                    // receive thread a short deterministic window to update RFID_RcvBuffer before
                    // Start1 enters the common tag-read path.
                    Thread.Sleep(150);
                    Runtime?.Wpt.ClearStart2Ready(station.Name);
                    Runtime?.AptoolCamera.ClearStart2Ready(station.Name);
                    var start1Data = GetMutableStationData(station);
                    SetFieldValue(start1Data, "sLRID", $"JANITZA_SIM_{station.Name}");
                    SetFieldValue(start1Data, "bSensor2", true);
                    SetFieldValue(start1Data, "bTrigger2", true);
                    ApplyStationChanges(station, server);
                    PrintWpState(station, "Start1 -> bTrigger2=True, bSensor2=True");
                    break;

                case 'Z':
                    if (station.Kind != StationKind.WP)
                    {
                        Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {station.Name} -> action only valid for WP stations.");
                        break;
                    }

                    if (!IsWpReadyForStart2(station, out var start2RejectReason))
                    {
                        PrintWpState(station, $"Start2 rejected -> {start2RejectReason}");
                        break;
                    }

                    var start2Data = GetMutableStationData(station);
                    SetFieldValue(start2Data, "bSensor2", true);
                    SetFieldValue(start2Data, "bTrigger3", true);
                    Runtime?.Wpt.ClearStart2Ready(station.Name);
                    Runtime?.AptoolCamera.ClearStart2Ready(station.Name);
                    ApplyStationChanges(station, server);
                    PrintWpState(station, "Start2 -> bTrigger3=True, bSensor2=True");
                    break;

                case 'I':
                    {
                        WriteStationDiagnostics(station, "KeyI.beforeRead");
                        // Henry: The WP ACK simulation must mirror only the real live OPC value.
                        //         No cached or documented fallback direction is allowed here.
                        var richtung = GetLiveDirection(station);
                        WriteDiagnostics($"{station.Name} KeyI.selectedDirection={richtung} stationKind={station.Kind}");
                        if (richtung == 0)
                        {
                            WriteDiagnostics($"{station.Name} KeyI.rejectedNoLiveDirection stationKind={station.Kind}");
                        }
                        SetFieldValue(GetMutableStationData(station), "iRichtungOK", richtung);
                        WriteStationDiagnostics(station, "KeyI.afterSetField");
                    }
                    ApplyStationChanges(station, server);
                    WriteStationDiagnostics(station, "KeyI.afterApply");
                    if (station.Kind == StationKind.WP)
                    {
                        PrintWpState(station, "I -> iRichtungOK follows current live OPC iRichtung");
                    }
                    else
                    {
                        PrintTsState(station, "I -> iRichtungOK follows current live OPC iRichtung");
                    }
                    break;

                case 'R':
                    ResetStation(station, server);
                    Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {station.Name} -> reset");
                    break;

                case 'G':
                case 'K':
                case 'N':
                    if (!IsSmStation(station))
                    {
                        Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {station.Name} -> action only valid for SM stations.");
                        break;
                    }

                    HandleSmSerialSignal(station, keyChar == 'G' ? 1 : keyChar == 'K' ? 2 : 3, keyChar == 'G' ? "START" : keyChar == 'K' ? "OK" : "NOK");
                    break;

                default:
                    Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Unknown action '{keyChar}' for {station.Name}");
                    break;
            }
        }

        private static async Task AutoResetNodeAsync(StationNodes station, OpcServer server, int delayMs, Action<OpcDataObject> resetAction, string? wpActionLabel = null)
        {
            await Task.Delay(delayMs);
            resetAction(GetMutableStationData(station));
            ApplyStationChanges(station, server);
            if (station.Kind == StationKind.WP && !string.IsNullOrWhiteSpace(wpActionLabel))
            {
                PrintWpState(station, wpActionLabel);
            }
            else if (IsAoiStation(station) && !string.IsNullOrWhiteSpace(wpActionLabel))
            {
                PrintAoiState(station, wpActionLabel);
            }
        }

        private static void ResetStation(StationNodes station, OpcServer server)
        {
            var liveData = GetMutableStationData(station);
            SetFieldValue(liveData, "bTrigger", false);
            SetFieldValue(liveData, "bSensor", false);
            SetFieldValue(liveData, "bFreigabe", false);
            SetFieldValue(liveData, "bBereit", false);
            SetFieldValue(liveData, "bFehler", false);
            SetFieldValue(liveData, "sLRID", "");
            SetFieldValue(liveData, "iRichtung", (ushort)0);
            SetFieldValue(liveData, "iRichtung2", (ushort)0);
            SetFieldValue(liveData, "iRichtungOK", (ushort)0);

            if (station.Kind == StationKind.WP)
            {
                SetFieldValue(liveData, "bTrigger2", false);
                SetFieldValue(liveData, "bTrigger3", false);
                SetFieldValue(liveData, "bTrigger2Ack", false);
                SetFieldValue(liveData, "bSensor2", false);
                SetFieldValue(liveData, "bFreigabe2", false);
                SetFieldValue(liveData, "bTaster", false);
            }

            if (station.Kind == StationKind.TS)
            {
                SetFieldValue(liveData, "bSensor_gerade", false);
                SetFieldValue(liveData, "bSensor_links", false);
                SetFieldValue(liveData, "bSensor_rechts", false);
            }

            if (IsAoiStation(station))
            {
                SetFieldValue(liveData, "bTriggerP", false);
                SetFieldValue(liveData, "bSensorP", false);
                SetFieldValue(liveData, "bEinlaufAOI", false);
                SetFieldValue(liveData, "bAOI_IO", false);
                SetFieldValue(liveData, "bAOI_NIO", false);
                SetFieldValue(liveData, "bAOI_ERROR", false);
                SetFieldValue(liveData, "bAOIaktiv", false);
                SetFieldValue(liveData, "bAOI_TestModeAktiv", false);
            }
            ApplyStationChanges(station, server);
            ActiveWpCycleTags.Remove(station.Name);
            ActiveStandaloneCycleTags.Remove(station.Name);
            Runtime?.Wpt.ClearStart2Ready(station.Name);
            Runtime?.AptoolCamera.ClearStart2Ready(station.Name);
            if (station.Kind == StationKind.TS)
            {
                ClearStationRfidReader(station);
            }
            else if (station.Kind == StationKind.Simple)
            {
                ClearStationRfidReader(station);
            }
        }

        private static void PrintHelp(IEnumerable<StationSelection> selections, string mode)
        {
            Console.WriteLine($"Server running on: {SimulationConfig.OpcEndpoint}");
            Console.WriteLine($"DeviceStatus.Mode = {mode}");
            Console.WriteLine();
            Console.WriteLine("Global keys:");
            Console.WriteLine("  [M] Toggle DeviceStatus.Mode RUN/STOP");
            Console.WriteLine("  [H] Refresh help/status");
            Console.WriteLine("  [Q] Quit");
            Console.WriteLine();
            Console.WriteLine($"WPT clients auto-connect to: {SimulationConfig.WptServerHost}:{SimulationConfig.WptServerPort}");
            Console.WriteLine($"Simulation Base.xml: {SimulationConfig.BaseXmlPath}");
            Console.WriteLine($"Simulation profile: {SimulationConfig.Profile} (source: {SimulationConfig.ProfileSource}; override: --profile ap1..ap8|ap1-nocam..ap8-nocam|aoi1|aoi1-nocam|aoi2|aoi2-nocam|ivp1|ivp1-nocam|ivp2|ivp2-nocam or JANITZA_SIM_PROFILE)");
            Console.WriteLine($"Active profile target: {SimulationConfig.ActiveProfileTargetDescription}");
            Console.WriteLine($"WPT disabled stations: {FormatDisabledWptStations()} (Base.xml + JANITZA_WPT_DISABLED)");
            Console.WriteLine($"WPT GetCam simulated Part/DMC: {SimulationConfig.LateJobPart} (override: JANITZA_SIM_PART)");
            Console.WriteLine($"APtool camera simulators: {FormatAptoolCameraStations()}");
            Console.WriteLine($"AOI mode: {SimulationConfig.AoiMode}");
            if (SimulationConfig.StationModeDisplayLines.Count > 0)
            {
                Console.WriteLine("Station runtime config:");
                foreach (var line in SimulationConfig.StationModeDisplayLines)
                {
                    Console.WriteLine($"  {line}");
                }

                Console.WriteLine();
            }

            if (SimulationConfig.ConfigurationWarnings.Count > 0)
            {
                Console.WriteLine("Configuration warnings:");
                foreach (var warning in SimulationConfig.ConfigurationWarnings)
                {
                    Console.WriteLine($"  {warning}");
                }

                Console.WriteLine();
            }
            Console.WriteLine();
            Console.WriteLine("Station selection:");

            foreach (var item in selections)
            {
                Console.WriteLine($"  [{item.Selector}] {item.Name} ({item.Kind})");
            }

            Console.WriteLine();
            Console.WriteLine("Station actions:");
            Console.WriteLine("  [T] Simple/TS: trigger arrival. For TS, inject last released WP tag into RFID + set bSensor + pulse bTrigger");
            Console.WriteLine("  [F8] AOI only: set bEinlaufAOI=True");
            Console.WriteLine("  [F9] AOI only: set bTriggerP=True + bSensorP=True");
            Console.WriteLine("  [F10] AOI only: set bTriggerP=False");
            Console.WriteLine("  [ENTER/F11] AOI only: send one manual GÖPEL BOARD_REQUEST through APtool to LS");
            Console.WriteLine("  [F12] AOI only: cycle BOARD result NORMAL -> DELAYED -> INVALID_THEN_VALID -> SUPPRESS");
            Console.WriteLine("  [F2] AOI only: set bSensorP=False");
            Console.WriteLine("  [F3] AOI only: toggle bAOI_TestModeAktiv");
            Console.WriteLine("  [F4] IVP only: request exit with bSensor2=True + bTrigger2=True");
            Console.WriteLine("  [F5] IVP only: toggle bBufferReady (M_TSB waits while False)");
            Console.WriteLine("  [F6] IVP only: finish manual repair and send deferred GÖPEL Command 1");
            Console.WriteLine("  [F2/F3/F4/F6] WP/TS only: force iRichtungOK=1/2/3/4 for direction tests");
            Console.WriteLine("  [F1] WP only: auto-run WP -> TS -> SM OK -> AOI OK, then stop before Rücklauf/TSB");
            Console.WriteLine("  [F5] SM only: send START (serial 1)");
            Console.WriteLine("  [F6] SM only: send OK (serial 2)");
            Console.WriteLine("  [F7] SM only: send NOK (serial 3)");
            Console.WriteLine("  [G/K/N] SM serial actions also exist, but can collide with station selectors");
            Console.WriteLine("  [S] bSensor=True");
            Console.WriteLine("  [0] bSensor=False (WP/IVP also force bSensor2=False)");
            Console.WriteLine("  [X] WP only -> Start1: bTrigger2=True + bSensor2=True; PaVis must reset bTrigger2");
            Console.WriteLine("  [Z] WP only -> Start2: bTrigger3=True + bSensor2=True; PaVis must reset bTrigger3");
            Console.WriteLine("  [I] iRichtungOK = current live OPC iRichtung only (recommended realistic ACK)");
            Console.WriteLine("  [R] Reset selected station");
            Console.WriteLine();
            Console.WriteLine("Waiting for PaVis connection...");
            Console.WriteLine();
        }
    }
}
