using System.Globalization;
using WaterNetworkMonitoring.Models;

namespace WaterNetworkMonitoring.Data
{
    internal static class SepNovSeed
    {
        internal static readonly DateTime SeptemberStart = new DateTime(2026, 9, 1);
        internal static readonly DateTime OctoberStart = new DateTime(2026, 10, 1);
        internal static readonly DateTime NovemberStart = new DateTime(2026, 11, 1);
        internal static readonly DateTime DecemberStart = new DateTime(2026, 12, 1);

        private const int InletLoggerId = 200001;
        private const int BranchLoggerId = 200002;
        private const int NorthLoggerId = 200003;
        private const int SouthLoggerId = 200004;
        private const int SkaptoparaMeterId = 100058;

        // ID, normal pressure, pressure reduction per m3/h, small pressure variation.
        private sealed record LoggerSettings(int Id, decimal Pressure, decimal PressurePerFlow, bool VaryPressure);
        private static readonly LoggerSettings[] LoggerProfiles =
        {
            new(InletLoggerId,  4.5m, 0.0125m, true),
            new(BranchLoggerId, 4.1m, 0.1m,    true),
            new(NorthLoggerId,  4.3m, 0.005m,  false),
            new(SouthLoggerId,  4.3m, 0.005m,  false)
        };

        internal sealed record SampleData(List<LoggerReading> LoggerReadings, List<WaterMeterReading> MeterReadings);

        // Adds the clean-water repair at Skaptopara on 31 October.
        internal static Repair[] GetRepairs()
        {
            return new[]
            {
                new Repair
                {
                    Id = 1,
                    Date = new DateTime(2026, 10, 31, 18, 0, 0),
                    Place = "Zapad - Skaptopara supply branch",
                    WaterSystem = WaterSystem.CleanWater
                }
            };
        }

        // Creates normal clean-water readings for September and November.
        // Updates the October logger readings after the repair.
        internal static SampleData Generate()
        {
            // Creates the counters and groups the readings for each meter.
            var allMeterReadings = CreateMeterReadings(out var skaptoparaUsage);
            var meterHistories = GroupMeterReadings(allMeterReadings);

            // Creates the two months without an added clean-water leak.
            var loggerReadings = new List<LoggerReading>();
            AddMonthReadings(loggerReadings, SeptemberStart, skaptoparaUsage, meterHistories);
            AddMonthReadings(loggerReadings, NovemberStart, skaptoparaUsage, meterHistories);

            // Returns the readings to normal after the saved repair time.
            AddReadingsAfterRepair(loggerReadings);

            // Leaves October meter readings to the October seed.
            var meterReadings = new List<WaterMeterReading>();
            foreach (var reading in allMeterReadings)
            {
                if (reading.TakenAt < OctoberStart || reading.TakenAt >= NovemberStart)
                    meterReadings.Add(reading);
            }
            return new SampleData(loggerReadings, meterReadings);
        }

        // Creates meter counters that continue across the months.
        // Adds water use every 15 minutes and saves meter readings at the planned times.
        private static List<WaterMeterReading> CreateMeterReadings(out Dictionary<DateTime, int> skaptoparaUsage)
        {
            var readings = new List<WaterMeterReading>();
            skaptoparaUsage = new Dictionary<DateTime, int>();
            var firstDay = new DateOnly(2026, 8, 31);
            var lastDay = new DateOnly(2026, 12, 1);

            foreach (var profile in ZapadOctober2026Seed.Profiles)
            {
                int counter = GetStartingCounter(profile, firstDay);
                int firstHour = 6;
                if (profile.MapNumber % 2 == 0 && profile.Id != SkaptoparaMeterId)
                    firstHour = 2;

                for (var day = firstDay; day <= lastDay; day = day.AddDays(1))
                {
                    var dayStart = day.ToDateTime(TimeOnly.MinValue);
                    var usage = ZapadOctober2026Seed.CreateDailyUsage(profile, day);

                    for (int slot = 0; slot < usage.Length; slot++)
                    {
                        var time = dayStart.AddMinutes((slot + 1) * 15);
                        if (time > DecemberStart.AddHours(6)) break;

                        // Increases the counter with the water used, even between saved readings.
                        counter += usage[slot];
                        if (profile.Id == SkaptoparaMeterId)
                            skaptoparaUsage[time] = usage[slot];

                        bool scheduled = time.Minute == 0 &&
                            (time.Hour == firstHour || time.Hour == firstHour + 12);
                        bool snapshot = time == ZapadOctober2026Seed.SnapshotAt;
                        // Keeps only the twice-daily readings and the extra reading at the final saved date.
                        if (!scheduled && !snapshot) continue;

                        string reading = counter.ToString("D8", CultureInfo.InvariantCulture);
                        if (reading.Length != 8 || reading[0] == '-')
                            throw new InvalidOperationException("Sample counters must fit eight digits.");

                        readings.Add(new WaterMeterReading
                        {
                            WaterMeterId = profile.Id,
                            Reading = reading,
                            TakenAt = time,
                            IsSimulated = true
                        });
                    }
                }
            }
            return readings.OrderBy(r => r.TakenAt).ThenBy(r => r.WaterMeterId).ToList();
        }

