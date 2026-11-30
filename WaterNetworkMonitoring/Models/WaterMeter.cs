using System;

namespace WaterNetworkMonitoring.Models
{
    public class WaterMeter
    {
        // Stores the water meter details, its building number on the map and a counter reading.
        // Includes the logger that supplies water to the meter.

        public int Id { get; set; }
        public int MapNumber { get; set; }
        public string Reading { get; set; } = "00000000";
        public DateTime TakenAt { get; set; }
        public int? LoggerId { get; set; }
        public PressureLogger? Logger { get; set; }
    }
}
