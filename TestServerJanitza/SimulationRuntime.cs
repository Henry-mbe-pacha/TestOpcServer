namespace TestServerJanitza
{
    sealed class SimulationRuntime
    {
        public bool OpcReady { get; set; }
        public WptSimulationHost Wpt { get; } = new();
        public AptoolCameraSimulationHost AptoolCamera { get; } = new();
        public AoiSimulationHost Aoi { get; } = new();
        public RfidSimulationHost Rfid { get; } = new();
    }
}
