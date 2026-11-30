using WaterNetworkMonitoring.Models;

namespace WaterNetworkMonitoring.Services
{
    // Checks for lower flow and higher water level that can mean cleaning is needed.
    internal static class WasteWaterMaintenance
    {
        private const int ReferenceDays = 7;
        private const int RecentHours = 12;
        private const int RequiredReadings = 3;
        private const int MinimumReferenceReadings = 3;
        private const decimal MaximumFlowRatio = 0.60m;
        private const decimal MinimumLevelRiseMetres = 0.15m;

        internal sealed record Alert(int LoggerId, decimal FlowDropPercent,
            decimal ExtraLevelMetres, DateTime TakenAt);

        // Checks the reading history of each wastewater logger separately.
        public static List<Alert> FindAlerts(IEnumerable<WasteWaterReading> readings)
        {
            var alerts = new List<Alert>();
            foreach (var group in readings.GroupBy(reading => reading.LoggerId))
            {
                var history = group.OrderBy(reading => reading.TakenAt).ToArray();
                var alert = FindAlert(group.Key, history);
                if (alert != null) alerts.Add(alert);
            }
            return alerts;
        }

        // Compares the last three dry readings with the normal readings.
        private static Alert? FindAlert(int loggerId, WasteWaterReading[] history)
        {
            // Assumes the first seven days are normal and leaves rainy readings out.
            var referenceEnd = history[0].TakenAt.AddDays(ReferenceDays);
            var reference = history.Where(reading => reading.TakenAt < referenceEnd && !reading.IsRaining).ToArray();
            // Selects dry readings from the latest 12 hours.
            var recentStart = history[^1].TakenAt.AddHours(-RecentHours);
            var recent = history.Where(reading => reading.TakenAt >= referenceEnd && !reading.IsRaining &&
                reading.TakenAt > recentStart).TakeLast(RequiredReadings).ToArray();
            if (recent.Length < RequiredReadings) return null;

            var changes = new List<(decimal Drop, decimal Rise)>();
            foreach (var reading in recent)
            {
                var change = CompareWithReference(reading, reference);
                if (change == null) return null;
                changes.Add(change.Value);
            }
            // Adds a warning only when all three readings show both changes.
            return new Alert(loggerId, changes.Average(change => change.Drop),
                changes.Average(change => change.Rise), recent[^1].TakenAt);
        }

        // Checks the flow and water level against normal values from the same time of day.
        private static (decimal Drop, decimal Rise)? CompareWithReference(
            WasteWaterReading reading, WasteWaterReading[] reference)
        {
            // Compares the same hour and minute because flow normally changes during the day.
            var normal = reference.Where(row => row.TakenAt.Hour == reading.TakenAt.Hour &&
                row.TakenAt.Minute == reading.TakenAt.Minute).ToArray();
            if (normal.Length < MinimumReferenceReadings) return null;

            decimal normalFlow = Median(normal.Select(row => row.FlowM3PerHour));
            decimal normalLevel = Median(normal.Select(row => row.WaterLevelMetres));
            if (normalFlow <= 0) return null;
            // Requires flow at 60% or less of normal and water level at least 15 cm higher.
            if (reading.FlowM3PerHour > normalFlow * MaximumFlowRatio) return null;
            if (reading.WaterLevelMetres < normalLevel + MinimumLevelRiseMetres) return null;

            decimal drop = (1 - reading.FlowM3PerHour / normalFlow) * 100;
            decimal rise = reading.WaterLevelMetres - normalLevel;
            return (drop, rise);
        }

        // Sorts the values and finds the middle value, or the average of the two middle ones.
        private static decimal Median(IEnumerable<decimal> values)
        {
            var sorted = values.OrderBy(value => value).ToArray();
            int middle = sorted.Length / 2;
            if (sorted.Length % 2 == 0)
                return (sorted[middle - 1] + sorted[middle]) / 2;
            return sorted[middle];
        }
    }
}
