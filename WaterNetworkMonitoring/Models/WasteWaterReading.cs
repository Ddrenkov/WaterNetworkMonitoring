namespace WaterNetworkMonitoring.Models
{
    public class WasteWaterReading
    {
        // Stores one wastewater reading with flow, water level and time.
        // Records whether rain occurs during the previous two hours.

        public long Id { get; set; }
        public int LoggerId { get; set; }
        public DateTime TakenAt { get; set; }
        // Stores the average flow for the previous two hours.
        public decimal FlowM3PerHour { get; set; }
        public decimal WaterLevelMetres { get; set; }
        // Shows whether rain occurs during any part of the previous two-hour period.
        public bool IsRaining { get; set; }
        public bool IsSimulated { get; set; }
        public PressureLogger Logger { get; set; } = null!;
    }
}
