namespace WaterNetworkMonitoring.Models
{
    public class LoggerReading
    {
        // Stores one clean-water reading from a logger.
        // Includes the flow for the previous 15 minutes, pressure and the reading time.

        public long Id { get; set; }
        public int LoggerId { get; set; }
        public DateTime TakenAt { get; set; }
        // Stores the average flow for the previous 15 minutes in cubic metres per hour.
        public decimal FlowM3PerHour { get; set; }
        public decimal PressureBar { get; set; }
        public bool IsSimulated { get; set; }
        public PressureLogger Logger { get; set; } = null!;
    }
}