        // Counts backwards from October so September ends with the correct counter.
        private static int GetStartingCounter(ZapadOctober2026Seed.MeterProfile profile, DateOnly firstDay)
        {
            // Counts backwards from October's starting counter so the months join correctly.
            int counter = 500000 + profile.MapNumber * 10000;
            for (var day = firstDay; day < new DateOnly(2026, 9, 30); day = day.AddDays(1))
            {
                foreach (int litres in ZapadOctober2026Seed.CreateDailyUsage(profile, day))
                    counter -= litres;
            }
            return counter;
        }

        // Groups the readings for each meter to use its own history.
        private static Dictionary<int, List<WaterMeterReading>> GroupMeterReadings(List<WaterMeterReading> readings)
        {
            var histories = new Dictionary<int, List<WaterMeterReading>>();
            foreach (var reading in readings)
            {
                if (!histories.ContainsKey(reading.WaterMeterId))
                    histories[reading.WaterMeterId] = new List<WaterMeterReading>();

                histories[reading.WaterMeterId].Add(reading);
            }
            return histories;
        }

        // Creates one reading every 15 minutes for each clean-water logger.
        // The inlet flow is the sum of the three branches, without an added leak.
        private static void AddMonthReadings(List<LoggerReading> readings, DateTime monthStart,
            Dictionary<DateTime, int> skaptoparaUsage, Dictionary<int, List<WaterMeterReading>> histories)
        {
            var monthEnd = monthStart.AddMonths(1);
            for (var time = monthStart.AddMinutes(15); time <= monthEnd; time = time.AddMinutes(15))
            {
                decimal branchFlow = skaptoparaUsage[time] * 0.004m;
                decimal northFlow = Flow(NorthLoggerId, histories, time);
                decimal southFlow = Flow(SouthLoggerId, histories, time);
                decimal inletFlow = branchFlow + northFlow + southFlow;

                decimal[] flows = { inletFlow, branchFlow, northFlow, southFlow };
                decimal variation = ZapadOctober2026Seed.PressureVariation(time);
                for (int i = 0; i < LoggerProfiles.Length; i++)
                {
                    var logger = LoggerProfiles[i];
                    decimal pressure = logger.Pressure - flows[i] * logger.PressurePerFlow;
                    if (logger.VaryPressure) pressure += variation;

                    readings.Add(new LoggerReading
                    {
                        LoggerId = logger.Id,
                        TakenAt = time,
                        FlowM3PerHour = flows[i],
                        PressureBar = decimal.Round(pressure, 3),
                        IsSimulated = true
                    });
                }
            }
        }

        // Removes the extra 500 L/h from L1 and L2 after the repair.
        // Restores their normal pressure.
        private static void AddReadingsAfterRepair(List<LoggerReading> readings)
        {
            var repairTime = GetRepairs().Single(r => r.WaterSystem == WaterSystem.CleanWater).Date;
            foreach (var old in ZapadFourLoggerSeed.GenerateReadings())
            {
                if (old.LoggerId != InletLoggerId && old.LoggerId != BranchLoggerId) continue;
                if (old.TakenAt <= repairTime || old.TakenAt > NovemberStart) continue;

                decimal restoredPressure = 0.45m;
                if (old.LoggerId == InletLoggerId) restoredPressure = 0.12m;

                readings.Add(new LoggerReading
                {
                    LoggerId = old.LoggerId,
                    TakenAt = old.TakenAt,
                    FlowM3PerHour = old.FlowM3PerHour - 0.5m,
                    PressureBar = decimal.Round(old.PressureBar + restoredPressure, 3),
                    IsSimulated = true
                });
            }
        }

        // Adds the water used by the meters in this branch during the previous 15 minutes.
        // Converts the total from litres to flow in cubic metres per hour.
        private static decimal Flow(int loggerId, Dictionary<int, List<WaterMeterReading>> histories, DateTime time)
        {
            decimal litres = 0;
            foreach (var history in histories)
            {
                if (ZapadFourLoggerSeed.LoggerForMeter(history.Key) != loggerId) continue;

                decimal before = ZapadFourLoggerSeed.CounterAt(history.Value, time.AddMinutes(-15));
                decimal after = ZapadFourLoggerSeed.CounterAt(history.Value, time);
                litres += after - before;
            }
            // Multiplying litres from 15 minutes by 0.004 gives flow in cubic metres per hour.
            return decimal.Round(litres * 0.004m, 3);
        }

    }
}
