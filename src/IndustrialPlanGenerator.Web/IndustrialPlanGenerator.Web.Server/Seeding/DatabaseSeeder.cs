using IndustrialPlanGenerator.Data.Postgres;
using IndustrialPlanGenerator.Domain.Entities;
using IndustrialPlanGenerator.Domain.Enums;
using IndustrialPlanGenerator.Domain.Telemetry;
using IndustrialPlanGenerator.Domain.Repositories;
using IndustrialPlanGenerator.Services.Auth;
using Microsoft.EntityFrameworkCore;

namespace IndustrialPlanGenerator.Web.Server.Seeding;

public sealed class DatabaseSeeder : IDatabaseSeeder
{
    private readonly IServiceProvider _services;
    private readonly ILogger<DatabaseSeeder> _logger;

    // Fixed seed user IDs for consistency across environments
    private static readonly Guid AdminUserId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid TechnicianUserId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid OperatorUserId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly Guid PlantManagerUserId = Guid.Parse("44444444-4444-4444-4444-444444444444");
    private static readonly Guid ShiftMorningId = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee");
    private static readonly Guid ShiftAfternoonId = Guid.Parse("ffffffff-ffff-ffff-ffff-ffffffffffff");
    private static readonly Guid ShiftNightId = Guid.Parse("00000000-0000-0000-0000-000000000001");
    private static readonly Guid Line1Id = Guid.Parse("11111111-2222-3333-4444-555555555555");
    private static readonly Guid Line2Id = Guid.Parse("22222222-3333-4444-5555-666666666666");
    private static readonly Guid SupportTechUserId = Guid.Parse("55555555-5555-5555-5555-555555555555");

    // Equipment System IDs
    private static readonly Guid EqSys1Id = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid EqSys2Id = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid EqSys3Id = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
    private static readonly Guid EqSys4Id = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
    private static readonly Guid EqSys5Id = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee");

    // Sensor IDs
    private static readonly Guid Sensor1Id = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid Sensor2Id = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid Sensor3Id = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly Guid Sensor4Id = Guid.Parse("44444444-4444-4444-4444-444444444444");
    private static readonly Guid Sensor5Id = Guid.Parse("55555555-5555-5555-5555-555555555555");
    private static readonly Guid Sensor6Id = Guid.Parse("66666666-6666-6666-6666-666666666666");
    private static readonly Guid Sensor7Id = Guid.Parse("77777777-7777-7777-7777-777777777777");
    private static readonly Guid Sensor8Id = Guid.Parse("88888888-8888-8888-8888-888888888888");
    private static readonly Guid Sensor9Id = Guid.Parse("99999999-9999-9999-9999-999999999999");
    private static readonly Guid Sensor10Id = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
    private static readonly Guid Sensor11Id = Guid.Parse("bbbbbbbb-cccc-dddd-eeee-ffffffffffff");

    public DatabaseSeeder(IServiceProvider services, ILogger<DatabaseSeeder> logger)
    {
        _services = services;
        _logger = logger;
    }

    // Sensor Reading IDs for deterministic seeding
    private static readonly Guid SensorReading1Id = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
    private static readonly Guid SensorReading2Id = Guid.Parse("bbbbbbbb-cccc-dddd-eeee-ffffffffffff");
    private static readonly Guid SensorReading3Id = Guid.Parse("cccccccc-dddd-eeee-ffff-aaaaaaaaaaaa");
    private static readonly Guid SensorReading4Id = Guid.Parse("dddddddd-eeee-ffff-aaaa-bbbbbbbbbbbb");
    private static readonly Guid SensorReading5Id = Guid.Parse("eeeeeeee-ffff-aaaa-bbbb-cccccccccccc");
    private static readonly Guid SensorReading6Id = Guid.Parse("ffffffff-aaaa-bbbb-cccc-dddddddddddd");

    public async Task SeedAsync(CancellationToken ct = default)
    {
        using var scope = _services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        var sensorReadingRepo = scope.ServiceProvider.GetRequiredService<ISensorReadingRepository>();

        // Ensure database is created and migrations applied
        await context.Database.MigrateAsync(ct);

        // Seed in dependency order
        await SeedShiftsAsync(context, ct);
        await SeedLinesAsync(context, ct);
        await SeedUsersAndRolesAsync(context, hasher, ct);
        await SeedTechnicianLinesAsync(context, ct);
        await SeedOperatorLinesAsync(context, ct);

        await context.SaveChangesAsync(ct);

        // Seed sensor readings (MongoDB)
        await SeedSensorReadingsAsync(sensorReadingRepo, ct);

        _logger.LogInformation("Database seeding completed");
    }

