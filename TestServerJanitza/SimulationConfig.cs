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

        public string CameraName => string.IsNullOrWhiteSpace(Extension)
            ? StationName
            : $"{StationName}={Extension}";
    }

    sealed class AoiStationConfig
    {
        public string StationName { get; init; } = "";
        public string Result { get; init; } = "OK";
        public int ResponseDelayMs { get; init; } = 1000;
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

        public static IReadOnlySet<string> DisabledWptStations { get; } =
            LoadDisabledWptStations();

        public static IReadOnlySet<string> DisabledRfidReaders { get; } =
            LoadDisabledRfidReaders();

        public static bool SimulateOpcSps { get; } = ReadSimulateOpcSps();

        public static IReadOnlyList<AptoolCameraStationConfig> AptoolCameraStations { get; } =
            LoadAptoolCameraStations();

        public static IReadOnlyList<SmSerialPortConfig> SmSerialPorts { get; } =
            LoadSmSerialPorts();

        public static readonly IReadOnlyList<string> WpStations = new[]
        {
            "T1L1L_WPL1", "T1L1L_WPL2", "T1L1L_WPL3", "T1L1L_WPL4",
            "T2L1R_WPL1", "T2L1R_WPL2", "T2L1R_WPL3", "T2L1R_WPL4"
        };

        public static readonly IReadOnlyList<string> IvpStations = new[]
        {
            "T1L1M_IVPM1", "T2L1M_IVPM1"
        };

        public static IReadOnlyList<string> WptStations { get; } =
            WpStations.Concat(IvpStations)
                .Where(name => !DisabledWptStations.Contains(name))
                .ToArray();

        public static readonly IReadOnlyList<string> AoiStations = new[]
        {
            "T1L0M_AOIM1", "T2L0M_AOIM1"
        };

        public static IReadOnlyList<(string Name, string Host, int Port)> AoiTcpEndpoints => new[]
        {
            ("T1L0M_AOIM1", SimBindIp, 4900),
            ("T2L0M_AOIM1", SimBindIp, 4901)
        };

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

            foreach (var station in ReadDisabledStationsFromBaseXml())
            {
                disabled.Add(station);
            }

            foreach (var station in ParseDisabledStations(Environment.GetEnvironmentVariable("JANITZA_WPT_DISABLED")))
            {
                disabled.Add(station);
            }

            if (IsWpAptoolProfile)
            {
                disabled.Add(WpAptoolStationName);
            }

            if (IsIvpProfile)
            {
                disabled.Add(IvpAptoolStationName);
            }

            if (IsAoiAptoolProfile)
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

        private static AoiSimulationMode ReadAoiMode()
        {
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

            return AoiStations.Select(name => new AoiStationConfig { StationName = name }).ToArray();
        }

        private static AoiStationConfig? ParseAoiStation(XElement element)
        {
            string stationName = (string?)element.Attribute("Name") ?? "";
            if (string.IsNullOrWhiteSpace(stationName))
            {
                return null;
            }

            string result = (string?)element.Attribute("Result") ?? "OK";
            int responseDelayMs = (int?)element.Attribute("ResponseDelayMs") ?? 1000;

            return new AoiStationConfig
            {
                StationName = stationName.Trim(),
                Result = result.Trim(),
                ResponseDelayMs = responseDelayMs
            };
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
                AoiResult = aoiResult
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
