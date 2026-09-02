using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace TestServerJanitza
{
    sealed class AptoolCameraStationConfig
    {
        public string StationName { get; init; } = "";
        public string Host { get; init; } = "127.0.0.1";
        public int Port { get; init; }
        public string Extension { get; init; } = "PAP";
        public int AliveIntervalMs { get; init; } = 2000;
        public string DmcResult { get; init; } = "OK";
        public string PartResult { get; init; } = "OK";
        public string DownholderResult { get; init; } = "OK";
        public string AoiResult { get; init; } = "OK";
        // Henry: Must exceed the provisional 30-second LS result timeout for
        // the F12 delayed-result recovery scenario.
        public int BoardDelayedResultMs { get; init; } = 35000;

        public string CameraName => string.IsNullOrWhiteSpace(Extension)
            ? StationName
            : $"{StationName}={Extension}";
    }

    sealed class AoiStationConfig
    {
        public string StationName { get; init; } = "";
        public string Result { get; init; } = "OK";
        public int ResponseDelayMs { get; init; } = 1000;
        public string[] Results { get; init; } = Array.Empty<string>();
        public string[] Locks { get; init; } = Array.Empty<string>();
    }

    sealed class DmcDatasetConfig
    {
        public string BaseCode { get; init; } = "";
        public string[] Serials { get; init; } = Array.Empty<string>();
        public int SerialCount { get; init; }
        public string[] Locks { get; init; } = Array.Empty<string>();
        public string[] Results { get; init; } = Array.Empty<string>();

        public bool IsConfigured =>
            !string.IsNullOrWhiteSpace(BaseCode) &&
            SerialCount > 0;

        public string SerialArray
            => string.Join(",", Serials);

        public string BuildLockArray()
            => BuildArray(Locks, "0");

        public string BuildResultArray(bool isSuccess)
            => BuildArray(Results, isSuccess ? "1" : "0");

        // Henry: Allocate a new six-PCB simulation dataset without changing its configured
        // BaseCode, lock states or default results.
        public DmcDatasetConfig WithSerials(string[] serials)
            => new()
            {
                BaseCode = BaseCode,
                Serials = serials,
                SerialCount = serials.Length,
                Locks = Locks,
                Results = Results
            };

        private string BuildArray(string[] configuredValues, string fallbackValue)
        {
            if (SerialCount <= 0)
            {
                return fallbackValue;
            }

            if (configuredValues.Length == SerialCount &&
                configuredValues.All(value => !string.IsNullOrWhiteSpace(value)))
            {
                return string.Join(",", configuredValues);
            }

            return string.Join(",", Enumerable.Repeat(fallbackValue, SerialCount));
        }
    }

    sealed class SerialSequenceConfig
    {
        public bool Enabled { get; init; }
        public long InitialValue { get; init; } = 1;
        public int Width { get; init; } = 8;
        public string PersistPath { get; init; } = "";
    }

    // Henry: ADDED 2026-09-01 — explicit route configuration prevents the production simulator
    // from guessing a physical Janitza topology from station names.
    sealed class ProductionSimulationRouteConfig
    {
        public string Name { get; init; } = "";
        public bool Enabled { get; init; }
        public string Wp { get; init; } = "";
        public string Tsf { get; init; } = "";
        public string Sm { get; init; } = "";
        public string Aoi { get; init; } = "";
        public string MiddleTsb { get; init; } = "";
        public string Ivp { get; init; } = "";
        public string ReturnTsb { get; init; } = "";
    }

    // Henry: ADDED 2026-09-01 — scenario weights are configuration, not code, so a test run
    // can be reproducible with RandomSeed and adjusted without rebuilding the TestServer.
    sealed class ProductionSimulationScenarioConfig
    {
        public string Name { get; init; } = "";
        public int Weight { get; init; }
    }

    sealed class ProductionSimulationConfig
    {
        public bool Enabled { get; init; }
        public int StartDelaySeconds { get; init; } = 10;
        public int InterCycleDelayMinSeconds { get; init; } = 5;
        public int InterCycleDelayMaxSeconds { get; init; } = 15;
        public int? RandomSeed { get; init; }
        public IReadOnlyList<ProductionSimulationRouteConfig> Routes { get; init; } = Array.Empty<ProductionSimulationRouteConfig>();
        public IReadOnlyList<ProductionSimulationScenarioConfig> Scenarios { get; init; } = Array.Empty<ProductionSimulationScenarioConfig>();
    }

    // Henry: ADDED 2026-09-01 — settings for the controlled Feierabend counter test. It is
    // independent from production simulation and disabled by default.
    sealed class FeierabendSimulationConfig
    {
        public bool Active { get; init; }
        public int InitialWelleFrames { get; init; } = 2;
        public int InitialFluxerFrames { get; init; } = 3;
        public int StepDelayMs { get; init; } = 2000;
    }

    // Henry: ADDED 2026-08-26 - TestServerJanitza owns RS232 and delegates BDE XML/NewBDE to
    // TestServerSEHO through this small loopback-only control contract.
    sealed class SehoBdeSimulationConfig
    {
        public bool Active { get; init; }
        public string Host { get; init; } = "127.0.0.1";
        public int Port { get; init; } = 2122;
        public string State { get; init; } = "ok";
        public int TimeoutMs { get; init; } = 5000;
    }

    enum StationSimulationType
    {
        WP,
        AOI,
        IVP
    }

    enum AptoolSimulationMode
    {
        Simulated,
        Real
    }

    enum CameraSimulationMode
    {
        Simulated,
        Real
    }

    sealed class StationModeConfig
    {
        public string StationName { get; init; } = "";
        public StationSimulationType Type { get; init; }
        public AptoolSimulationMode AptoolMode { get; init; } = AptoolSimulationMode.Simulated;
        public CameraSimulationMode CameraMode { get; init; } = CameraSimulationMode.Simulated;
    }

    static class SimulationConfig
    {
        public const string SimulatorTitle = "TestSimJanitza";
        private const string BaseXmlFileName = "Base.xml";
        private static readonly Lazy<XDocument?> BaseXml = new(LoadBaseXml);
        public static string BaseXmlPath => Path.Combine(AppContext.BaseDirectory, BaseXmlFileName);
        public static string Profile =>
            Environment.GetEnvironmentVariable("JANITZA_SIM_PROFILE")?.Trim() is { Length: > 0 } value
                ? value.ToLowerInvariant()
                : ReadProfileFromBaseXml();
        public static string ProfileSource =>
            Environment.GetEnvironmentVariable("JANITZA_SIM_PROFILE")?.Trim() is { Length: > 0 }
                ? "JANITZA_SIM_PROFILE/--profile"
                : "Base.xml";

        public static string ProfileRun =>
            Environment.GetEnvironmentVariable("JANITZA_SIM_RUN_PROFILE")?.Trim() is { Length: > 0 } value
                ? value.ToLowerInvariant()
                : ReadProfileRunFromBaseXml();

        // Henry: Keep the canonical station name lists above the mode matrix initializers.
        // Otherwise phase-2 parsing can touch them before the later public fields are assigned.
        private static readonly string[] WpStationNames =
        {
            "T1L1L_WPL1", "T1L1L_WPL2", "T1L1L_WPL3", "T1L1L_WPL4",
            "T2L1R_WPL1", "T2L1R_WPL2", "T2L1R_WPL3", "T2L1R_WPL4"
        };

        private static readonly string[] IvpStationNames =
        {
            "T1L1M_IVPM1", "T2L1M_IVPM1"
        };

        private static readonly string[] AoiStationNames =
        {
            "T1L0M_AOIM1", "T2L0M_AOIM1"
        };

        public static void ApplyCommandLineArguments(string[] args)
        {
            for (int i = 0; i < args.Length; i++)
            {
                string arg = args[i].Trim();
                if (arg.Equals("--profile", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                {
                    Environment.SetEnvironmentVariable("JANITZA_SIM_PROFILE", args[i + 1].Trim());
                    i++;
                }
                else if (arg.StartsWith("--profile=", StringComparison.OrdinalIgnoreCase))
                {
                    Environment.SetEnvironmentVariable("JANITZA_SIM_PROFILE", arg["--profile=".Length..].Trim());
                }
            }
        }

        public static string SimBindIp =>
            ReadNetworkSetting("JANITZA_SIM_BIND_IP", "SimBindIp", "127.0.0.1");
        public static string PaVisHost =>
            ReadNetworkSetting("JANITZA_PAVIS_HOST", "PaVisHost", "127.0.0.1");
        public static string AptoolHost =>
            ReadNetworkSetting("JANITZA_APTOOL_HOST", "APtoolHost", "127.0.0.1");
        public static string OpcEndpoint => $"opc.tcp://{SimBindIp}:4840";
        public static string WptServerHost =>
            Environment.GetEnvironmentVariable("JANITZA_WPT_HOST")?.Trim() is { Length: > 0 } value
                ? value
                : PaVisHost;

        public static int WptServerPort =>
            int.TryParse(Environment.GetEnvironmentVariable("JANITZA_WPT_PORT"), out int value)
                ? value
                : 5100;

        public static string LateJobPart =>
            Environment.GetEnvironmentVariable("JANITZA_SIM_PART")?.Trim() is { Length: > 0 } value
                ? value
                : ReadLateJobPartFromBaseXml();

        public static DmcDatasetConfig DefaultDmcDataset { get; } =
            LoadDefaultDmcDataset();

        public static SerialSequenceConfig SerialSequence { get; } = LoadSerialSequence();
        public static ProductionSimulationConfig ProductionSimulation { get; } = LoadProductionSimulation();
        public static FeierabendSimulationConfig FeierabendSimulation { get; } = LoadFeierabendSimulation();
        private static readonly Lazy<SimulatedSerialAllocator> SerialAllocator =
            new(() => new SimulatedSerialAllocator(SerialSequence));

        // Henry: Every station asks this one allocator for new product SNno values so two
        // simultaneous simulated cycles can never reuse a Cockpit product identity.
        public static DmcDatasetConfig AllocateDmcDataset()
        {
            DmcDatasetConfig configured = DefaultDmcDataset;
            if (!configured.IsConfigured || !SerialSequence.Enabled)
            {
                return configured;
            }

            return configured.WithSerials(SerialAllocator.Value.Allocate(configured.SerialCount));
        }

        public static IReadOnlyDictionary<string, StationModeConfig> StationModes { get; } =
            LoadStationModes();

        public static bool HasExplicitStationModes => StationModes.Count > 0;

        public static IReadOnlySet<string> DisabledWptStations { get; } =
            LoadDisabledWptStations();

        public static IReadOnlySet<string> DisabledRfidReaders { get; } =
            LoadDisabledRfidReaders();

        public static bool SimulateOpcSps { get; } = ReadSimulateOpcSps();

        public static IReadOnlyList<AptoolCameraStationConfig> AptoolCameraStations { get; } =
            LoadAptoolCameraStations();

        public static IReadOnlyList<string> StationModeDisplayLines { get; } =
            BuildStationModeDisplayLines();

        public static IReadOnlyList<string> ConfigurationWarnings { get; } =
            BuildConfigurationWarnings();

        public static IReadOnlyList<SmSerialPortConfig> SmSerialPorts { get; } =
            LoadSmSerialPorts();

        public static SehoBdeSimulationConfig SehoBdeSimulation { get; } =
            LoadSehoBdeSimulation();

        // Henry: ADDED 2026-08-06 — direct PC-to-SEHO RS232 test configuration. This is kept
        // separate from SMSerial because it emulates PaVis, whereas SMSerial emulates SEHO.
        public static SehoRs232TestConfig? SehoRs232DirectTest { get; } =
            LoadSehoRs232DirectTest();

        public static readonly IReadOnlyList<string> WpStations = WpStationNames;

        public static readonly IReadOnlyList<string> IvpStations = IvpStationNames;

        public static IReadOnlyList<string> WptStations { get; } =
            LoadWptStations();

        public static readonly IReadOnlyList<string> AoiStations = AoiStationNames;

        public static IReadOnlyList<(string Name, string Host, int Port)> AoiTcpEndpoints =>
            LoadAoiTcpEndpoints();

        public static AoiSimulationMode AoiMode => ReadAoiMode();

        public static IReadOnlyList<AoiStationConfig> AoiStationsConfig { get; } =
            LoadAoiStations();

        public static IReadOnlyList<(string Name, string Host, int Port)> RfidReaders => new[]
        {
            ("RFID1", SimBindIp, 2001),
            ("RFID2", SimBindIp, 2002),
            ("RFID3", SimBindIp, 2003),
            ("RFID4", SimBindIp, 2004)
        };

        public static IReadOnlyList<int> GetRfidAntennas(string readerName)
        {
            IReadOnlyList<int> defaults = readerName.ToUpperInvariant() switch
            {
                "RFID1" => Enumerable.Range(65, 6).ToArray(),
                "RFID2" => Enumerable.Range(65, 7).ToArray(),
                "RFID3" => Enumerable.Range(65, 7).ToArray(),
                "RFID4" => Enumerable.Range(65, 6).ToArray(),
                _ => new[] { 65 }
            };

            try
            {
                string? value = BaseXml.Value?.Root?
                    .Element("RFID")?
                    .Elements("Reader")
                    .FirstOrDefault(element =>
                        string.Equals(
                            element.Attribute("Name")?.Value?.Trim(),
                            readerName,
                            StringComparison.OrdinalIgnoreCase))?
                    .Attribute("Antennas")?
                    .Value;

                if (string.IsNullOrWhiteSpace(value))
                {
                    return defaults;
                }

                var configured = value
                    .Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Select(item => int.TryParse(item, out int antenna) ? antenna : -1)
                    .Where(antenna => antenna >= 0)
                    .Distinct()
                    .OrderBy(antenna => antenna)
                    .ToArray();

                return configured.Length > 0 ? configured : defaults;
            }
            catch
            {
                return defaults;
            }
        }

        public static bool UsesExternalWpCamera => IsWpAptoolProfile && !CameraSimulationEnabled;
        public static string WpAptoolStationName => WpAptoolProfileNumber switch
        {
            1 => "T1L1L_WPL4",
            2 => "T2L1R_WPL1",
            3 => "T1L1L_WPL3",
            4 => "T2L1R_WPL2",
            5 => "T1L1L_WPL2",
            6 => "T2L1R_WPL3",
            7 => "T1L1L_WPL1",
            8 => "T2L1R_WPL4",
            _ => ""
        };

        public static string ActiveProfileTargetDescription
        {
            get
            {
                if (HasExplicitStationModes)
                {
                    int realAptoolCount = GetConfiguredStations().Count(x => x.AptoolMode == AptoolSimulationMode.Real);
                    int realCameraCount = GetConfiguredStations().Count(x => x.CameraMode == CameraSimulationMode.Real);
                    return $"explicit station matrix from Base.xml (APtool real={realAptoolCount}, camera real={realCameraCount})";
                }

                if (IsWpAptoolProfile)
                {
                    string cameraMode = CameraSimulationEnabled ? "camera-sim on" : "camera-sim off";
                    return $"WP AP{WpAptoolProfileNumber} -> {WpAptoolStationName} ({cameraMode})";
                }

                if (IsAoiAptoolProfile)
                {
                    string cameraMode = CameraSimulationEnabled ? "camera-sim on" : "camera-sim off";
                    return $"AOI -> {AoiAptoolStationName} ({cameraMode})";
                }

                if (IsIvpProfile)
                {
                    string cameraMode = CameraSimulationEnabled ? "camera-sim on" : "camera-sim off";
                    return $"IVP -> {IvpAptoolStationName} ({cameraMode})";
                }

                return "custom/explicit Base.xml station configuration";
            }
        }

        public static bool UsesExternalCamera(string stationName)
        {
            if (HasExplicitStationModes)
            {
                var config = GetStationMode(stationName);
                return config.AptoolMode == AptoolSimulationMode.Real &&
                    config.CameraMode == CameraSimulationMode.Real;
            }

            return stationName.Equals(WpAptoolStationName, StringComparison.OrdinalIgnoreCase) &&
                UsesExternalWpCamera;
        }

        public static StationModeConfig GetStationMode(string stationName)
        {
            if (StationModes.TryGetValue(stationName, out var configuredMode))
            {
                return configuredMode;
            }

            return BuildLegacyStationMode(stationName);
        }

        public static string GetStationDisplayLabel(string stationName)
        {
            return stationName switch
            {
                "T1L1L_WPL4" => "AP1",
                "T2L1R_WPL1" => "AP2",
                "T1L1L_WPL3" => "AP3",
                "T2L1R_WPL2" => "AP4",
                "T1L1L_WPL2" => "AP5",
                "T2L1R_WPL3" => "AP6",
                "T1L1L_WPL1" => "AP7",
                "T2L1R_WPL4" => "AP8",
                "T1L0M_AOIM1" => "AOI1",
                "T2L0M_AOIM1" => "AOI2",
                "T1L1M_IVPM1" => "IVP1",
                "T2L1M_IVPM1" => "IVP2",
                _ => stationName
            };
        }

        private static XDocument? LoadBaseXml()
        {
            var configPath = BaseXmlPath;
            if (!File.Exists(configPath))
            {
                return null;
            }

            try
            {
                return XDocument.Load(configPath);
            }
            catch
            {
                return null;
            }
        }

        private static string ReadNetworkSetting(string envVarName, string xmlElementName, string fallback)
        {
            if (Environment.GetEnvironmentVariable(envVarName)?.Trim() is { Length: > 0 } envValue)
            {
                return envValue;
            }

            var xmlValue = BaseXml.Value?.Root?
                .Element("Network")?
                .Element(xmlElementName)?
                .Value?
                .Trim();

            return string.IsNullOrWhiteSpace(xmlValue) ? fallback : xmlValue;
        }

        private static string ReadProfileFromBaseXml()
        {
            try
            {
                var value = BaseXml.Value?.Root?
                    .Element("Profile")?
                    .Value?
                    .Trim();

                return string.IsNullOrWhiteSpace(value) ? "" : value.ToLowerInvariant();
            }
            catch
            {
                return "";
            }
        }

        private static IReadOnlyDictionary<string, StationModeConfig> LoadStationModes()
        {
            try
            {
                var configuredModes = BaseXml.Value?.Root?
                    .Element("StationModes")?
                    .Elements("Station")
                    .Select(ParseStationMode)
                    .Where(x => x is not null)
                    .Cast<StationModeConfig>()
                    .ToArray();

                if (configuredModes is not { Length: > 0 })
                {
                    return new Dictionary<string, StationModeConfig>(StringComparer.OrdinalIgnoreCase);
                }

                // Henry: Phase 2 keeps one explicit mode row per AP/AOI/IVP so runtime decisions
                // come from a single source of truth instead of legacy disabled-station side effects.
                var merged = BuildDefaultStationModes()
                    .ToDictionary(x => x.StationName, StringComparer.OrdinalIgnoreCase);

                foreach (var config in configuredModes)
                {
                    merged[config.StationName] = config;
                }

                return merged;
            }
            catch
            {
                return new Dictionary<string, StationModeConfig>(StringComparer.OrdinalIgnoreCase);
            }
        }

        private static IReadOnlySet<string> ParseDisabledStations(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            }

            return value
                .Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
        }

        private static IReadOnlySet<string> LoadDisabledWptStations()
        {
            var disabled = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (!HasExplicitStationModes)
            {
                foreach (var station in ReadDisabledStationsFromBaseXml())
                {
                    disabled.Add(station);
                }
            }

            foreach (var station in ParseDisabledStations(Environment.GetEnvironmentVariable("JANITZA_WPT_DISABLED")))
            {
                disabled.Add(station);
            }

            if (HasExplicitStationModes)
            {
                foreach (var station in WpStationNames.Concat(IvpStationNames))
                {
                    if (GetStationMode(station).AptoolMode == AptoolSimulationMode.Real)
                    {
                        disabled.Add(station);
                    }
                }
            }
            else if (IsWpAptoolProfile)
            {
                disabled.Add(WpAptoolStationName);
            }

            if (!HasExplicitStationModes && IsIvpProfile)
            {
                disabled.Add(IvpAptoolStationName);
            }

            if (!HasExplicitStationModes && IsAoiAptoolProfile)
            {
                disabled.Add("T1L0M_AOIM1");
                disabled.Add("T2L0M_AOIM1");
            }

            return disabled;
        }

        private static IReadOnlySet<string> ReadDisabledStationsFromBaseXml()
        {
            try
            {
                var value = BaseXml.Value?.Root?
                    .Element("WPT")?
                    .Element("DisabledStations")?
                    .Value;
                return ParseDisabledStations(value);
            }
            catch
            {
                return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            }
        }

        private static IReadOnlyList<AptoolCameraStationConfig> LoadAptoolCameraStations()
        {
            if (!CameraSimulationEnabled)
            {
                return Array.Empty<AptoolCameraStationConfig>();
            }

            if (HasExplicitStationModes)
            {
                return LoadConfiguredAptoolCameraStations()
                    .Where(config =>
                    {
                        var stationMode = GetStationMode(config.StationName);
                        return stationMode.AptoolMode == AptoolSimulationMode.Real &&
                            stationMode.CameraMode == CameraSimulationMode.Simulated;
                    })
                    .ToArray();
            }

            if (IsWpAptoolProfile)
            {
                return new[]
                {
                    new AptoolCameraStationConfig
                    {
                        StationName = WpAptoolStationName,
                        Host = AptoolHost,
                        Port = 5200,
                        Extension = "PAP",
                        DmcResult = "OK",
                        PartResult = "OK",
                        DownholderResult = "OK"
                    }
                };
            }

            if (IsIvpProfile)
            {
                return new[]
                {
                    new AptoolCameraStationConfig
                    {
                        StationName = IvpAptoolStationName,
                        Host = AptoolHost,
                        Port = 5200,
                        Extension = "VER",
                        DmcResult = "OK",
                        PartResult = "OK",
                        DownholderResult = "OK"
                    }
                };
            }

            if (IsAoiAptoolProfile)
            {
                string stationName = AoiAptoolStationName;
                return new[]
                {
                    new AptoolCameraStationConfig
                    {
                        StationName = stationName,
                        Host = AptoolHost,
                        Port = 5200,
                        Extension = "",
                        AoiResult = ReadAoiAptoolResultFromBaseXml(stationName)
                    }
                };
            }

            return LoadConfiguredAptoolCameraStations();
        }

        private static AoiSimulationMode ReadAoiMode()
        {
            if (HasExplicitStationModes)
            {
                var aoiModes = AoiStationNames
                    .Select(name => GetStationMode(name).AptoolMode)
                    .Distinct()
                    .ToArray();

                return aoiModes.Length switch
                {
                    0 => AoiSimulationMode.Tcp,
                    1 when aoiModes[0] == AptoolSimulationMode.Real => AoiSimulationMode.Aptool,
                    1 => AoiSimulationMode.Tcp,
                    _ => AoiSimulationMode.Mixed
                };
            }

            if (IsWpAptoolProfile)
            {
                return AoiSimulationMode.Tcp;
            }

            if (IsAoiAptoolProfile)
            {
                return AoiSimulationMode.Aptool;
            }

            try
            {
                string? value = BaseXml.Value?.Root?
                    .Element("AOI")?
                    .Element("Mode")?
                    .Value?
                    .Trim();

                // Henry: Keep AOI mode explicit in Base.xml so we can switch between the current
                // Janitza direct TCP path and the future APtool/WPT path without recoding the simulator.
                return string.Equals(value, "APTOOL", StringComparison.OrdinalIgnoreCase)
                    ? AoiSimulationMode.Aptool
                    : AoiSimulationMode.Tcp;
            }
            catch
            {
                return AoiSimulationMode.Tcp;
            }
        }

        private static IReadOnlyList<AoiStationConfig> LoadAoiStations()
        {
            try
            {
                var configured = BaseXml.Value?.Root?
                    .Element("AOI")?
                    .Element("Stations")?
                    .Elements("Station")
                    .Select(ParseAoiStation)
                    .Where(x => x is not null)
                    .Cast<AoiStationConfig>()
                    .ToArray();

                if (configured is { Length: > 0 })
                {
                    return configured;
                }
            }
            catch
            {
            }

            return AoiStationNames.Select(name => new AoiStationConfig { StationName = name }).ToArray();
        }

        private static IReadOnlyList<string> LoadWptStations()
            => WpStationNames.Concat(IvpStationNames)
                .Where(name => !DisabledWptStations.Contains(name))
                .ToArray();

        private static IReadOnlyList<(string Name, string Host, int Port)> LoadAoiTcpEndpoints()
        {
            if (HasExplicitStationModes)
            {
                return AoiStationNames
                    .Where(name => GetStationMode(name).AptoolMode == AptoolSimulationMode.Simulated)
                    .Select(name => (name, SimBindIp, GetAoiTcpPort(name)))
                    .ToArray();
            }

            if (AoiMode == AoiSimulationMode.Aptool)
            {
                return Array.Empty<(string Name, string Host, int Port)>();
            }

            return AoiStationNames
                .Select(name => (name, SimBindIp, GetAoiTcpPort(name)))
                .ToArray();
        }

        private static AoiStationConfig? ParseAoiStation(XElement element)
        {
            string stationName = (string?)element.Attribute("Name") ?? "";
            if (string.IsNullOrWhiteSpace(stationName))
            {
                return null;
            }

            string result = NormalizeCameraResult((string?)element.Attribute("Result"));
            int responseDelayMs = (int?)element.Attribute("ResponseDelayMs") ?? 1000;
            // Henry: Allow AOI simulation to override per-SN RESULT/LOCK arrays from Base.xml.
            // This keeps the old station-level OK/NOK fallback while making IVP routing tests deterministic.
            string[] configuredResults = ParseOptionalArrayAttribute((string?)element.Attribute("Results"));
            string[] configuredLocks = ParseOptionalArrayAttribute((string?)element.Attribute("Locks"));

            return new AoiStationConfig
            {
                StationName = stationName.Trim(),
                Result = result,
                ResponseDelayMs = responseDelayMs,
                Results = configuredResults,
                Locks = configuredLocks
            };
        }

        private static string[] ParseOptionalArrayAttribute(string? rawValue)
        {
            if (string.IsNullOrWhiteSpace(rawValue))
            {
                return Array.Empty<string>();
            }

            return rawValue
                .Split(new[] { ',', ';', '/' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .ToArray();
        }

        private static string ReadLateJobPartFromBaseXml()
        {
            try
            {
                var value = BaseXml.Value?.Root?
                    .Element("LateJob")?
                    .Element("Part")?
                    .Value?
                    .Trim();

                // Henry: Keep the simulator usable without any extra setup.
                // Fallback order is env var -> Base.xml -> hardcoded TestSim.
                return string.IsNullOrWhiteSpace(value) ? "TestSim" : value;
            }
            catch
            {
                return "TestSim";
            }
        }

        private static DmcDatasetConfig LoadDefaultDmcDataset()
        {
            try
            {
                XElement? element = BaseXml.Value?.Root?
                    .Element("LateJob")?
                    .Element("DmcDataset");

                if (element is null)
                {
                    return new DmcDatasetConfig();
                }

                string[] serials = ParseCsvAttribute((string?)element.Attribute("Serials"));
                int serialCount = ParsePositiveInteger((string?)element.Attribute("SerialCount"), serials.Length);
                string baseCode = ((string?)element.Attribute("BaseCode") ?? "").Trim();
                if (string.IsNullOrWhiteSpace(baseCode) && serials.Length > 0)
                {
                    // Henry: keep the simulator usable with minimal config. If only serials are
                    // provided, use the first serial as BaseCode so WP/IVP can still chain on it.
                    baseCode = serials[0];
                }

                return new DmcDatasetConfig
                {
                    BaseCode = baseCode,
                    Serials = serials,
                    SerialCount = serialCount,
                    Locks = ParseCsvAttribute((string?)element.Attribute("Locks")),
                    Results = ParseCsvAttribute((string?)element.Attribute("Results"))
                };
            }
            catch
            {
                return new DmcDatasetConfig();
            }
        }

        private static SerialSequenceConfig LoadSerialSequence()
        {
            try
            {
                XElement? element = BaseXml.Value?.Root?.Element("LateJob")?.Element("SerialSequence");
                if (element is null)
                {
                    return new SerialSequenceConfig();
                }

                string configuredPath = ((string?)element.Attribute("PersistPath") ?? "").Trim();
                string resolvedPath = string.IsNullOrWhiteSpace(configuredPath)
                    ? Path.Combine(AppContext.BaseDirectory, "Logs", "SimulationState", "snno-sequence.txt")
                    : (Path.IsPathRooted(configuredPath)
                        ? configuredPath
                        : Path.Combine(AppContext.BaseDirectory, configuredPath));
                return new SerialSequenceConfig
                {
                    Enabled = ParseBoolean((string?)element.Attribute("Enabled"), false),
                    InitialValue = ParsePositiveLong((string?)element.Attribute("InitialValue"), 1),
                    Width = ParsePositiveInteger((string?)element.Attribute("Width"), 8),
                    PersistPath = resolvedPath
                };
            }
            catch
            {
                return new SerialSequenceConfig();
            }
        }

        // Henry: ADDED 2026-09-01 — leave the feature OFF when the element is missing or
        // malformed. An old Base.xml must never begin injecting production frames unexpectedly.
        private static ProductionSimulationConfig LoadProductionSimulation()
        {
            try
            {
                XElement? element = BaseXml.Value?.Root?.Element("ProductionSimulation");
                if (element is null) return new ProductionSimulationConfig();

                var routes = element.Element("Routes")?.Elements("Route")
                    .Select(route => new ProductionSimulationRouteConfig
                    {
                        Name = ((string?)route.Attribute("Name") ?? "").Trim(),
                        Enabled = ParseBoolean((string?)route.Attribute("Enabled"), false),
                        Wp = ((string?)route.Attribute("WP") ?? "").Trim(),
                        Tsf = ((string?)route.Attribute("TSF") ?? "").Trim(),
                        Sm = ((string?)route.Attribute("SM") ?? "").Trim(),
                        Aoi = ((string?)route.Attribute("AOI") ?? "").Trim(),
                        MiddleTsb = ((string?)route.Attribute("MTSB") ?? "").Trim(),
                        Ivp = ((string?)route.Attribute("IVP") ?? "").Trim(),
                        ReturnTsb = ((string?)route.Attribute("ReturnTSB") ?? "").Trim()
                    })
                    .Where(route => !string.IsNullOrWhiteSpace(route.Name))
                    .ToArray() ?? Array.Empty<ProductionSimulationRouteConfig>();

                var scenarios = element.Element("Scenarios")?.Elements("Scenario")
                    .Select(scenario => new ProductionSimulationScenarioConfig
                    {
                        Name = ((string?)scenario.Attribute("Name") ?? "").Trim(),
                        Weight = int.TryParse((string?)scenario.Attribute("Weight"), out int weight) && weight > 0 ? weight : 0
                    })
                    .Where(scenario => !string.IsNullOrWhiteSpace(scenario.Name) && scenario.Weight > 0)
                    .ToArray() ?? Array.Empty<ProductionSimulationScenarioConfig>();

                int minDelay = ParsePositiveInteger((string?)element.Attribute("InterCycleDelayMinSeconds"), 5);
                int maxDelay = ParsePositiveInteger((string?)element.Attribute("InterCycleDelayMaxSeconds"), 15);
                return new ProductionSimulationConfig
                {
                    Enabled = ParseBoolean((string?)element.Attribute("Enabled"), false),
                    StartDelaySeconds = ParsePositiveInteger((string?)element.Attribute("StartDelaySeconds"), 10),
                    InterCycleDelayMinSeconds = Math.Min(minDelay, maxDelay),
                    InterCycleDelayMaxSeconds = Math.Max(minDelay, maxDelay),
                    RandomSeed = int.TryParse((string?)element.Attribute("RandomSeed"), out int seed) ? seed : null,
                    Routes = routes,
                    Scenarios = scenarios
                };
            }
            catch
            {
                return new ProductionSimulationConfig();
            }
        }

        private static FeierabendSimulationConfig LoadFeierabendSimulation()
        {
            try
            {
                XElement? element = BaseXml.Value?.Root?.Element("FeierabendSimulation");
                if (element is null) return new FeierabendSimulationConfig();
                return new FeierabendSimulationConfig
                {
                    Active = ParseBoolean((string?)element.Attribute("Active"), false),
                    InitialWelleFrames = Math.Clamp(ParsePositiveInteger((string?)element.Attribute("InitialWelleFrames"), 2), 1, 100),
                    InitialFluxerFrames = Math.Clamp(ParsePositiveInteger((string?)element.Attribute("InitialFluxerFrames"), 3), 1, 100),
                    StepDelayMs = Math.Clamp(ParsePositiveInteger((string?)element.Attribute("StepDelayMs"), 2000), 100, 60000)
                };
            }
            catch
            {
                return new FeierabendSimulationConfig();
            }
        }

        private static string[] ParseCsvAttribute(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return Array.Empty<string>();
            }

            return value
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(item => !string.IsNullOrWhiteSpace(item))
                .ToArray();
        }

        private static bool ParseBoolean(string? value, bool fallback)
        {
            if (bool.TryParse(value, out bool parsed)) return parsed;
            return string.Equals(value, "1", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(value, "yes", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(value, "on", StringComparison.OrdinalIgnoreCase)
                ? true
                : fallback;
        }

        private static int ParsePositiveInteger(string? value, int fallback)
            => int.TryParse(value, out int parsed) && parsed > 0 ? parsed : fallback;

        private static long ParsePositiveLong(string? value, long fallback)
            => long.TryParse(value, out long parsed) && parsed > 0 ? parsed : fallback;

        private static IReadOnlyList<SmSerialPortConfig> LoadSmSerialPorts()
        {
            try
            {
                var ports = BaseXml.Value?.Root?
                    .Element("SMSerial")?
                    .Elements("Transport")
                    .Select(ParseSmSerialPort)
                    .Where(x => x is not null)
                    .Cast<SmSerialPortConfig>()
                    .ToArray();

                return ports ?? Array.Empty<SmSerialPortConfig>();
            }
            catch
            {
                return Array.Empty<SmSerialPortConfig>();
            }
        }

        private static SehoBdeSimulationConfig LoadSehoBdeSimulation()
        {
            // Henry: ADDED 2026-08-26 - safe defaults keep older Base.xml files operational;
            // the complete nominal route requires Active=true explicitly.
            try
            {
                var element = BaseXml.Value?.Root?.Element("SehoBdeSimulation");
                if (element is null) return new SehoBdeSimulationConfig();
                return new SehoBdeSimulationConfig
                {
                    Active = bool.TryParse((string?)element.Attribute("Active"), out var active) && active,
                    Host = ((string?)element.Attribute("Host") ?? "127.0.0.1").Trim(),
                    Port = int.TryParse((string?)element.Attribute("Port"), out var port) && port > 0 ? port : 2122,
                    State = ((string?)element.Attribute("State") ?? "ok").Trim(),
                    TimeoutMs = int.TryParse((string?)element.Attribute("TimeoutMs"), out var timeout) && timeout > 0 ? timeout : 5000
                };
            }
            catch
            {
                return new SehoBdeSimulationConfig();
            }
        }

        // Henry: ADDED 2026-08-06 — load the isolated real-SEHO test channel from Base.xml.
        // It intentionally has no station/OPC dependency, so commissioning can run without SPS AUTO.
        private static SehoRs232TestConfig? LoadSehoRs232DirectTest()
        {
            try
            {
                var element = BaseXml.Value?.Root?.Element("SehoRs232DirectTest");
                if (element is null)
                {
                    return null;
                }

                string portName = ((string?)element.Attribute("Port") ?? "").Trim();
                string program = ((string?)element.Attribute("Program") ?? "").Trim();
                string tagId = ((string?)element.Attribute("TagId") ?? "").Trim();
                if (string.IsNullOrWhiteSpace(portName) || string.IsNullOrWhiteSpace(program) || string.IsNullOrWhiteSpace(tagId))
                {
                    return null;
                }

                int baudRate = int.TryParse((string?)element.Attribute("Baud"), out int parsedBaud) && parsedBaud > 0
                    ? parsedBaud
                    : 9600;
                int startTimeoutMs = int.TryParse((string?)element.Attribute("StartTimeoutMs"), out int parsedStartTimeout) && parsedStartTimeout > 0
                    ? parsedStartTimeout
                    : 30000;
                int resultTimeoutMs = int.TryParse((string?)element.Attribute("ResultTimeoutMs"), out int parsedResultTimeout) && parsedResultTimeout > 0
                    ? parsedResultTimeout
                    : 30000;
                // Henry: MODIFIED 2026-08-18 — fixed programme length is read from the direct-test
                // section only, so the simulator can prove the final SEHO 7+1+8 payload.
                int programFixedLength = int.TryParse((string?)element.Attribute("ProgramFixedLength"), out int parsedProgramLength) && parsedProgramLength > 0
                    ? parsedProgramLength
                    : 7;
                // Henry: MODIFIED 2026-08-06 — default DTR/RTS to false because the working
                // Hterm setup has both control lines disabled; Base.xml can still opt in explicitly.
                bool dtrEnable = bool.TryParse((string?)element.Attribute("Dtr"), out bool parsedDtr) && parsedDtr;
                bool rtsEnable = bool.TryParse((string?)element.Attribute("Rts"), out bool parsedRts) && parsedRts;

                return new SehoRs232TestConfig
                {
                    PortName = portName,
                    BaudRate = baudRate,
                    Program = program,
                    TagId = tagId,
                    ProgramFixedLength = programFixedLength,
                    StartTimeoutMs = startTimeoutMs,
                    ResultTimeoutMs = resultTimeoutMs,
                    DtrEnable = dtrEnable,
                    RtsEnable = rtsEnable
                };
            }
            catch
            {
                return null;
            }
        }

        private static AptoolCameraStationConfig? ParseAptoolCameraStation(XElement element)
        {
            string stationName = (string?)element.Attribute("Name") ?? "";
            if (string.IsNullOrWhiteSpace(stationName))
            {
                return null;
            }

            string host = ResolveHostToken((string?)element.Attribute("Host"));
            if (!int.TryParse((string?)element.Attribute("Port"), out int port) || port <= 0)
            {
                return null;
            }

            string extension = (string?)element.Attribute("Extension") ?? "PAP";
            int aliveIntervalMs = int.TryParse((string?)element.Attribute("AliveMs"), out int parsedAliveMs) && parsedAliveMs > 0
                ? parsedAliveMs
                : 2000;
            string dmcResult = NormalizeCameraResult((string?)element.Attribute("DmcResult"));
            string partResult = NormalizeCameraResult((string?)element.Attribute("PartResult"));
            string downholderResult = NormalizeCameraResult((string?)element.Attribute("DownholderResult"));
            string aoiResult = NormalizeCameraResult((string?)element.Attribute("AoiResult"));
            int boardDelayedResultMs =
                int.TryParse((string?)element.Attribute("BoardDelayedResultMs"), out int parsedBoardDelay) &&
                parsedBoardDelay > 0
                    ? parsedBoardDelay
                    : 35000;

            return new AptoolCameraStationConfig
            {
                StationName = stationName.Trim(),
                Host = host.Trim(),
                Port = port,
                Extension = extension.Trim(),
                AliveIntervalMs = aliveIntervalMs,
                DmcResult = dmcResult,
                PartResult = partResult,
                DownholderResult = downholderResult,
                AoiResult = aoiResult,
                BoardDelayedResultMs = boardDelayedResultMs
            };
        }

        private static StationModeConfig? ParseStationMode(XElement element)
        {
            string stationName = ((string?)element.Attribute("Name") ?? "").Trim();
            if (string.IsNullOrWhiteSpace(stationName) ||
                !TryResolveStationType(stationName, out var stationType))
            {
                return null;
            }

            string aptoolValue = ((string?)element.Attribute("Aptool") ?? "SIM").Trim();
            string cameraValue = ((string?)element.Attribute("Camera") ?? "SIM").Trim();

            return new StationModeConfig
            {
                StationName = stationName,
                Type = stationType,
                AptoolMode = ParseAptoolMode(aptoolValue),
                CameraMode = ParseCameraMode(cameraValue)
            };
        }

        private static string NormalizeCameraResult(string? rawValue)
        {
            if (string.IsNullOrWhiteSpace(rawValue))
            {
                return "OK";
            }

            string value = rawValue.Trim().ToUpperInvariant();
            return value switch
            {
                "FAIL" => "FAIL",
                "NOK" => "FAIL",
                _ => "OK"
            };
        }

        private static SmSerialPortConfig? ParseSmSerialPort(XElement element)
        {
            if (!int.TryParse((string?)element.Attribute("Index"), out int transportIndex) || transportIndex <= 0)
            {
                return null;
            }

            string portName = ((string?)element.Attribute("Port") ?? "").Trim();
            if (string.IsNullOrWhiteSpace(portName))
            {
                return null;
            }

            int baudRate = int.TryParse((string?)element.Attribute("Baud"), out int parsedBaud) && parsedBaud > 0
                ? parsedBaud
                : 9600;

            return new SmSerialPortConfig
            {
                TransportIndex = transportIndex,
                PortName = portName,
                BaudRate = baudRate
            };
        }

        private static string ResolveHostToken(string? hostValue)
        {
            string host = (hostValue ?? "").Trim();
            return host switch
            {
                "" => AptoolHost,
                "{SimBindIp}" => SimBindIp,
                "{PaVisHost}" => PaVisHost,
                "{APtoolHost}" => AptoolHost,
                _ => host
            };
        }

        private static IReadOnlyList<AptoolCameraStationConfig> LoadConfiguredAptoolCameraStations()
        {
            try
            {
                var stations = BaseXml.Value?.Root?
                    .Element("APtool")?
                    .Element("CameraStations")?
                    .Elements("Station")
                    .Select(ParseAptoolCameraStation)
                    .Where(x => x is not null)
                    .Cast<AptoolCameraStationConfig>()
                    .ToArray();

                return stations ?? Array.Empty<AptoolCameraStationConfig>();
            }
            catch
            {
                return Array.Empty<AptoolCameraStationConfig>();
            }
        }

        private static IReadOnlyList<StationModeConfig> BuildDefaultStationModes()
            => WpStationNames.Select(name => new StationModeConfig
                {
                    StationName = name,
                    Type = StationSimulationType.WP
                })
                .Concat(IvpStationNames.Select(name => new StationModeConfig
                {
                    StationName = name,
                    Type = StationSimulationType.IVP
                }))
                .Concat(AoiStationNames.Select(name => new StationModeConfig
                {
                    StationName = name,
                    Type = StationSimulationType.AOI
                }))
                .ToArray();

        private static IReadOnlyList<StationModeConfig> GetConfiguredStations()
        {
            if (HasExplicitStationModes)
            {
                return BuildDefaultStationModes()
                    .Select(defaultConfig => GetStationMode(defaultConfig.StationName))
                    .ToArray();
            }

            return BuildDefaultStationModes()
                .Select(defaultConfig => BuildLegacyStationMode(defaultConfig.StationName))
                .ToArray();
        }

        private static IReadOnlyList<string> BuildStationModeDisplayLines()
        {
            return GetConfiguredStations()
                .OrderBy(config => DisplayOrder(config.StationName))
                .Select(config =>
                {
                    string runtime = DescribeRuntime(config);
                    return $"{GetStationDisplayLabel(config.StationName)} {config.StationName} [{config.Type}] -> APtool={FormatAptoolMode(config.AptoolMode)}, Camera={FormatCameraMode(config.CameraMode)}, runtime={runtime}";
                })
                .ToArray();
        }

        private static IReadOnlyList<string> BuildConfigurationWarnings()
        {
            var warnings = new List<string>();
            if (!HasExplicitStationModes)
            {
                return warnings;
            }

            var cameraDefinitions = LoadConfiguredAptoolCameraStations()
                .Select(config => config.StationName)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            foreach (var config in GetConfiguredStations())
            {
                if (config.AptoolMode == AptoolSimulationMode.Simulated &&
                    config.CameraMode == CameraSimulationMode.Real)
                {
                    // Henry: Make unsupported mixed setups explicit in the console instead of
                    // silently pretending a real camera exists behind a simulated APtool station.
                    warnings.Add($"{GetStationDisplayLabel(config.StationName)} {config.StationName}: Camera=REAL is ignored while Aptool=SIM. Current simulator still answers camera requests itself for simulated stations.");
                }

                if (config.AptoolMode == AptoolSimulationMode.Real &&
                    config.CameraMode == CameraSimulationMode.Simulated &&
                    !cameraDefinitions.Contains(config.StationName))
                {
                    warnings.Add($"{GetStationDisplayLabel(config.StationName)} {config.StationName}: Aptool=REAL + Camera=SIM needs an <APtool><CameraStations><Station ... /></...> entry with host/port.");
                }
            }

            return warnings;
        }

        private static StationModeConfig BuildLegacyStationMode(string stationName)
        {
            TryResolveStationType(stationName, out var stationType);
            var aptoolMode = AptoolSimulationMode.Simulated;
            var cameraMode = CameraSimulationMode.Simulated;

            if (stationName.Equals(WpAptoolStationName, StringComparison.OrdinalIgnoreCase) && IsWpAptoolProfile)
            {
                aptoolMode = AptoolSimulationMode.Real;
                cameraMode = CameraSimulationEnabled ? CameraSimulationMode.Simulated : CameraSimulationMode.Real;
            }
            else if (stationName.Equals(IvpAptoolStationName, StringComparison.OrdinalIgnoreCase) && IsIvpProfile)
            {
                aptoolMode = AptoolSimulationMode.Real;
                cameraMode = CameraSimulationEnabled ? CameraSimulationMode.Simulated : CameraSimulationMode.Real;
            }
            else if (stationName.Equals(AoiAptoolStationName, StringComparison.OrdinalIgnoreCase) && IsAoiAptoolProfile)
            {
                aptoolMode = AptoolSimulationMode.Real;
                cameraMode = CameraSimulationEnabled ? CameraSimulationMode.Simulated : CameraSimulationMode.Real;
            }

            return new StationModeConfig
            {
                StationName = stationName,
                Type = stationType,
                AptoolMode = aptoolMode,
                CameraMode = cameraMode
            };
        }

        private static bool TryResolveStationType(string stationName, out StationSimulationType stationType)
        {
            if (WpStationNames.Contains(stationName, StringComparer.OrdinalIgnoreCase))
            {
                stationType = StationSimulationType.WP;
                return true;
            }

            if (AoiStationNames.Contains(stationName, StringComparer.OrdinalIgnoreCase))
            {
                stationType = StationSimulationType.AOI;
                return true;
            }

            if (IvpStationNames.Contains(stationName, StringComparer.OrdinalIgnoreCase))
            {
                stationType = StationSimulationType.IVP;
                return true;
            }

            stationType = StationSimulationType.WP;
            return false;
        }

        private static AptoolSimulationMode ParseAptoolMode(string rawValue)
            => rawValue.Equals("REAL", StringComparison.OrdinalIgnoreCase)
                ? AptoolSimulationMode.Real
                : AptoolSimulationMode.Simulated;

        private static CameraSimulationMode ParseCameraMode(string rawValue)
            => rawValue.Equals("REAL", StringComparison.OrdinalIgnoreCase)
                ? CameraSimulationMode.Real
                : CameraSimulationMode.Simulated;

        private static string FormatAptoolMode(AptoolSimulationMode mode)
            => mode == AptoolSimulationMode.Real ? "REAL" : "SIM";

        private static string FormatCameraMode(CameraSimulationMode mode)
            => mode == CameraSimulationMode.Real ? "REAL" : "SIM";

        private static string DescribeRuntime(StationModeConfig config)
        {
            if (config.Type == StationSimulationType.AOI)
            {
                if (config.AptoolMode == AptoolSimulationMode.Real)
                {
                    return config.CameraMode == CameraSimulationMode.Real
                        ? "real AOI APtool + real camera"
                        : "real AOI APtool + simulated camera client";
                }

                return "AOI TCP simulator";
            }

            if (config.AptoolMode == AptoolSimulationMode.Real)
            {
                return config.CameraMode == CameraSimulationMode.Real
                    ? "real APtool + real camera"
                    : "real APtool + simulated camera client";
            }

            return "WPT/APtool simulator";
        }

        private static int GetAoiTcpPort(string stationName)
            => stationName.Equals("T2L0M_AOIM1", StringComparison.OrdinalIgnoreCase) ? 4901 : 4900;

        private static int DisplayOrder(string stationName)
        {
            string label = GetStationDisplayLabel(stationName);
            if (label.StartsWith("AP", StringComparison.OrdinalIgnoreCase) &&
                int.TryParse(label.AsSpan(2), out int apIndex))
            {
                return apIndex;
            }

            if (label.StartsWith("AOI", StringComparison.OrdinalIgnoreCase) &&
                int.TryParse(label.AsSpan(3), out int aoiIndex))
            {
                return 100 + aoiIndex;
            }

            if (label.StartsWith("IVP", StringComparison.OrdinalIgnoreCase) &&
                int.TryParse(label.AsSpan(3), out int ivpIndex))
            {
                return 200 + ivpIndex;
            }

            return 1000;
        }

        private static int WpAptoolProfileNumber
        {
            get
            {
                string normalized = Profile
                    .Replace("wp-", "", StringComparison.OrdinalIgnoreCase)
                    .Replace("wp_", "", StringComparison.OrdinalIgnoreCase)
                    .Replace("-nocam", "", StringComparison.OrdinalIgnoreCase)
                    .Replace("_no_cam", "", StringComparison.OrdinalIgnoreCase);

                return normalized.StartsWith("ap", StringComparison.OrdinalIgnoreCase)
                    && int.TryParse(normalized.AsSpan(2), out int apNumber)
                    && apNumber >= 1
                    && apNumber <= 8
                        ? apNumber
                        : 0;
            }
        }

        private static bool IsWpAptoolProfile => WpAptoolProfileNumber > 0;

        private static bool IsIvpProfile =>
            Profile.Equals("ivp", StringComparison.OrdinalIgnoreCase) ||
            Profile.Equals("ivp1", StringComparison.OrdinalIgnoreCase) ||
            Profile.Equals("ivp1-nocam", StringComparison.OrdinalIgnoreCase) ||
            Profile.Equals("ivp1_no_cam", StringComparison.OrdinalIgnoreCase) ||
            Profile.Equals("ivp2", StringComparison.OrdinalIgnoreCase) ||
            Profile.Equals("ivp2-nocam", StringComparison.OrdinalIgnoreCase) ||
            Profile.Equals("ivp2_no_cam", StringComparison.OrdinalIgnoreCase);

        private static string IvpAptoolStationName =>
            Profile.Equals("ivp2", StringComparison.OrdinalIgnoreCase) ||
            Profile.Equals("ivp2-nocam", StringComparison.OrdinalIgnoreCase) ||
            Profile.Equals("ivp2_no_cam", StringComparison.OrdinalIgnoreCase)
                ? "T2L1M_IVPM1"
                : "T1L1M_IVPM1";

        private static bool IsAoiAptoolProfile =>
            Profile.Equals("aoi", StringComparison.OrdinalIgnoreCase) ||
            Profile.Equals("aoi1", StringComparison.OrdinalIgnoreCase) ||
            Profile.Equals("aoi1-nocam", StringComparison.OrdinalIgnoreCase) ||
            Profile.Equals("aoi1_no_cam", StringComparison.OrdinalIgnoreCase) ||
            Profile.Equals("aoi2", StringComparison.OrdinalIgnoreCase) ||
            Profile.Equals("aoi2-nocam", StringComparison.OrdinalIgnoreCase) ||
            Profile.Equals("aoi2_no_cam", StringComparison.OrdinalIgnoreCase) ||
            Profile.Equals("aoi-aptool", StringComparison.OrdinalIgnoreCase) ||
            Profile.Equals("aoi_aptool", StringComparison.OrdinalIgnoreCase) ||
            Profile.Equals("aoi-nocam", StringComparison.OrdinalIgnoreCase) ||
            Profile.Equals("aoi_no_cam", StringComparison.OrdinalIgnoreCase) ||
            Profile.Equals("aoi-aptool-nocam", StringComparison.OrdinalIgnoreCase) ||
            Profile.Equals("aoi_aptool_no_cam", StringComparison.OrdinalIgnoreCase);

        private static string AoiAptoolStationName =>
            Profile.Equals("aoi2", StringComparison.OrdinalIgnoreCase) ||
            Profile.Equals("aoi2-nocam", StringComparison.OrdinalIgnoreCase) ||
            Profile.Equals("aoi2_no_cam", StringComparison.OrdinalIgnoreCase)
                ? "T2L0M_AOIM1"
                : "T1L0M_AOIM1";

        private static bool IsNoCameraProfile =>
            Profile.Contains("nocam", StringComparison.OrdinalIgnoreCase) ||
            Profile.Contains("no_cam", StringComparison.OrdinalIgnoreCase);

        private static bool CameraSimulationEnabled =>
            !IsNoCameraProfile && ReadCameraSimulationEnabledFromBaseXml();

        private static bool ReadCameraSimulationEnabledFromBaseXml()
        {
            try
            {
                var value = BaseXml.Value?.Root?
                    .Element("APtool")?
                    .Element("SimulateCamera")?
                    .Value?
                    .Trim();

                return !string.Equals(value, "false", StringComparison.OrdinalIgnoreCase) &&
                       !string.Equals(value, "0", StringComparison.OrdinalIgnoreCase) &&
                       !string.Equals(value, "no", StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return true;
            }
        }

        private static string ReadAoiAptoolResultFromBaseXml(string stationName)
        {
            try
            {
                var value = BaseXml.Value?.Root?
                    .Element("APtool")?
                    .Element("CameraStations")?
                    .Elements("Station")
                    .FirstOrDefault(x => string.Equals((string?)x.Attribute("Name"), stationName, StringComparison.OrdinalIgnoreCase))?
                    .Attribute("AoiResult")?
                    .Value;

                return NormalizeCameraResult(value);
            }
            catch
            {
                return "OK";
            }
        }

        private static string ReadProfileRunFromBaseXml()
        {
            try
            {
                var value = BaseXml.Value?.Root?
                    .Element("ProfileRun")?
                    .Value?
                    .Trim();

                return string.IsNullOrWhiteSpace(value) ? "" : value.ToLowerInvariant();
            }
            catch
            {
                return "";
            }
        }

        private static bool IsProductionProfile =>
            ProfileRun.Equals("production", StringComparison.OrdinalIgnoreCase) ||
            ProfileRun.Equals("prod", StringComparison.OrdinalIgnoreCase);

        private static IReadOnlySet<string> LoadDisabledRfidReaders()
        {
            var disabled = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (IsProductionProfile)
            {
                disabled.Add("RFID1");
                disabled.Add("RFID2");
                disabled.Add("RFID3");
                disabled.Add("RFID4");
            }

            try
            {
                var value = BaseXml.Value?.Root?
                    .Element("RFID")?
                    .Element("DisabledReaders")?
                    .Value;
                foreach (var reader in ParseDisabledStations(value))
                {
                    disabled.Add(reader);
                }
            }
            catch
            {
            }

            return disabled;
        }

        private static bool ReadSimulateOpcSps()
        {
            if (IsProductionProfile)
            {
                return false;
            }

            try
            {
                var value = BaseXml.Value?.Root?
                    .Element("SPS")?
                    .Element("SimulateOpc")?
                    .Value?
                    .Trim();

                return !string.Equals(value, "false", StringComparison.OrdinalIgnoreCase) &&
                       !string.Equals(value, "0", StringComparison.OrdinalIgnoreCase) &&
                       !string.Equals(value, "no", StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return true;
            }
        }
    }
}
