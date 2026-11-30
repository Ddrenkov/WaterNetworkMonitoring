using Microsoft.EntityFrameworkCore;
using WaterNetworkMonitoring.Models;

namespace WaterNetworkMonitoring.Data
{
    public class AppDbContext : DbContext
    {
        public DbSet<Account> Accounts { get; set; }
        public DbSet<WaterMeter> WaterMeters { get; set; }
        public DbSet<PressureLogger> Loggers { get; set; }
        public DbSet<LoggerReading> LoggerReadings { get; set; }
        public DbSet<WaterMeterReading> WaterMeterReadings { get; set; }
        public DbSet<Repair> Repairs { get; set; }
        public DbSet<WasteWaterReading> WasteWaterReadings { get; set; }

        public AppDbContext() { }

        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        // Selects the SQL Server connection for the application.
        // Keeps the existing connection when one is already given.
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (optionsBuilder.IsConfigured) return;
            optionsBuilder.UseSqlServer(Environment.GetEnvironmentVariable("WATERNETWORK_CONNECTION_STRING") ??
                @"Server=DenislavPC\MSSQLSERVER01;
                  Database=WaterNetworkDB;
                  Trusted_Connection=True;
                  TrustServerCertificate=True;"
            );
        }

        // Sets the database rules and connections between the tables.
        // Adds the starting records from the seeds to Entity Framework.
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // A username and an email must each be unique, so two accounts cannot share them.
            modelBuilder.Entity<Account>()
                .HasIndex(a => a.Username)
                .IsUnique();

            modelBuilder.Entity<Account>()
                .HasIndex(a => a.Email)
                .IsUnique();

            var repairs = modelBuilder.Entity<Repair>();
            repairs.ToTable("Repairs", table => table.HasCheckConstraint("CK_Repairs_WaterSystem",
                "[WaterSystem] IN ('CleanWater', 'Wastewater')"));
            repairs.Property(r => r.Date).HasColumnType("datetime2(2)");
            repairs.Property(r => r.Place).HasMaxLength(200).IsRequired();
            repairs.Property(r => r.WaterSystem).HasConversion<string>().HasMaxLength(20).IsRequired();
            repairs.HasIndex(r => new { r.WaterSystem, r.Date });
            // Includes the repair record in the starting database data.
            repairs.HasData(SepNovSeed.GetRepairs());

            var meters = modelBuilder.Entity<WaterMeter>();
            // These rules allow six-digit meter IDs, positive map numbers and eight-digit counter readings.
            meters.ToTable("WaterMeters", table =>
            {
                table.HasCheckConstraint("CK_WaterMeters_SixDigitId", "[Id] BETWEEN 100000 AND 999999");
                table.HasCheckConstraint("CK_WaterMeters_MapNumber", "[MapNumber] > 0");
                table.HasCheckConstraint("CK_WaterMeters_Reading",
                    "LEN([Reading]) = 8 AND [Reading] COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^0-9]%'");
            });
            meters.Property(m => m.Id).UseIdentityColumn(100001, 1);
            meters.Property(r => r.TakenAt).HasColumnType("datetime2(0)");
            meters.HasIndex(m => m.MapNumber).IsUnique();
            meters.Property(m => m.Reading).HasMaxLength(8).IsFixedLength().IsUnicode(false).IsRequired();
            var seedMeters = ZapadWaterMeterSeed.GetReadings();
            // Assigns each starting meter to its branch logger before adding it to the database model.
            foreach (var meter in seedMeters) meter.LoggerId = ZapadFourLoggerSeed.LoggerForMeter(meter.Id);
            meters.HasData(seedMeters);
            meters.HasOne(m => m.Logger).WithMany(l => l.WaterMeters).HasForeignKey(m => m.LoggerId)
                .OnDelete(DeleteBehavior.Restrict);

