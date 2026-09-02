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

        // Henry: ADDED 2026-09-01 — Feierabend is installation-wide, so its SPS handshake
        // belongs to DeviceStatus rather than any individual WP/TS/SM station structure.
        public bool bFeierabendTrigger
        {
            get => ReadField(nameof(bFeierabendTrigger), false);
            set => WriteField(nameof(bFeierabendTrigger), value);
        }

        // Henry: ADDED 2026-09-01 — PaVis sets this only after Fluxer and Welle are proven
        // empty; the SPS consumes it and resets it after the physical stop is accepted.
        public bool bFeierabendFreigabe
        {
            get => ReadField(nameof(bFeierabendFreigabe), false);
            set => WriteField(nameof(bFeierabendFreigabe), value);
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
        // Henry: ADDED 2026-09-01 — direct scalar nodes mirror DeviceStatus fields because
        // PaVis reads/writes Omron structure members by their dot-notation NodeId.
        public OpcDataVariableNode<bool> FeierabendTriggerNode { get; private set; } = null!;
        public OpcDataVariableNode<bool> FeierabendFreigabeNode { get; private set; } = null!;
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
                    // Henry: ADDED 2026-09-01 — Feierabend uses direct DeviceStatus member
                    // node writes. Mirror LS acknowledgements back into the diagnostic structure.
                    if (ReferenceEquals(token.Node, FeierabendTriggerNode) ||
                        ReferenceEquals(token.Node, FeierabendFreigabeNode))
                    {
                        var directValue = token.Value?.Value;
                        var value = directValue is bool boolValue && boolValue;
                        var fieldName = ReferenceEquals(token.Node, FeierabendTriggerNode)
                            ? "bFeierabendTrigger"
                            : "bFeierabendFreigabe";
                        var deviceStatus = (OpcDataObject)DeviceStatusNode.Value;
                        Program.SetFieldValue(deviceStatus, fieldName, value);
                        Program.WriteDiagnostics($"DeviceStatus AfterWrite field={fieldName} value={value}");
                        continue;
                    }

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
            deviceStatus["bFeierabendTrigger"].Value = false;
            deviceStatus["bFeierabendFreigabe"].Value = false;
            DeviceStatusNode = new OpcDataVariableNode("DeviceStatus", deviceStatus);
            yield return DeviceStatusNode;
            DeviceStatusModeNode = new OpcDataVariableNode<string>("DeviceStatus.Mode", "RUN");
            yield return DeviceStatusModeNode;
            FeierabendTriggerNode = new OpcDataVariableNode<bool>("DeviceStatus.bFeierabendTrigger", false);
            yield return FeierabendTriggerNode;
            FeierabendFreigabeNode = new OpcDataVariableNode<bool>("DeviceStatus.bFeierabendFreigabe", false);
            yield return FeierabendFreigabeNode;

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
        // Henry: Keep the automatic test scenario explicit so the same route engine can later
        // exercise AOI-NOK, IVP and AOI test-mode without duplicating the nominal SPS sequence.
        private enum AutoCycleScenario
        {
            NominalAoiOk,
            AoiNokIvpOk,
            AoiNokIvpNok,
            AoiTestMode,
            AoiNokIvpApModeBypass
        }

        private sealed class AutoCycleRoute
        {
            public StationNodes Wp { get; init; } = null!;
            public StationNodes Tsf { get; init; } = null!;
            public StationNodes Sm { get; init; } = null!;
            public StationNodes Aoi { get; init; } = null!;
            public StationNodes MiddleTsb { get; init; } = null!;
            public StationNodes Ivp { get; init; } = null!;
            public StationNodes ReturnTsb { get; init; } = null!;
        }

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
        // Henry: ADDED 2026-08-06 — independent commissioning harness for direct PC ↔ real SEHO
        // RS232 tests. It does not use SPS/OPC station triggers and is activated only by the operator.
        private static SehoRs232DirectTestHost? SehoRs232DirectTest;
        // Henry: F1 now owns the complete nominal carrier cycle, not only the path to AOI.
        private static bool AutoNominalCycleRunning;
        // Henry: F7 selects one explicit full-cycle scenario; F1 executes it. Keep the
        // production-safe AOI-OK route as the default after every simulator restart.
        private static AutoCycleScenario SelectedAutoCycleScenario = AutoCycleScenario.NominalAoiOk;
        // Henry: ADDED 2026-09-01 — continuous production stays sequential because F1 still
        // contains shared legacy carrier state. One automatic frame at a time is intentional.
        private static Task? ProductionSimulationTask;
        private static bool ProductionSimulationPaused;
        private static bool ProductionSimulationStopRequested;
        private static bool? AutoCycleLastResult;
        private static string AutoCycleLastError = "";
        private static int ProductionSimulationOkCount;
        private static int ProductionSimulationNokCount;
        private static int ProductionSimulationTestModeCount;
        private static int ProductionSimulationAbortedCount;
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
            SehoRs232DirectTest = SimulationConfig.SehoRs232DirectTest is { } directTestConfig
                ? new SehoRs232DirectTestHost(directTestConfig)
                : null;
            // Henry: Open the configured simulated SEHO ports immediately, matching a real
            // machine that is already listening when PaVis transmits the production frame.
            foreach (var serialStartupMessage in SmSerial.StartAll())
            {
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] SM serial {serialStartupMessage}");
                WriteDiagnostics($"SM serial startup {serialStartupMessage}");
            }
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
                        // Henry: ADDED 2026-08-06 — Ctrl+F1 deliberately avoids collision with
                        // station selectors and starts the separate direct SEHO commissioning test.
                        case var _ when key.Key == ConsoleKey.F1 && key.Modifiers.HasFlag(ConsoleModifiers.Control):
                            HandleSehoRs232DirectTest(restart: false);
                            break;
                        // Henry: ADDED 2026-08-06 — Ctrl+R always restarts the direct RS232 test,
                        // including when SEHO never answered START/OK/NOK and a timeout is pending.
                        case var _ when key.Key == ConsoleKey.R && key.Modifiers.HasFlag(ConsoleModifiers.Control):
                            HandleSehoRs232DirectTest(restart: true);
                            break;
                        case 'M':
                            ToggleMode(janitzaMgr, server);
                            break;
                        // Henry: ADDED 2026-09-01 — Ctrl+F8/F9 model the two SPS-owned
                        // handshake actions without colliding with selected-station F8/F9 tests.
                        case var _ when key.Key == ConsoleKey.F8 && key.Modifiers.HasFlag(ConsoleModifiers.Control):
                            _ = StartFeierabendTestAsync(janitzaMgr, server);
                            break;
                        case var _ when key.Key == ConsoleKey.F9 && key.Modifiers.HasFlag(ConsoleModifiers.Control):
                            SetFeierabendFreigabe(janitzaMgr, server, false);
                            Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] DeviceStatus.bFeierabendFreigabe -> False (SPS acknowledgement)");
                            break;
                        // Henry: Ctrl modifiers preserve legacy single-key station selectors.
                        case var _ when key.Key == ConsoleKey.P && key.Modifiers.HasFlag(ConsoleModifiers.Control):
                            StartOrPauseProductionSimulation(janitzaMgr, server, runtime);
                            break;
                        case var _ when key.Key == ConsoleKey.O && key.Modifiers.HasFlag(ConsoleModifiers.Control):
                            RequestProductionSimulationStop();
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
                                    // Henry: Command 3 only loads the Verify dataset. F6 represents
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
                                    // Henry: MODIFIED 2026-08-25 - manual SM tests use the same
                                    // '+' plus validated PRG_TAG exchange as the automatic route.
                                    _ = HandleSmModernCycleAsync(currentStation);
                                    continue;
                                }

                                if ((key.Key == ConsoleKey.F6 || key.Key == ConsoleKey.F7) && IsSmStation(currentStation))
                                {
                                    Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {currentStation.Name} -> no final RS232 OK/NOK exists in the modern SEHO protocol.");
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
                                    // Henry: Send the final BOARD_REQUEST without REQUEST_ID so the
                                    // manual test uses the same telegram agreed for production.
                                    var boardResult = runtime.AptoolCamera
                                        .SendBoardRequestAsync(currentStation.Name)
                                        .GetAwaiter()
                                        .GetResult();
                                    Console.WriteLine(boardResult.Success
                                        ? $"[{DateTime.Now:HH:mm:ss}] {currentStation.Name} -> BOARD_REQUEST sent"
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

                                if (key.Key == ConsoleKey.F7 && currentStation.Kind == StationKind.WP)
                                {
                                    // Henry: Select the next complete lifecycle without changing
                                    // Base.xml or rebuilding between AOI/IVP routing tests.
                                    SelectedAutoCycleScenario = SelectedAutoCycleScenario switch
                                    {
                                        AutoCycleScenario.NominalAoiOk => AutoCycleScenario.AoiNokIvpOk,
                                        AutoCycleScenario.AoiNokIvpOk => AutoCycleScenario.AoiNokIvpNok,
                                        AutoCycleScenario.AoiNokIvpNok => AutoCycleScenario.AoiTestMode,
                                        AutoCycleScenario.AoiTestMode => AutoCycleScenario.AoiNokIvpApModeBypass,
                                        _ => AutoCycleScenario.NominalAoiOk
                                    };
                                    Console.WriteLine(
                                        $"[{DateTime.Now:HH:mm:ss}] {currentStation.Name} -> F1 scenario selected: {SelectedAutoCycleScenario}");
                                    continue;
                                }

                                if (key.Key == ConsoleKey.F1)
                                {
                                    if (currentStation.Kind != StationKind.WP)
                                    {
                                        Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {currentStation.Name} -> F1 auto path is only valid from a WP station.");
                                        continue;
                                    }

                                    if (AutoNominalCycleRunning)
                                    {
                                        Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {currentStation.Name} -> F1 nominal cycle ignored: another automatic cycle is already running.");
                                        continue;
                                    }

                                    // Henry: F1 runs the explicit scenario selected with F7.
                                    _ = RunAutoNominalCycleAsync(currentStation, janitzaMgr, server, runtime,
                                        SelectedAutoCycleScenario);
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
                SehoRs232DirectTest?.Dispose();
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
                // Henry: ADDED 2026-08-06 — expose the standalone SEHO test controls in the
                // production profile too, where no station/OPC help screen is otherwise shown.
                Console.WriteLine("[Ctrl+F1] Start SEHO RS232 test   [Ctrl+R] Restart test   [H] Refresh status   [Q] Quit");

                bool running = true;
                while (running)
                {
                    var key = Console.ReadKey(intercept: true);
                    switch (char.ToUpperInvariant(key.KeyChar))
                    {
                        // Henry: ADDED 2026-08-06 — production profile has no OPC station loop,
                        // but must still expose the same standalone SEHO RS232 commissioning test.
                        case var _ when key.Key == ConsoleKey.F1 && key.Modifiers.HasFlag(ConsoleModifiers.Control):
                            HandleSehoRs232DirectTest(restart: false);
                            break;
                        case var _ when key.Key == ConsoleKey.R && key.Modifiers.HasFlag(ConsoleModifiers.Control):
                            HandleSehoRs232DirectTest(restart: true);
                            break;
                        case 'Q':
                            Console.WriteLine("Stopping...");
                            running = false;
                            break;
                        case 'H':
                            ConsoleDashboard.PrintStatus(runtime, "N/A (OPC disabled)");
                            Console.WriteLine("[Ctrl+F1] Start SEHO RS232 test   [Ctrl+R] Restart test   [H] Refresh status   [Q] Quit");
                            break;
                    }
                }
            }
        finally
        {
            SmSerial?.Dispose();
            SehoRs232DirectTest?.Dispose();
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

        // Henry: Run one complete nominal carrier lifecycle through the real LS handshakes.
        // The simulator supplies physical/SPS/Göpel events only; LS remains responsible for
        // SMfin, AOIfin, AOIres, routing, return traceability and final TAG deletion.
        private static async Task RunAutoNominalCycleAsync(StationNodes wpStation,
                                                           JanitzaNodeManager manager,
                                                           OpcServer server,
                                                           SimulationRuntime runtime,
                                                           AutoCycleScenario scenario,
                                                           AutoCycleRoute? configuredRoute = null)
        {
            AutoCycleRoute? route = configuredRoute;
            if (route is null && !TryResolveAutoCycleRoute(wpStation, manager, out route, out var rejectReason))
            {
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {wpStation.Name} -> F1 nominal cycle rejected: {rejectReason}");
                AutoCycleLastResult = false;
                AutoCycleLastError = rejectReason;
                return;
            }

            AutoCycleLastResult = null;
            AutoCycleLastError = "";
            AutoNominalCycleRunning = true;
            try
            {
                Console.WriteLine(
                    $"[{DateTime.Now:HH:mm:ss}] {wpStation.Name} -> F1 nominal cycle start: " +
                    $"scenario={scenario} WP={route!.Wp.Name} TSF={route.Tsf.Name} SM={route.Sm.Name} " +
                    $"AOI={route.Aoi.Name} M_TSB={route.MiddleTsb.Name} IVP={route.Ivp.Name} TSB={route.ReturnTsb.Name}");

                bool isAoiTestMode = scenario == AutoCycleScenario.AoiTestMode;
                bool expectsAoiNok = scenario is AutoCycleScenario.AoiNokIvpOk
                    or AutoCycleScenario.AoiNokIvpNok
                    or AutoCycleScenario.AoiNokIvpApModeBypass;
                bool usesIvpRepair = scenario is AutoCycleScenario.AoiNokIvpOk
                    or AutoCycleScenario.AoiNokIvpNok;
                bool bypassesIvp = scenario == AutoCycleScenario.AoiNokIvpApModeBypass;
                var aoiResultScenario = expectsAoiNok
                    ? AoiBoardResultScenario.ForceNok
                    : AoiBoardResultScenario.ForceOk;

                if (!runtime.AptoolCamera.SetBoardResultScenario(route.Aoi.Name, aoiResultScenario))
                {
                    Console.WriteLine(
                        $"[{DateTime.Now:HH:mm:ss}] {route.Aoi.Name} -> F1 nominal cycle aborted: " +
                        "no AOI camera simulator is configured for this station.");
                    return;
                }

                if (!runtime.AptoolCamera.SetIvpRepairResultScenario(
                        route.Ivp.Name,
                        scenario == AutoCycleScenario.AoiNokIvpNok
                            ? IvpRepairResultScenario.Nok
                            : IvpRepairResultScenario.Ok))
                {
                    AbortAutoCycle(route.Ivp.Name, "no IVP camera simulator is configured for this station");
                    return;
                }

                // Henry: The bypass scenario is decided by the real paired IVP OPC bit at M_TSB.
                // All other scenarios explicitly restore repair mode before starting the carrier.
                SetFieldValue(GetMutableStationData(route.Ivp), "bAPModeEin", bypassesIvp);
                SetFieldValue(GetMutableStationData(route.Ivp), "bBufferReady", false);
                ApplyStationChanges(route.Ivp, server);

                // Henry: A previous manual cycle may leave iRichtungOK and the last released
                // RFID cached. F1 must prove that this run produced a fresh release instead of
                // silently forwarding the preceding carrier after an early WP abort.
                string? releasedTagBeforeCycle = LastReleasedWpTag;
                var wpInitialData = GetMutableStationData(wpStation);
                SetFieldValue(wpInitialData, "iRichtungOK", (ushort)0);
                ApplyStationChanges(wpStation, server);

                HandleStationAction(wpStation, 'X', server);
                await Task.Delay(2000);

                if (!await WaitForWpStart2ReadyAsync(wpStation, 25000))
                {
                    AbortAutoCycle(wpStation.Name, "WP never became ready for Start2");
                    return;
                }

                HandleStationAction(wpStation, 'Z', server);
                if (!await WaitForWpDirectionReadyAsync(wpStation, 20000))
                {
                    AbortAutoCycle(wpStation.Name, "WP never produced a new iRichtung after Start2");
                    return;
                }

                HandleStationAction(wpStation, 'I', server);
                if (!await WaitForWpFinalReleaseAsync(wpStation, 10000))
                {
                    AbortAutoCycle(wpStation.Name, "LS never set bFreigabe2=True after direction acknowledgement");
                    return;
                }

                if (!await ReleaseAutoWpStationAsync(wpStation, server))
                {
                    return;
                }

                if (string.IsNullOrWhiteSpace(LastReleasedWpTag) ||
                    string.Equals(LastReleasedWpTag, releasedTagBeforeCycle, StringComparison.OrdinalIgnoreCase))
                {
                    AbortAutoCycle(wpStation.Name, "no fresh WP tag was released; downstream stations were not triggered");
                    return;
                }

                string cycleTag = LastReleasedWpTag;
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {wpStation.Name} -> nominal TAG={cycleTag} released toward TSF");

                if (!await RunTsTransferAsync(route.Tsf, server, null, "TSF to SM"))
                {
                    return;
                }

                // Henry: MODIFIED 2026-08-27 - require the previous LS release to be cleared
                // before injecting the next SM carrier. Otherwise a stale bFreigabe=True makes
                // the simulator send '+' before SM_Routine has armed its RS232 receive wait.
                if (!await WaitForStationBoolAsync(route.Sm, "bFreigabe", false, 10000))
                {
                    AbortAutoCycle(route.Sm.Name, "stale bFreigabe=True from the previous SM cycle");
                    return;
                }

                HandleStationAction(route.Sm, 'T', server);
                if (!await WaitForStationBoolAsync(route.Sm, "bFreigabe", true, 20000))
                {
                    AbortAutoCycle(route.Sm.Name, "LS did not release the SM cycle with bFreigabe=True");
                    return;
                }

                // Henry: MODIFIED 2026-08-27 - bFreigabe and the RS232 receive wait are armed a
                // few milliseconds apart inside PaVis. Model the physical SEHO reaction time so
                // its one-shot '+' cannot arrive inside that small window and be discarded.
                await Task.Delay(300);

                // Henry: MODIFIED 2026-08-25 - simulate the final SEHO protocol, not the old
                // 1/2/3 handshake. '+' starts the machine; the LS must answer with the exact
                // STX+programme+'-'+current TagId+ETX frame before this route may reach AOI.
                int smTransportIndex = GetTransportIndexForStation(route.Sm);
                string smStartDetails = "serial host not initialized";
                if (SmSerial is null || !SmSerial.TryBeginModernCycle(smTransportIndex, out smStartDetails))
                {
                    AbortAutoCycle(route.Sm.Name, $"SEHO START '+' failed: {smStartDetails}");
                    return;
                }
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {route.Sm.Name} -> SEHO modern START: {smStartDetails}");

                var smPayloadResult = await SmSerial.WaitForModernPayloadAsync(smTransportIndex, 20000);
                WriteDiagnostics($"SM modern payload {route.Sm.Name} success={smPayloadResult.Success} details={smPayloadResult.Message}");
                if (!smPayloadResult.Success)
                {
                    AbortAutoCycle(route.Sm.Name, $"invalid/missing SEHO PRG_TAG response: {smPayloadResult.Message}");
                    return;
                }
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {route.Sm.Name} -> SEHO payload validated: {smPayloadResult.Message}");

                // Henry: The physical RFID simulator uses its own token, while PaVis sends the
                // MariaDB TAG_ID to SEHO. The XML result must reference the latter or LS cannot
                // correlate it with the pending production carrier.
                string sehoTagId = smPayloadResult.TagId;
                WriteDiagnostics(
                    $"SM identity mapping {route.Sm.Name} rawRfid={cycleTag} resolvedTagId={sehoTagId} program={smPayloadResult.Program}");

                // Henry: MODIFIED 2026-08-26 - PRG_TAG releases the physical SM route. BDE/XML
                // remains asynchronous traceability and must not prevent this test from reaching AOI.
                var bdeResult = await SehoBdeSimulationClient
                    .CreateResultAsync(SimulationConfig.SehoBdeSimulation, sehoTagId)
                    .ConfigureAwait(false);
                WriteDiagnostics($"SM BDE bridge {route.Sm.Name} success={bdeResult.Success} details={bdeResult.Detail}");
                if (!bdeResult.Success)
                {
                    Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {route.Sm.Name} -> WARNING: SEHO BDE/XML not created; route continues to AOI: {bdeResult.Detail}");
                }
                else
                {
                    Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {route.Sm.Name} -> SEHO BDE/XML requested: {bdeResult.Detail}");
                }

                // Henry: MODIFIED 2026-08-26 - allow normal XML pickup briefly, but do not make
                // the simulated transport depend on it. AOI now checks the accepted SMfin gate.
                await Task.Delay(bdeResult.Success ? 2500 : 500);

                HandleStationAction(route.Sm, '0', server);
                await Task.Delay(1500);

                if (isAoiTestMode)
                {
                    // Henry: Latch the confirmed SPS test bit before the AOI entry trigger.
                    SetFieldValue(GetMutableStationData(route.Aoi), "bAOI_TestModeAktiv", true);
                    ApplyStationChanges(route.Aoi, server);
                }

                HandleStationAction(route.Aoi, 'T', server);
                if (!await WaitForStationBoolAsync(route.Aoi, "bFreigabe", true, 25000))
                {
                    AbortAutoCycle(route.Aoi.Name, "LS did not release the AOI entry with bFreigabe=True");
                    return;
                }

                // Henry: Janitza THT no longer receives bEinlaufAOI/bTriggerP/bSensorP
                // from SPS. F1 must exercise the real BOARD_REQUEST transport instead
                // of silently testing the obsolete intermediate-position helper.
                // Henry: Capture the durable AOI-result sequence before BOARD_REQUEST. LastEvent
                // is only display text and can be overwritten by the camera ALIVE heartbeat.
                long aoiResultSequenceBeforeRequest = GetAoiResultSequence(runtime, route.Aoi.Name);
                var boardRequest = await runtime.AptoolCamera
                    .SendBoardRequestAsync(route.Aoi.Name)
                    .ConfigureAwait(false);
                if (!boardRequest.Success)
                {
                    AbortAutoCycle(route.Aoi.Name, $"BOARD_REQUEST failed: {boardRequest.Detail}");
                    return;
                }
                Console.WriteLine(
                    $"[{DateTime.Now:HH:mm:ss}] {route.Aoi.Name} -> F1 BOARD_REQUEST sent");

                if (!await WaitForAoiResponseSentAsync(runtime, route.Aoi.Name,
                        aoiResultSequenceBeforeRequest, 30000))
                {
                    AbortAutoCycle(route.Aoi.Name, "simulated Göpel result was not sent within 30 seconds");
                    return;
                }

                // Henry: APtool forwards the camera result asynchronously to LS and exposes no
                // dedicated completion acknowledgement. This short settling window follows the
                // confirmed camera response; it does not replace any SPS handshake.
                await Task.Delay(2500);

                HandleStationAction(route.Aoi, '0', server);
                // Henry: MODIFIED 2026-08-27 - a camera response being sent does not prove that
                // LS accepted it. Wait for the AOI routine to return to its ready state after the
                // physical sensor clears; otherwise an invalid response could inject a phantom
                // carrier into M_TSB while AOI is still waiting for corrected GÖPEL data.
                if (!await WaitForAoiCycleAcceptedAsync(route.Aoi, 30000))
                {
                    AbortAutoCycle(route.Aoi.Name,
                        "LS did not accept/finish the AOI result; M_TSB was not triggered");
                    return;
                }

                await Task.Delay(750);

                bool routesToIvp = usesIvpRepair || isAoiTestMode;
                if (routesToIvp)
                {
                    // Henry: M_TSB intentionally waits for physical IVP readiness before it
                    // publishes direction 2. Announce readiness before starting that transfer.
                    SetFieldValue(GetMutableStationData(route.Ivp), "bBufferReady", true);
                    ApplyStationChanges(route.Ivp, server);
                }

                ushort expectedMiddleDirection = routesToIvp ? (ushort)2 : (ushort)1;
                string middleStage = routesToIvp
                    ? (isAoiTestMode ? "AOI TestMode to IVP" : "AOI NOK to IVP")
                    : (bypassesIvp ? "AOI NOK bypasses IVP AP mode" : "AOI OK to AP conveyor");
                if (!await RunTsTransferAsync(route.MiddleTsb, server, expectedMiddleDirection, middleStage))
                {
                    return;
                }

                if (isAoiTestMode)
                {
                    SetFieldValue(GetMutableStationData(route.Ivp), "bBufferReady", false);
                    ApplyStationChanges(route.Ivp, server);
                    HandleStationAction(route.Ivp, 'T', server);
                    if (!await WaitForStationBoolAsync(route.Ivp, "bFreigabe", true, 30000))
                    {
                        AbortAutoCycle(route.Ivp.Name,
                            "AOI TestMode frame was not accepted for local removal");
                        return;
                    }

                    await Task.Delay(1500);
                    HandleStationAction(route.Ivp, '0', server);
                    await Task.Delay(2500);
                    AutoCycleLastResult = true;
                    Console.WriteLine(
                        $"[{DateTime.Now:HH:mm:ss}] {route.Ivp.Name} -> F1 cycle completed: " +
                        $"AOI TestMode frame removed and TAG deletion requested | TAG={cycleTag}");
                    return;
                }

                if (usesIvpRepair)
                {
                    SetFieldValue(GetMutableStationData(route.Ivp), "bBufferReady", false);
                    ApplyStationChanges(route.Ivp, server);
                    HandleStationAction(route.Ivp, 'T', server);

                    if (!await WaitForIvpRepairPendingAsync(runtime, route.Ivp.Name, 30000))
                    {
                        AbortAutoCycle(route.Ivp.Name,
                            "IVP did not receive/store the Göpel Command 3 Verify request");
                        return;
                    }

                    var repairResult = await runtime.AptoolCamera
                        .CompleteIvpRepairAsync(route.Ivp.Name)
                        .ConfigureAwait(false);
                    if (!repairResult.Success)
                    {
                        AbortAutoCycle(route.Ivp.Name,
                            $"simulated IVP repair completion failed: {repairResult.Detail}");
                        return;
                    }

                    if (!await RunIvpExitAsync(route.Ivp, server))
                    {
                        return;
                    }

                    // Henry: The same physical M_TSB receives the repaired carrier again.
                    // IVPused=True must now override a remaining AOI NOK and select AP return.
                    if (!await RunTsTransferAsync(route.MiddleTsb, server, 1,
                            "IVP return to AP conveyor"))
                    {
                        return;
                    }
                }

                // Henry: The origin WP must explicitly announce that its return buffer can
                // receive the carrier. Without this SPS input, LS correctly routes the frame
                // onward to the next AP instead of selecting the direct WP entry.
                SetFieldValue(GetMutableStationData(route.Wp), "bBufferReady", true);
                ApplyStationChanges(route.Wp, server);
                WriteDiagnostics($"F1 return target ready station={route.Wp.Name} bBufferReady=True tag={cycleTag}");
                await Task.Delay(750);

                if (!await RunTsTransferAsync(route.ReturnTsb, server, 1, "return conveyor into origin WP"))
                {
                    return;
                }

                SetFieldValue(GetMutableStationData(route.Wp), "bBufferReady", false);
                ApplyStationChanges(route.Wp, server);
                HandleStationAction(route.Wp, 'T', server);
                // Henry: AOI-NOK returns deliberately require a real APtool operator
                // confirmation. Give the user time to inspect and confirm the styled dialog.
                int wpReturnTimeoutMs = expectsAoiNok ? 120000 : 30000;
                if (!await WaitForStationBoolAsync(route.Wp, "bFreigabe", true, wpReturnTimeoutMs))
                {
                    AbortAutoCycle(route.Wp.Name,
                        $"WP return did not reach READY_REMOVE/bFreigabe=True within {wpReturnTimeoutMs / 1000} seconds");
                    return;
                }

                Console.WriteLine(
                    $"[{DateTime.Now:HH:mm:ss}] {route.Wp.Name} -> return save complete; simulate physical removal TAG={cycleTag}");
                HandleStationAction(route.Wp, '0', server);
                await Task.Delay(2500);

                Console.WriteLine(
                    $"[{DateTime.Now:HH:mm:ss}] {route.Wp.Name} -> F1 nominal cycle completed: " +
                    $"scenario={scenario} -> origin WP return | TAG={cycleTag}");
                AutoCycleLastResult = true;
            }
            finally
            {
                // Henry: An aborted macro must never leave a simulated RFID or SPS input at
                // several stations. Clear only simulator-owned inputs; LS outputs such as
                // bFreigabe and iRichtung remain under LS control.
                CleanupAutoNominalCycleInputs(route, server);
                if (AutoCycleLastResult is null)
                {
                    AutoCycleLastResult = false;
                    AutoCycleLastError = "cycle ended without a completion confirmation";
                }
                AutoNominalCycleRunning = false;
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

        private static async Task<bool> WaitForWpDirectionReadyAsync(StationNodes wpStation, int timeoutMs)
        {
            var until = DateTime.UtcNow.AddMilliseconds(timeoutMs);
            while (DateTime.UtcNow < until)
            {
                if (GetLiveDirection(wpStation) > 0)
                {
                    return true;
                }

                await Task.Delay(500);
            }

            return GetLiveDirection(wpStation) > 0;
        }

        // Henry: Direction availability is not the final conveyor release. Wait for the
        // explicit LS bFreigabe2 output after iRichtungOK before removing the WP carrier.
        private static async Task<bool> WaitForWpFinalReleaseAsync(StationNodes wpStation, int timeoutMs)
        {
            var until = DateTime.UtcNow.AddMilliseconds(timeoutMs);
            while (DateTime.UtcNow < until)
            {
                if (GetFieldValue(GetStationNodeData(wpStation), "bFreigabe2", false))
                {
                    return true;
                }

                await Task.Delay(250);
            }

            return GetFieldValue(GetStationNodeData(wpStation), "bFreigabe2", false);
        }

        // Henry: F1 must simulate only the physical WP departure after the direction ACK.
        // The generic key-0 reset also clears LS-owned release/direction outputs too early,
        // which makes LS use its sensor fallback and lets TSF receive the carrier before the
        // APtool WP page has returned to its idle state.
        private static async Task<bool> ReleaseAutoWpStationAsync(StationNodes wpStation,
                                                                  OpcServer server)
        {
            // Keep iRichtungOK visible long enough for the asynchronous WP routine to read it.
            await Task.Delay(1500);

            var data = GetMutableStationData(wpStation);
            if (!GetFieldValue(GetStationNodeData(wpStation), "bFreigabe2", false))
            {
                AbortAutoCycle(wpStation.Name,
                    "WP release disappeared before the simulated carrier departure");
                return false;
            }

            SetLastReleasedWpTag(wpStation);
            Runtime?.Wpt.ClearStart2Ready(wpStation.Name);
            Runtime?.AptoolCamera.ClearStart2Ready(wpStation.Name);
            SetFieldValue(data, "bSensor2", false);
            SetFieldValue(data, "bTrigger2", false);
            SetFieldValue(data, "bTrigger3", false);
            ApplyStationChanges(wpStation, server);
            ClearStationRfidReader(wpStation);
            WriteDiagnostics(
                $"F1 WP physical departure station={wpStation.Name} bSensor2=False tag={LastReleasedWpTag}");
            ActiveWpCycleTags.Remove(wpStation.Name);

            var until = DateTime.UtcNow.AddSeconds(12);
            while (DateTime.UtcNow < until)
            {
                var liveData = GetStationNodeData(wpStation);
                if (!GetFieldValue(liveData, "bSensor2", true) &&
                    !GetFieldValue(liveData, "bFreigabe2", true) &&
                    GetFieldValue(liveData, "iRichtung", (ushort)1) == 0 &&
                    GetFieldValue(liveData, "iRichtungOK", (ushort)1) == 0)
                {
                    // Leave a short UI settling window after the LS completed its own reset.
                    await Task.Delay(1000);
                    return true;
                }

                await Task.Delay(200);
            }

            AbortAutoCycle(wpStation.Name,
                "LS did not clear bFreigabe2/iRichtung after the WP carrier left bSensor2");
            return false;
        }

        // Henry: Use one generic OPC wait for automatic steps. A timeout aborts the macro at
        // the current station instead of blindly injecting the next physical carrier event.
        private static async Task<bool> WaitForStationBoolAsync(StationNodes station,
                                                                string fieldName,
                                                                bool expectedValue,
                                                                int timeoutMs)
        {
            var until = DateTime.UtcNow.AddMilliseconds(timeoutMs);
            while (DateTime.UtcNow < until)
            {
                if (GetFieldValue(GetStationNodeData(station), fieldName, !expectedValue) == expectedValue)
                {
                    return true;
                }

                await Task.Delay(250);
            }

            return GetFieldValue(GetStationNodeData(station), fieldName, !expectedValue) == expectedValue;
        }

        // Henry: A TS transfer is complete only after LS has observed iRichtungOK, the simulated
        // carrier has left bSensor, and LS has cleared its release/direction outputs.
        private static async Task<bool> WaitForTsResetAsync(StationNodes station, int timeoutMs)
        {
            var until = DateTime.UtcNow.AddMilliseconds(timeoutMs);
            while (DateTime.UtcNow < until)
            {
                var data = GetStationNodeData(station);
                if (!GetFieldValue(data, "bSensor", true) &&
                    !GetFieldValue(data, "bFreigabe", true) &&
                    GetFieldValue(data, "iRichtung", (ushort)1) == 0 &&
                    GetFieldValue(data, "iRichtungOK", (ushort)1) == 0)
                {
                    return true;
                }

                await Task.Delay(200);
            }

            var finalData = GetStationNodeData(station);
            return !GetFieldValue(finalData, "bSensor", true) &&
                   !GetFieldValue(finalData, "bFreigabe", true) &&
                   GetFieldValue(finalData, "iRichtung", (ushort)1) == 0 &&
                   GetFieldValue(finalData, "iRichtungOK", (ushort)1) == 0;
        }

        // Henry: Simulate only the physical TS departure. Do not use the generic key-0 reset
        // here because it also overwrites LS-owned outputs before LS can evaluate the ACK.
        private static async Task<bool> ReleaseAutoTsStationAsync(StationNodes station,
                                                                  OpcServer server,
                                                                  string stage)
        {
            await Task.Delay(1500);
            var sensorData = GetMutableStationData(station);
            SetFieldValue(sensorData, "bTrigger", false);
            SetFieldValue(sensorData, "bSensor", false);
            ApplyStationChanges(station, server);
            ClearStationRfidReader(station);
            WriteDiagnostics($"F1 TS physical departure station={station.Name} stage={stage} bSensor=False");

            if (await WaitForTsResetAsync(station, 12000))
            {
                await Task.Delay(750);
                return true;
            }

            AbortAutoCycle(station.Name,
                $"{stage}: LS did not clear bFreigabe/iRichtung after bSensor=False");
            return false;
        }

        // Henry: Every TS in the nominal macro uses the real direction acknowledgement and
        // bFreigabe handshake. expectedDirection is null only at TSF, where the selected SM
        // can legitimately require either the direct or cross-conveyor route.
        private static async Task<bool> RunTsTransferAsync(StationNodes station,
                                                           OpcServer server,
                                                           ushort? expectedDirection,
                                                           string stage)
        {
            HandleStationAction(station, 'T', server);
            if (!await WaitForWpDirectionReadyAsync(station, 20000))
            {
                AbortAutoCycle(station.Name, $"{stage}: LS did not provide iRichtung");
                return false;
            }

            ushort actualDirection = GetLiveDirection(station);
            if (expectedDirection.HasValue && actualDirection != expectedDirection.Value)
            {
                AbortAutoCycle(station.Name,
                    $"{stage}: expected iRichtung={expectedDirection.Value}, received {actualDirection}. " +
                    "Check AOI result, routing data and IVP stress helpers.");
                return false;
            }

            // Henry: LS publishes bFreigabe before waiting for the SPS direction ACK. Waiting
            // here prevents F1 from mistaking a release left over from another station phase.
            if (!await WaitForStationBoolAsync(station, "bFreigabe", true, 15000))
            {
                AbortAutoCycle(station.Name, $"{stage}: LS did not set bFreigabe=True before iRichtungOK");
                return false;
            }

            HandleStationAction(station, 'I', server);
            if (GetFieldValue(GetStationNodeData(station), "iRichtungOK", (ushort)0) != actualDirection)
            {
                AbortAutoCycle(station.Name,
                    $"{stage}: simulator could not latch iRichtungOK={actualDirection}");
                return false;
            }

            Console.WriteLine(
                $"[{DateTime.Now:HH:mm:ss}] {station.Name} -> F1 {stage} released iRichtung={actualDirection}");
            return await ReleaseAutoTsStationAsync(station, server, stage);
        }

        private static async Task<bool> WaitForIvpRepairPendingAsync(SimulationRuntime runtime,
                                                                     string stationName,
                                                                     int timeoutMs)
        {
            // Henry: Command 3 only opens the Verify dataset. Do not simulate the worker's
            // Command 1 confirmation until the IVP camera bridge has stored that request.
            var until = DateTime.UtcNow.AddMilliseconds(timeoutMs);
            while (DateTime.UtcNow < until)
            {
                var snapshot = runtime.AptoolCamera.GetSnapshots()
                    .FirstOrDefault(x => x.StationName.Equals(stationName, StringComparison.OrdinalIgnoreCase));
                if (snapshot?.IvpRepairPending == true)
                {
                    return true;
                }

                await Task.Delay(250);
            }

            return false;
        }

        private static async Task<bool> RunIvpExitAsync(StationNodes station, OpcServer server)
        {
            // Henry: A valid Command 1 is saved asynchronously by LS. Keep bSensor2 present and
            // repeat the physical button pulse until IVP reaches WAIT_EXIT and sets bFreigabe2.
            await Task.Delay(1500);
            var exitData = GetMutableStationData(station);
            SetFieldValue(exitData, "bSensor2", true);
            ApplyStationChanges(station, server);

            var until = DateTime.UtcNow.AddSeconds(35);
            while (DateTime.UtcNow < until)
            {
                var liveData = GetStationNodeData(station);
                if (GetFieldValue(liveData, "bFreigabe2", false) && GetLiveDirection(station) > 0)
                {
                    break;
                }

                SetFieldValue(GetMutableStationData(station), "bTrigger2", true);
                ApplyStationChanges(station, server);
                await Task.Delay(600);
                SetFieldValue(GetMutableStationData(station), "bTrigger2", false);
                ApplyStationChanges(station, server);
                await Task.Delay(900);
            }

            ushort direction = GetLiveDirection(station);
            if (!GetFieldValue(GetStationNodeData(station), "bFreigabe2", false) || direction == 0)
            {
                AbortAutoCycle(station.Name,
                    "IVP did not reach WAIT_EXIT/bFreigabe2 after the simulated Command 1 result");
                return false;
            }

            SetFieldValue(GetMutableStationData(station), "iRichtungOK", direction);
            ApplyStationChanges(station, server);
            await Task.Delay(1500);

            var departureData = GetMutableStationData(station);
            SetFieldValue(departureData, "bTrigger2", false);
            SetFieldValue(departureData, "bSensor2", false);
            SetFieldValue(departureData, "bSensor", false);
            ApplyStationChanges(station, server);
            ClearStationRfidReader(station);
            WriteDiagnostics(
                $"F1 IVP physical departure station={station.Name} direction={direction} bSensor2=False");

            var resetUntil = DateTime.UtcNow.AddSeconds(15);
            while (DateTime.UtcNow < resetUntil)
            {
                var liveData = GetStationNodeData(station);
                if (!GetFieldValue(liveData, "bFreigabe2", true) &&
                    GetFieldValue(liveData, "iRichtung", (ushort)1) == 0 &&
                    GetFieldValue(liveData, "iRichtungOK", (ushort)1) == 0)
                {
                    await Task.Delay(1000);
                    return true;
                }

                await Task.Delay(200);
            }

            AbortAutoCycle(station.Name,
                "LS did not reset the IVP exit outputs after bSensor2=False");
            return false;
        }

        // Henry: Keep F1 cleanup idempotent so success and every early return leave no ghost
        // carrier. This touches only SPS inputs generated by the simulator and RFID antennas.
        private static void CleanupAutoNominalCycleInputs(AutoCycleRoute? route, OpcServer server)
        {
            if (route is null) return;

            var stations = new[] { route.Wp, route.Tsf, route.Sm, route.Aoi, route.MiddleTsb, route.ReturnTsb }
                .DistinctBy(x => x.Name, StringComparer.OrdinalIgnoreCase);
            foreach (var station in stations)
            {
                var data = GetMutableStationData(station);
                SetFieldValue(data, "bTrigger", false);
                SetFieldValue(data, "bSensor", false);
                if (station.Kind == StationKind.WP)
                {
                    SetFieldValue(data, "bTrigger2", false);
                    SetFieldValue(data, "bTrigger3", false);
                    SetFieldValue(data, "bSensor2", false);
                    SetFieldValue(data, "bBufferReady", false);
                }
                if (IsAoiStation(station))
                {
                    SetFieldValue(data, "bTriggerP", false);
                    SetFieldValue(data, "bSensorP", false);
                    SetFieldValue(data, "bEinlaufAOI", false);
                    SetFieldValue(data, "bAOI_TestModeAktiv", false);
                }
                if (IsIvpStation(station))
                {
                    // Henry: Automatic scenario inputs must never leak into the next manual
                    // IVP test after success or an early abort.
                    SetFieldValue(data, "bTrigger2", false);
                    SetFieldValue(data, "bSensor2", false);
                    SetFieldValue(data, "bBufferReady", false);
                    SetFieldValue(data, "bAPModeEin", false);
                }
                ApplyStationChanges(station, server);
                ClearStationRfidReader(station);
            }
            WriteDiagnostics("F1 cleanup completed: simulator inputs and route RFID slots cleared");
        }

        // Henry: BOARD_REQUEST only proves that the telegram was sent. Wait for the durable
        // per-station AOI result sequence, not LastEvent which ALIVE may overwrite at any time.
        private static long GetAoiResultSequence(SimulationRuntime runtime, string stationName)
            => runtime.AptoolCamera.GetSnapshots()
                .FirstOrDefault(x => x.StationName.Equals(stationName, StringComparison.OrdinalIgnoreCase))
                ?.AoiResultSequence ?? 0;

        private static async Task<bool> WaitForAoiResponseSentAsync(SimulationRuntime runtime,
                                                                    string stationName,
                                                                    long previousSequence,
                                                                    int timeoutMs)
        {
            var until = DateTime.UtcNow.AddMilliseconds(timeoutMs);
            while (DateTime.UtcNow < until)
            {
                var snapshot = runtime.AptoolCamera.GetSnapshots()
                    .FirstOrDefault(x => x.StationName.Equals(stationName, StringComparison.OrdinalIgnoreCase));
                if (snapshot is not null && snapshot.AoiResultSequence > previousSequence)
                {
                    Console.WriteLine(
                        $"[{DateTime.Now:HH:mm:ss}] {stationName} -> F1 simulated Göpel result sent " +
                        $"(AOI sequence {snapshot.AoiResultSequence}): {snapshot.LastEvent}");
                    return true;
                }

                await Task.Delay(250);
            }

            return false;
        }

        // Henry: AOI is complete only after LS has consumed the result, cleared its release and
        // returned ready without bFehler. This is deliberately stronger than "camera sent data".
        private static async Task<bool> WaitForAoiCycleAcceptedAsync(StationNodes station,
                                                                     int timeoutMs)
        {
            var until = DateTime.UtcNow.AddMilliseconds(timeoutMs);
            while (DateTime.UtcNow < until)
            {
                var data = GetStationNodeData(station);
                if (!GetFieldValue(data, "bSensor", true) &&
                    !GetFieldValue(data, "bFreigabe", true) &&
                    GetFieldValue(data, "bBereit", false) &&
                    !GetFieldValue(data, "bFehler", true))
                {
                    WriteDiagnostics($"F1 AOI cycle accepted station={station.Name} bSensor=False bFreigabe=False bBereit=True bFehler=False");
                    return true;
                }

                await Task.Delay(250);
            }

            var finalData = GetStationNodeData(station);
            WriteDiagnostics(
                $"F1 AOI acceptance timeout station={station.Name} " +
                $"bSensor={GetFieldValue(finalData, "bSensor", false)} " +
                $"bFreigabe={GetFieldValue(finalData, "bFreigabe", false)} " +
                $"bBereit={GetFieldValue(finalData, "bBereit", false)} " +
                $"bFehler={GetFieldValue(finalData, "bFehler", false)}");
            return false;
        }

        private static void AbortAutoCycle(string stationName, string reason)
        {
            // Henry: ADDED 2026-09-01 — the continuous scheduler records an abort only after
            // the existing F1 engine declares one; it never invents a successful cycle.
            AutoCycleLastResult = false;
            AutoCycleLastError = reason;
            Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {stationName} -> F1 nominal cycle aborted: {reason}");
            WriteDiagnostics($"F1 nominal cycle aborted station={stationName} reason={reason}");
        }

        // Henry: ADDED 2026-09-01 — starts, pauses and stops only the scheduler. Ctrl+O never
        // interrupts a carrier already in F1; that carrier keeps its normal LS handshakes.
        private static void StartOrPauseProductionSimulation(JanitzaNodeManager manager, OpcServer server,
                                                              SimulationRuntime runtime)
        {
            var config = SimulationConfig.ProductionSimulation;
            if (!config.Enabled)
            {
                Console.WriteLine("Production simulation rejected: set ProductionSimulation Enabled=\"true\" in Base.xml and restart TestServer.");
                return;
            }
            if (!SimulationConfig.ProfileRun.Equals("local", StringComparison.OrdinalIgnoreCase) || !SimulationConfig.SimulateOpcSps)
            {
                Console.WriteLine("Production simulation rejected: it is allowed only with ProfileRun=local and simulated OPC SPS.");
                return;
            }
            if (config.Routes.All(route => !route.Enabled) || config.Scenarios.Count == 0)
            {
                Console.WriteLine("Production simulation rejected: configure at least one enabled Route and one weighted Scenario.");
                return;
            }
            if (ProductionSimulationTask is { IsCompleted: false })
            {
                ProductionSimulationPaused = !ProductionSimulationPaused;
                Console.WriteLine(ProductionSimulationPaused
                    ? "Production simulation paused after the current cycle. Press Ctrl+P to resume."
                    : "Production simulation resumed.");
                return;
            }
            if (AutoNominalCycleRunning)
            {
                Console.WriteLine("Production simulation rejected: a manual F1 cycle is still running.");
                return;
            }

            ProductionSimulationPaused = false;
            ProductionSimulationStopRequested = false;
            ProductionSimulationOkCount = 0;
            ProductionSimulationNokCount = 0;
            ProductionSimulationTestModeCount = 0;
            ProductionSimulationAbortedCount = 0;
            ProductionSimulationTask = RunProductionSimulationAsync(manager, server, runtime, config);
            Console.WriteLine("Production simulation STARTING. Press Ctrl+P to pause/resume; Ctrl+O to stop after the current cycle.");
        }

        private static void RequestProductionSimulationStop()
        {
            if (ProductionSimulationTask is not { IsCompleted: false })
            {
                Console.WriteLine("Production simulation is not running.");
                return;
            }
            ProductionSimulationStopRequested = true;
            ProductionSimulationPaused = false;
            Console.WriteLine("Production simulation STOPPING after the current cycle.");
        }

        private static async Task RunProductionSimulationAsync(JanitzaNodeManager manager, OpcServer server,
                                                                SimulationRuntime runtime, ProductionSimulationConfig config)
        {
            var random = config.RandomSeed.HasValue ? new Random(config.RandomSeed.Value) : new Random();
            Console.WriteLine($"Production simulation waiting {config.StartDelaySeconds}s before first cycle.");
            if (!await WaitForProductionSimulationAsync(TimeSpan.FromSeconds(config.StartDelaySeconds))) return;

            long sequence = 0;
            try
            {
                while (!ProductionSimulationStopRequested)
                {
                    while (ProductionSimulationPaused && !ProductionSimulationStopRequested)
                    {
                        await Task.Delay(250);
                    }
                    if (ProductionSimulationStopRequested) break;

                    var enabledRoutes = config.Routes.Where(route => route.Enabled).ToArray();
                    var routeConfig = enabledRoutes[random.Next(enabledRoutes.Length)];
                    if (!TryResolveConfiguredAutoCycleRoute(routeConfig, manager, out var route, out var routeError))
                    {
                        ProductionSimulationPaused = true;
                        ProductionSimulationAbortedCount++;
                        Console.WriteLine($"Production simulation PAUSED: route {routeConfig.Name} is invalid: {routeError}");
                        WriteProductionSimulationRun(++sequence, routeConfig.Name, "", "", "ABORTED", 0, routeError);
                        continue;
                    }

                    var scenario = PickProductionScenario(config.Scenarios, random);
                    if (scenario is null)
                    {
                        ProductionSimulationPaused = true;
                        Console.WriteLine("Production simulation PAUSED: no configured scenario name maps to an F1 scenario.");
                        continue;
                    }

                    AutoCycleLastResult = null;
                    AutoCycleLastError = "";
                    var startedUtc = DateTime.UtcNow;
                    Console.WriteLine($"Production simulation cycle {sequence + 1}: route={routeConfig.Name} scenario={scenario.Value}");
                    await RunAutoNominalCycleAsync(route!.Wp, manager, server, runtime, scenario.Value, route);
                    var durationMs = (long)(DateTime.UtcNow - startedUtc).TotalMilliseconds;
                    string result = AutoCycleLastResult == true ? "COMPLETED" : "ABORTED";
                    string tag = LastReleasedWpTag ?? "";
                    if (AutoCycleLastResult == true)
                    {
                        if (scenario == AutoCycleScenario.AoiTestMode) ProductionSimulationTestModeCount++;
                        else if (scenario == AutoCycleScenario.AoiNokIvpNok) ProductionSimulationNokCount++;
                        else ProductionSimulationOkCount++;
                    }
                    else
                    {
                        ProductionSimulationAbortedCount++;
                        ProductionSimulationPaused = true;
                        Console.WriteLine($"Production simulation PAUSED after cycle failure: {AutoCycleLastError}");
                    }
                    WriteProductionSimulationRun(++sequence, routeConfig.Name, tag, scenario.Value.ToString(), result,
                                                 durationMs, AutoCycleLastError);
                    Console.WriteLine($"Production simulation counts: OK={ProductionSimulationOkCount} NOK={ProductionSimulationNokCount} TestMode={ProductionSimulationTestModeCount} Aborted={ProductionSimulationAbortedCount}");

                    if (!AutoCycleLastResult.GetValueOrDefault() || ProductionSimulationStopRequested) continue;
                    int delay = random.Next(config.InterCycleDelayMinSeconds, config.InterCycleDelayMaxSeconds + 1);
                    if (!await WaitForProductionSimulationAsync(TimeSpan.FromSeconds(delay))) break;
                }
            }
            finally
            {
                Console.WriteLine("Production simulation STOPPED.");
            }
        }

        // Henry: pause and stop remain responsive even while the scheduler waits between frames.
        private static async Task<bool> WaitForProductionSimulationAsync(TimeSpan duration)
        {
            var until = DateTime.UtcNow.Add(duration);
            while (DateTime.UtcNow < until)
            {
                if (ProductionSimulationStopRequested) return false;
                if (ProductionSimulationPaused)
                {
                    await Task.Delay(250);
                    until = until.AddMilliseconds(250);
                    continue;
                }
                await Task.Delay(250);
            }
            return !ProductionSimulationStopRequested;
        }

        private static AutoCycleScenario? PickProductionScenario(IReadOnlyList<ProductionSimulationScenarioConfig> configured,
                                                                   Random random)
        {
            var options = configured.Select(config => new { Config = config, Scenario = ParseAutoCycleScenario(config.Name) })
                .Where(item => item.Scenario.HasValue && item.Config.Weight > 0).ToArray();
            int total = options.Sum(item => item.Config.Weight);
            if (total <= 0) return null;
            int selected = random.Next(total);
            foreach (var option in options)
            {
                selected -= option.Config.Weight;
                if (selected < 0) return option.Scenario;
            }
            return options[^1].Scenario;
        }

        private static AutoCycleScenario? ParseAutoCycleScenario(string name)
            => Enum.TryParse<AutoCycleScenario>(name, true, out var scenario) ? scenario : null;

        // Henry: ProductionSimulation routes are read as a whole so the test configuration can
        // choose exactly which SM/AOI/IVP line is active instead of relying on F1's name fallback.
        private static bool TryResolveConfiguredAutoCycleRoute(ProductionSimulationRouteConfig config,
                                                                JanitzaNodeManager manager, out AutoCycleRoute? route,
                                                                out string error)
        {
            route = null;
            error = "";
            if (!manager.Stations.TryGetValue(config.Wp, out var wp) || wp.Kind != StationKind.WP) { error = $"WP {config.Wp} missing or invalid"; return false; }
            if (!manager.Stations.TryGetValue(config.Tsf, out var tsf) || tsf.Kind != StationKind.TS) { error = $"TSF {config.Tsf} missing or invalid"; return false; }
            if (!manager.Stations.TryGetValue(config.Sm, out var sm) || !IsSmStation(sm)) { error = $"SM {config.Sm} missing or invalid"; return false; }
            if (!manager.Stations.TryGetValue(config.Aoi, out var aoi) || !IsAoiStation(aoi)) { error = $"AOI {config.Aoi} missing or invalid"; return false; }
            if (!manager.Stations.TryGetValue(config.MiddleTsb, out var mtsb) || mtsb.Kind != StationKind.TS) { error = $"MTSB {config.MiddleTsb} missing or invalid"; return false; }
            if (!manager.Stations.TryGetValue(config.Ivp, out var ivp) || !IsIvpStation(ivp)) { error = $"IVP {config.Ivp} missing or invalid"; return false; }
            if (!manager.Stations.TryGetValue(config.ReturnTsb, out var returnTsb) || returnTsb.Kind != StationKind.TS) { error = $"ReturnTSB {config.ReturnTsb} missing or invalid"; return false; }
            route = new AutoCycleRoute { Wp = wp, Tsf = tsf, Sm = sm, Aoi = aoi, MiddleTsb = mtsb, Ivp = ivp, ReturnTsb = returnTsb };
            return true;
        }

        // Henry: This is TestServer evidence only, never the LS Cockpit JSONL. It makes a
        // simulator run traceable without changing or polluting production data semantics.
        private static void WriteProductionSimulationRun(long sequence, string route, string tag, string scenario,
                                                         string result, long durationMs, string error)
        {
            try
            {
                string folder = Path.Combine(AppContext.BaseDirectory, "Logs", "ProductionSimulation");
                Directory.CreateDirectory(folder);
                string file = Path.Combine(folder, "runs.csv");
                if (!File.Exists(file)) File.AppendAllText(file, "utc,sequence,route,tag_id,scenario,result,duration_ms,error" + Environment.NewLine);
                string Clean(string value) => "\"" + (value ?? "").Replace("\"", "\"\"").Replace("\r", " ").Replace("\n", " ") + "\"";
                File.AppendAllText(file, string.Join(",", DateTime.UtcNow.ToString("O"), sequence.ToString(), Clean(route), Clean(tag), Clean(scenario), Clean(result), durationMs.ToString(), Clean(error)) + Environment.NewLine);
            }
            catch (Exception ex)
            {
                WriteDiagnostics("Production simulation run journal failed: " + ex.Message);
            }
        }

        // Henry: Resolve the entire physical route once at cycle start. The return TSB carries
        // the same numeric suffix as the origin WPL, for example WPL4 -> TSBM4 (AP1).
        private static bool TryResolveAutoCycleRoute(
            StationNodes wpStation,
            JanitzaNodeManager manager,
            out AutoCycleRoute? route,
            out string rejectReason)
        {
            route = null;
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
            var middleTsbName = branchPrefix == "T1" ? "T1L1M_TSBM1" : "T2L1M_TSBM1";
            var ivpName = branchPrefix == "T1" ? "T1L1M_IVPM1" : "T2L1M_IVPM1";
            var returnTsbName = wpStation.Name.Replace("_WPL", "_TSBM", StringComparison.OrdinalIgnoreCase);

            if (!manager.Stations.TryGetValue(tsName, out var tsStation))
            {
                rejectReason = $"TS station {tsName} not found";
                return false;
            }

            if (!manager.Stations.TryGetValue(smName, out var smStation))
            {
                rejectReason = $"SM station {smName} not found";
                return false;
            }

            if (!manager.Stations.TryGetValue(aoiName, out var aoiStation))
            {
                rejectReason = $"AOI station {aoiName} not found";
                return false;
            }

            if (!manager.Stations.TryGetValue(middleTsbName, out var middleTsbStation))
            {
                rejectReason = $"middle TSB station {middleTsbName} not found";
                return false;
            }

            if (!manager.Stations.TryGetValue(ivpName, out var ivpStation))
            {
                rejectReason = $"IVP station {ivpName} not found";
                return false;
            }

            if (!manager.Stations.TryGetValue(returnTsbName, out var returnTsbStation))
            {
                rejectReason = $"return TSB station {returnTsbName} not found";
                return false;
            }

            route = new AutoCycleRoute
            {
                Wp = wpStation,
                Tsf = tsStation,
                Sm = smStation,
                Aoi = aoiStation,
                MiddleTsb = middleTsbStation,
                Ivp = ivpStation,
                ReturnTsb = returnTsbStation
            };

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

        // Henry: ADDED 2026-09-01 — publish both the structured DeviceStatus field and its
        // direct scalar OPC node, matching the two access patterns used by PaVis.
        private static void SetFeierabendTrigger(JanitzaNodeManager manager, OpcServer server, bool value)
        {
            var deviceStatus = (OpcDataObject)manager.DeviceStatusNode.Value;
            SetFieldValue(deviceStatus, "bFeierabendTrigger", value);
            manager.DeviceStatusNode.ApplyChanges(server.SystemContext);
            manager.FeierabendTriggerNode.Value = value;
            manager.FeierabendTriggerNode.ApplyChanges(server.SystemContext);
        }

        // Henry: ADDED 2026-09-01 — the remote occupancy drain is armed before the SPS trigger
        // so LS always sees non-zero Welle/Fluxer counters at the start of a controlled test.
        private static async Task StartFeierabendTestAsync(JanitzaNodeManager manager, OpcServer server)
        {
            var simulation = SimulationConfig.FeierabendSimulation;
            if (simulation.Active)
            {
                var result = await SehoBdeSimulationClient
                    .StartFeierabendDrainAsync(SimulationConfig.SehoBdeSimulation, simulation)
                    .ConfigureAwait(false);
                if (!result.Success)
                {
                    Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Feierabend test rejected: TestServerSEHO counter drain was not armed: {result.Detail}");
                    return;
                }
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Feierabend counter drain armed: {result.Detail}");
            }
            SetFeierabendTrigger(manager, server, true);
            Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] DeviceStatus.bFeierabendTrigger -> True (SPS request)");
        }

        // Henry: ADDED 2026-09-01 — this represents only the SPS reset after it accepted the
        // LS release. The simulator never writes Freigabe=True; that remains LS ownership.
        private static void SetFeierabendFreigabe(JanitzaNodeManager manager, OpcServer server, bool value)
        {
            var deviceStatus = (OpcDataObject)manager.DeviceStatusNode.Value;
            SetFieldValue(deviceStatus, "bFeierabendFreigabe", value);
            manager.DeviceStatusNode.ApplyChanges(server.SystemContext);
            manager.FeierabendFreigabeNode.Value = value;
            manager.FeierabendFreigabeNode.ApplyChanges(server.SystemContext);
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

        // Henry: MODIFIED 2026-08-25 - one reusable modern SM action for manual tests.
        // It sends '+' and reports whether the LS returned the expected PRG_TAG frame.
        private static async Task HandleSmModernCycleAsync(StationNodes station)
        {
            int transportIndex = GetTransportIndexForStation(station);
            string details = "serial host not initialized";

            if (SmSerial is null || !SmSerial.TryBeginModernCycle(transportIndex, out details))
            {
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {station.Name} -> SEHO modern START rejected: {details}");
                return;
            }

            Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {station.Name} -> SEHO modern START: {details}");
            var result = await SmSerial.WaitForModernPayloadAsync(transportIndex, 20000);
            WriteDiagnostics($"SM modern manual payload {station.Name} success={result.Success} details={result.Message}");
            Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {station.Name} -> SEHO modern payload {(result.Success ? "valid" : "failed")}: {result.Message}");
        }

        // Henry: ADDED 2026-08-06 — present direct SEHO test transitions in both the console and
        // sim_diagnostics.log, making the physical RS232 exchange reusable as LS test evidence.
        private static void HandleSehoRs232DirectTest(bool restart)
        {
            if (SehoRs232DirectTest is null)
            {
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] SEHO RS232 direct test unavailable: configure <SehoRs232DirectTest> in Base.xml.");
                WriteDiagnostics("SEHO RS232 direct test rejected: missing Base.xml configuration");
                return;
            }

            bool accepted = restart
                ? SehoRs232DirectTest.Restart(out string message)
                : SehoRs232DirectTest.Start(out message);
            Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] SEHO RS232 direct test {(accepted ? "active" : "failed")}: {message}");
            WriteDiagnostics($"SEHO RS232 direct test {(restart ? "restart" : "start")} accepted={accepted} details={message}");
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

                    // Henry: A WP return is physically different from Start1/Start2. Reuse the
                    // last carrier released by a WP and inject bSensor+bTrigger on the entry side,
                    // so the Janitza return finalization can be tested without manual OPC edits.
                    if (station.Kind == StationKind.WP)
                    {
                        if (!TryApplyLastReleasedTagToStationReader(station, out var wpReturnRejectReason))
                        {
                            Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {station.Name} -> WP return rejected: {wpReturnRejectReason}");
                            break;
                        }

                        var wpReturnData = GetMutableStationData(station);
                        SetFieldValue(wpReturnData, "bSensor", true);
                        SetFieldValue(wpReturnData, "bTrigger", true);
                        ApplyStationChanges(station, server);
                        PrintWpState(station, $"return from tag {LastReleasedWpTag} -> bSensor=True, bTrigger=True");
                        // Henry: Keep the simulated WP-return trigger latched until LS consumes it.
                        // A fixed 1.5 s pulse was occasionally missed while the legacy WP loop was
                        // between polls, causing a false F1 timeout although the frame was present.
                        _ = ResetWpReturnTriggerAfterLsAckAsync(station, server);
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
                    // Henry: Only the LS release bit proves that a WP cycle completed. A visible
                    // direction or its acknowledgement alone must never cache the carrier for TS.
                    var wpReleaseCompleted =
                        station.Kind == StationKind.WP &&
                        GetFieldValue(GetStationNodeData(station), "bFreigabe2", false);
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
                        // Henry: Removing a WP carrier must clear the physical RFID simulation too.
                        // Deleting only ActiveWpCycleTags left the same TAG readable at WP and TSF.
                        ClearStationRfidReader(station);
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

                    if (keyChar == 'G')
                    {
                        _ = HandleSmModernCycleAsync(station);
                    }
                    else
                    {
                        Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {station.Name} -> K/N unavailable: modern SEHO has no final RS232 2/3.");
                    }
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

        // Henry: A return frame is a SPS/LS handshake, not a short pushbutton pulse. Keep
        // bTrigger high until LS resets it after accepting bSensor+bTrigger; retain a bounded
        // fallback so a disconnected LS cannot leave a simulator input latched forever.
        private static async Task ResetWpReturnTriggerAfterLsAckAsync(StationNodes station, OpcServer server)
        {
            const int acknowledgementTimeoutMs = 10000;
            var until = DateTime.UtcNow.AddMilliseconds(acknowledgementTimeoutMs);

            while (DateTime.UtcNow < until)
            {
                if (!GetFieldValue(GetStationNodeData(station), "bTrigger", true))
                {
                    PrintWpState(station, "WP return acknowledged by LS -> bTrigger=False");
                    return;
                }

                await Task.Delay(100);
            }

            SetFieldValue(GetMutableStationData(station), "bTrigger", false);
            ApplyStationChanges(station, server);
            PrintWpState(station, "WP return safety timeout -> bTrigger=False");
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
            Console.WriteLine("  [Ctrl+F8] SPS request: DeviceStatus.bFeierabendTrigger=True");
            Console.WriteLine("  [Ctrl+F9] SPS acknowledgement: bFeierabendFreigabe=False");
            // Henry: ADDED 2026-09-01 — Ctrl avoids consuming legacy station selector P/O.
            Console.WriteLine("  [Ctrl+P] Start/pause/resume ProductionSimulation (must be Enabled in Base.xml)");
            Console.WriteLine("  [Ctrl+O] Stop ProductionSimulation after the current carrier cycle");
            // Henry: ADDED 2026-08-06 — direct physical SEHO test is a global action because it
            // must work without selecting or triggering an OPC/SPS station.
            // Henry: MODIFIED 2026-08-18 — document the final 7+1+8 SEHO protocol; no legacy 2/3 reply is awaited.
            Console.WriteLine("  [Ctrl+F1] Start direct SEHO RS232 test (wait '+' -> send STX+7-char SM_PRG+'-'+TagId+ETX)");
            Console.WriteLine("  [Ctrl+R] Restart direct SEHO RS232 test from any state");
            Console.WriteLine("  [H] Refresh help/status");
            Console.WriteLine("  [Q] Quit");
            Console.WriteLine();
            Console.WriteLine($"WPT clients auto-connect to: {SimulationConfig.WptServerHost}:{SimulationConfig.WptServerPort}");
            Console.WriteLine($"Simulation Base.xml: {SimulationConfig.BaseXmlPath}");
            // Henry: ADDED 2026-08-06 — print the exact direct test settings so the operator can
            // verify COM, baudrate and program before connecting the real SEHO cable.
            if (SimulationConfig.SehoRs232DirectTest is { } directTest)
            {
                Console.WriteLine($"Direct SEHO RS232 test: {directTest.PortName}@{directTest.BaudRate} DTR={directTest.DtrEnable} RTS={directTest.RtsEnable} program={directTest.Program} tag={directTest.TagId} programLength={directTest.ProgramFixedLength} startTimeout={directTest.StartTimeoutMs}ms");
            }
            else
            {
                Console.WriteLine("Direct SEHO RS232 test: not configured");
            }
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
            // Henry: Document the deterministic WP return helper beside the existing station actions.
            Console.WriteLine("  [T] WP/TS/Simple: inject last released WP tag and trigger arrival (WP return uses bSensor+bTrigger)");
            Console.WriteLine("  [F8] AOI only: set bEinlaufAOI=True");
            Console.WriteLine("  [F9] AOI only: set bTriggerP=True + bSensorP=True");
            Console.WriteLine("  [F10] AOI only: set bTriggerP=False");
            Console.WriteLine("  [ENTER/F11] AOI only: send one manual GÖPEL BOARD_REQUEST through APtool to LS");
            Console.WriteLine("  [F12] AOI only: cycle BOARD result NORMAL -> DELAYED -> INVALID_THEN_VALID -> SUPPRESS");
            // Henry: Document the exact simulator sequence for the new Gopel-reset recovery path.
            Console.WriteLine("  [Recovery] select SUPPRESS, send BOARD_REQUEST, select NORMAL, send BOARD_REQUEST again");
            Console.WriteLine("  [F2] AOI only: set bSensorP=False");
            Console.WriteLine("  [F3] AOI only: toggle bAOI_TestModeAktiv");
            Console.WriteLine("  [F4] IVP only: request exit with bSensor2=True + bTrigger2=True");
            Console.WriteLine("  [F5] IVP only: toggle bBufferReady (M_TSB waits while False)");
            Console.WriteLine("  [F6] IVP only: finish manual repair and send deferred GÖPEL Command 1");
            Console.WriteLine("  [F2/F3/F4/F6] WP/TS only: force iRichtungOK=1/2/3/4 for direction tests");
            // Henry: F1 now validates the complete nominal lifecycle including both return TS
            // stations and the final bTrigger+bSensor flow at the original workplace.
            Console.WriteLine("  [F7] WP only: select F1 scenario (AOI OK / IVP OK / IVP NOK / TestMode / AP-mode bypass)");
            Console.WriteLine("  [F1] WP only: run the selected complete AP-to-AP or AOI-TestMode cycle");
            Console.WriteLine("  [F5/G] SM only: send '+' and validate STX+programme+'-'+TagId+ETX");
            Console.WriteLine("  [F6/F7/K/N] SM only: unavailable (modern SEHO has no final RS232 2/3)");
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
