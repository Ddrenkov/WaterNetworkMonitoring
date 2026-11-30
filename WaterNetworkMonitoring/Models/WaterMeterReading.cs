namespace WaterNetworkMonitoring.Models
{
    public class WaterMeterReading
    {
        // Stores one water meter reading and its date and time.
        // Records the total water used in litres; two readings are compared to find consumption.

        public long Id { get; set; }
        public int WaterMeterId { get; set; }
        // Stores the total litres as eight digits, not the water used in one period.
        public string Reading { get; set; } = "00000000";
        public DateTime TakenAt { get; set; }
        public bool IsSimulated { get; set; }
        public WaterMeter WaterMeter { get; set; } = null!;
    }
}