    private static async Task SeedShiftsAsync(AppDbContext context, CancellationToken ct)
    {
        if (await context.Shifts.AnyAsync(ct)) return;

        var shifts = new[]
        {
            new Shift { Id = ShiftMorningId, Name = "Morning", Schedule = "06:00-14:00", Operators = new List<Operator>() },
            new Shift { Id = ShiftAfternoonId, Name = "Afternoon", Schedule = "14:00-22:00", Operators = new List<Operator>() },
            new Shift { Id = ShiftNightId, Name = "Night", Schedule = "22:00-06:00", Operators = new List<Operator>() }
        };
        await context.Shifts.AddRangeAsync(shifts, ct);
    }

    private static async Task SeedLinesAsync(AppDbContext context, CancellationToken ct)
    {
        if (await context.ProductionLines.AnyAsync(ct)) return;

        var lines = new[]
        {
            new ProductionLine
            {
                Id = Line1Id,
                Name = "Line A - Assembly",
                ProductiveProcess = "Automotive assembly line",
                EquipmentSystems = new List<EquipmentSystem>(),
                TechnicianLines = new List<TechnicianLine>(),
                Operators = new List<OperatorLine>(),
                MaintenancePlans = new List<MaintenancePlan>()
            },
            new ProductionLine
            {
                Id = Line2Id,
                Name = "Line B - Packaging",
                ProductiveProcess = "Product packaging and labeling",
                EquipmentSystems = new List<EquipmentSystem>(),
                TechnicianLines = new List<TechnicianLine>(),
                Operators = new List<OperatorLine>(),
                MaintenancePlans = new List<MaintenancePlan>()
            }
        };
        await context.ProductionLines.AddRangeAsync(lines, ct);
    }

    private static async Task SeedUsersAndRolesAsync(AppDbContext context, IPasswordHasher hasher, CancellationToken ct)
    {
        if (await context.Users.AnyAsync(ct)) return;

        var password = "Test123!";
        var passwordHash = hasher.Hash(password);

        var users = new[]
        {
            // Administrator
            new User
            {
                Id = AdminUserId,
                Name = "admin",
                Role = UserRole.Administrator,
                Credentials = passwordHash
            },
            // Technician
            new User
            {
                Id = TechnicianUserId,
                Name = "technician",
                Role = UserRole.Technician,
                Credentials = passwordHash
            },
            // Operator
            new User
            {
                Id = OperatorUserId,
                Name = "operator",
                Role = UserRole.Operator,
                Credentials = passwordHash
            },
            // Plant Manager
            new User
            {
                Id = PlantManagerUserId,
                Name = "plantmanager",
                Role = UserRole.PlantManager,
                Credentials = passwordHash
            },
            // Support Technician
            new User
            {
                Id = SupportTechUserId,
                Name = "supporttech",
                Role = UserRole.Technician,
                Credentials = passwordHash
            }
        };

        await context.Users.AddRangeAsync(users, ct);

        // Subtype entities (shared PK with User)
        await context.Administrators.AddAsync(new Administrator
        {
            Id = AdminUserId
        }, ct);

        await context.Technicians.AddAsync(new Technician
        {
            Id = TechnicianUserId,
            Specialty = "Mechanical maintenance",
            Lines = new List<TechnicianLine>(),
            MaintenancePlans = new List<MaintenancePlan>(),
            MaintenanceTasks = new List<MaintenanceTask>(),
            ReinspectionRequests = new List<ReinspectionRequest>()
        }, ct);

        await context.PlantManagers.AddAsync(new PlantManager
        {
            Id = PlantManagerUserId,
            PlanValidations = new List<PlanValidation>()
        }, ct);

        await context.Operators.AddAsync(new Operator
        {
            Id = OperatorUserId,
            Age = 30,
            ShiftId = ShiftMorningId,
            Shift = null!, // Will be set by FK
            Lines = new List<OperatorLine>(),
            Plans = new List<PlanAssignment>(),
            ReinspectionRequests = new List<ReinspectionRequest>()
        }, ct);

        await context.Technicians.AddAsync(new Technician
        {
            Id = SupportTechUserId,
            Specialty = "Electrical systems",
            Lines = new List<TechnicianLine>(),
            MaintenancePlans = new List<MaintenancePlan>(),
            MaintenanceTasks = new List<MaintenanceTask>(),
            ReinspectionRequests = new List<ReinspectionRequest>()
        }, ct);
    }

    private static async Task SeedTechnicianLinesAsync(AppDbContext context, CancellationToken ct)
    {
        if (await context.TechnicianLines.AnyAsync(ct)) return;

        var techLines = new[]
        {
            new TechnicianLine
            {
                TechnicianId = TechnicianUserId,
                LineId = Line1Id,
                Permission = TechnicianPermission.Generate,
                Technician = null!,
                Line = null!
            },
            new TechnicianLine
            {
                TechnicianId = TechnicianUserId,
                LineId = Line2Id,
                Permission = TechnicianPermission.Validate,
                Technician = null!,
                Line = null!
            },
            new TechnicianLine
            {
                TechnicianId = SupportTechUserId,
                LineId = Line1Id,
                Permission = TechnicianPermission.Generate,
                Technician = null!,
                Line = null!
            }
        };
        await context.TechnicianLines.AddRangeAsync(techLines, ct);
    }

