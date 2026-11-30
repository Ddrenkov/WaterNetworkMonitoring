namespace WaterNetworkMonitoring.Models
{
    public enum WaterSystem
    {
        CleanWater,
        Wastewater
    }

    public class Repair
    {
        // Stores the date and place of a repair.
        // Saves whether the repair is for clean water or wastewater.

        public int Id { get; set; }
        public DateTime Date { get; set; }
        public string Place { get; set; } = string.Empty;
        public WaterSystem WaterSystem { get; set; }
    }
}