            var loggers = modelBuilder.Entity<PressureLogger>();
            loggers.ToTable("Loggers", table =>
            {
                table.HasCheckConstraint("CK_Loggers_SixDigitId", "[Id] BETWEEN 100000 AND 999999");
                table.HasCheckConstraint("CK_Loggers_WaterSystem", "[WaterSystem] IN ('CleanWater', 'Wastewater')");
            });
            loggers.Property(l => l.Id).ValueGeneratedNever();
            loggers.Property(l => l.Name).HasMaxLength(100).IsRequired();
            loggers.Property(l => l.ZoneName).HasMaxLength(50).IsRequired();
            loggers.Property(l => l.WaterSystem).HasConversion<string>().HasMaxLength(20)
                .HasDefaultValue(WaterSystem.CleanWater).IsRequired();
            loggers.HasData(WasteWaterSepSeed.GetLoggers());
            // Connects branch loggers to their parent logger and allows a link to a supplied meter.
            loggers.HasOne(l => l.ParentLogger).WithMany().HasForeignKey(l => l.ParentLoggerId)
                .OnDelete(DeleteBehavior.Restrict);
            loggers.HasOne(l => l.SuppliedWaterMeter).WithMany().HasForeignKey(l => l.SuppliedWaterMeterId)
                .OnDelete(DeleteBehavior.Restrict);

            var loggerReadings = modelBuilder.Entity<LoggerReading>();
            loggerReadings.Property(r => r.TakenAt).HasColumnType("datetime2(0)");
            loggerReadings.ToTable("LoggerReadings", table =>
            {
                table.HasCheckConstraint("CK_LoggerReadings_Flow", "[FlowM3PerHour] >= 0");
                table.HasCheckConstraint("CK_LoggerReadings_Pressure", "[PressureBar] >= 0");
            });
            loggerReadings.Property(r => r.FlowM3PerHour).HasPrecision(12, 3);
            loggerReadings.Property(r => r.PressureBar).HasPrecision(6, 3);
            // A logger cannot have two clean-water readings at the same time.
            loggerReadings.HasIndex(r => new { r.LoggerId, r.TakenAt }).IsUnique();
            loggerReadings.HasOne(r => r.Logger).WithMany().HasForeignKey(r => r.LoggerId)
                .OnDelete(DeleteBehavior.Restrict);

            var wasteReadings = modelBuilder.Entity<WasteWaterReading>();
            wasteReadings.Property(r => r.TakenAt).HasColumnType("datetime2(0)");
            wasteReadings.ToTable("WasteWaterReadings", table =>
            {
                table.HasCheckConstraint("CK_WasteWaterReadings_Flow", "[FlowM3PerHour] >= 0");
                table.HasCheckConstraint("CK_WasteWaterReadings_Level", "[WaterLevelMetres] >= 0");
                table.HasCheckConstraint("CK_WasteWaterReadings_Rain", "[Rain] IN ('Yes', 'No')");
            });
            wasteReadings.Property(r => r.FlowM3PerHour).HasPrecision(12, 3);
            wasteReadings.Property(r => r.WaterLevelMetres).HasPrecision(6, 3);
            // Stores the rain value as Yes or No in SQL Server.
            wasteReadings.Property(r => r.IsRaining).HasColumnName("Rain")
                .HasConversion(value => value ? "Yes" : "No", value => value == "Yes")
                .HasColumnType("varchar(3)").HasMaxLength(3).IsUnicode(false).HasDefaultValue(false);
            wasteReadings.HasIndex(r => new { r.LoggerId, r.TakenAt }).IsUnique();
            wasteReadings.HasOne(r => r.Logger).WithMany().HasForeignKey(r => r.LoggerId)
                .OnDelete(DeleteBehavior.Restrict);

            var meterReadings = modelBuilder.Entity<WaterMeterReading>();
            meterReadings.Property(r => r.TakenAt).HasColumnType("datetime2(0)");
            meterReadings.ToTable("WaterMeterReadings", table =>
                table.HasCheckConstraint("CK_WaterMeterReadings_Reading",
                    "LEN([Reading]) = 8 AND [Reading] COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^0-9]%'"));
            meterReadings.Property(r => r.Reading).HasMaxLength(8).IsFixedLength().IsUnicode(false).IsRequired();
            // Each meter can have only one history reading for the same date and time.
            meterReadings.HasIndex(r => new { r.WaterMeterId, r.TakenAt }).IsUnique();
            meterReadings.HasOne(r => r.WaterMeter).WithMany().HasForeignKey(r => r.WaterMeterId)
                .OnDelete(DeleteBehavior.Restrict);
        }

    }
}