    private static async Task SeedOperatorLinesAsync(AppDbContext context, CancellationToken ct)
    {
        if (await context.OperatorLines.AnyAsync(ct)) return;

        var opLines = new[]
        {
            new OperatorLine
            {
                OperatorId = OperatorUserId,
                LineId = Line1Id,
                Operator = null!,
                Line = null!
            },
            new OperatorLine
            {
                OperatorId = OperatorUserId,
                LineId = Line2Id,
                Operator = null!,
                Line = null!
            }
        };
        await context.OperatorLines.AddRangeAsync(opLines, ct);
    }

    // ======================= Telemetry Seed =======================

    private async Task SeedSensorReadingsAsync(ISensorReadingRepository repo, CancellationToken ct)
    {
        var endTime = DateTime.UtcNow;
        var startTime = DateTime.UtcNow.AddDays(-1); // Exactly 24 hours ago

        // 24 hours = 86400 seconds, 20-second intervals = 4320 readings per sensor
        const int readingsPerSensor = 4320;
        const int intervalSeconds = 20;

        var readings = new List<SensorReading>();

        // All 11 sensors with their configurations
        var sensorConfigs = new[]
        {
            new { SensorId = Sensor1Id, EquipmentId = EqSys1Id, LineId = Line1Id, Type = SensorType.Pressure, BaseValue = 120.0, Variance = 10.0 },
            new { SensorId = Sensor2Id, EquipmentId = EqSys1Id, LineId = Line1Id, Type = SensorType.Temperature, BaseValue = 45.0, Variance = 5.0 },
            new { SensorId = Sensor3Id, EquipmentId = EqSys1Id, LineId = Line1Id, Type = SensorType.Vibration, BaseValue = 2.0, Variance = 1.0 },
            new { SensorId = Sensor4Id, EquipmentId = EqSys2Id, LineId = Line1Id, Type = SensorType.Pressure, BaseValue = 50.0, Variance = 5.0 },
            new { SensorId = Sensor5Id, EquipmentId = EqSys2Id, LineId = Line1Id, Type = SensorType.Temperature, BaseValue = 42.0, Variance = 3.0 },
            new { SensorId = Sensor6Id, EquipmentId = EqSys3Id, LineId = Line1Id, Type = SensorType.Temperature, BaseValue = 60.0, Variance = 10.0 },
            new { SensorId = Sensor7Id, EquipmentId = EqSys3Id, LineId = Line1Id, Type = SensorType.Vibration, BaseValue = 2.5, Variance = 1.5 },
            new { SensorId = Sensor8Id, EquipmentId = EqSys4Id, LineId = Line2Id, Type = SensorType.Pressure, BaseValue = 80.0, Variance = 8.0 },
            new { SensorId = Sensor9Id, EquipmentId = EqSys4Id, LineId = Line2Id, Type = SensorType.Temperature, BaseValue = 70.0, Variance = 5.0 },
            new { SensorId = Sensor10Id, EquipmentId = EqSys5Id, LineId = Line2Id, Type = SensorType.Pressure, BaseValue = 30.0, Variance = 3.0 },
            new { SensorId = Sensor11Id, EquipmentId = EqSys5Id, LineId = Line2Id, Type = SensorType.Vibration, BaseValue = 1.5, Variance = 0.5 },
        };

        foreach (var config in sensorConfigs)
        {
            var random = new Random(config.SensorId.GetHashCode());

            for (int i = 0; i < readingsPerSensor; i++)
            {
                // Generate timestamp at exactly 20-second intervals from 24 hours ago
                var timestamp = startTime.AddSeconds(i * intervalSeconds);
                
                // Add some realistic noise
                var variance = config.Variance;
                var value = Math.Round(config.BaseValue + (random.NextDouble() - 0.5) * variance, 2);

                readings.Add(new SensorReading
                {
                    Id = Guid.NewGuid(),
                    SensorId = config.SensorId,
                    EquipmentId = config.EquipmentId,
                    LineId = config.LineId,
                    Type = config.Type,
                    Value = value,
                    Timestamp = timestamp
                });
            }
        }

        // Batch insert in chunks to avoid memory issues (1000 at a time)
        const int batchSize = 1000;
        for (int i = 0; i < readings.Count; i += batchSize)
        {
            var batch = readings.Skip(i).Take(batchSize).ToList();
            await repo.AppendRangeAsync(batch, ct);
        }

        _logger.LogInformation("Seeded {Count} sensor readings across {SensorCount} sensors over 24 hours (20-second intervals)", 
            readings.Count, sensorConfigs.Length);
    }
}