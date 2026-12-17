using IndustrialPlanGenerator.Data.Postgres;
using IndustrialPlanGenerator.Domain.Entities;
using IndustrialPlanGenerator.Domain.Enums;
using IndustrialPlanGenerator.Domain.Repositories;
using IndustrialPlanGenerator.Domain.Telemetry;
using IndustrialPlanGenerator.Services.Auth;
using Microsoft.EntityFrameworkCore;

using DomainTaskStatus = IndustrialPlanGenerator.Domain.Entities.TaskStatus;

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
    private static readonly Guid EqSys1Id = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"); // Line A - Press
    private static readonly Guid EqSys2Id = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"); // Line A - Conveyor
    private static readonly Guid EqSys3Id = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"); // Line A - Robot
    private static readonly Guid EqSys4Id = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd"); // Line B - Wrapper
    private static readonly Guid EqSys5Id = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee"); // Line B - Labeler

    // Sensor IDs
    private static readonly Guid Sensor1Id = Guid.Parse("11111111-1111-1111-1111-111111111111"); // Press - Pressure
    private static readonly Guid Sensor2Id = Guid.Parse("22222222-2222-2222-2222-222222222222"); // Press - Temp
    private static readonly Guid Sensor3Id = Guid.Parse("33333333-3333-3333-3333-333333333333"); // Press - Vibration
    private static readonly Guid Sensor4Id = Guid.Parse("44444444-4444-4444-4444-444444444444"); // Conveyor - Speed
    private static readonly Guid Sensor5Id = Guid.Parse("55555555-5555-5555-5555-555555555555"); // Conveyor - Temp
    private static readonly Guid Sensor6Id = Guid.Parse("66666666-6666-6666-6666-666666666666"); // Robot - Temp
    private static readonly Guid Sensor7Id = Guid.Parse("77777777-7777-7777-7777-777777777777"); // Robot - Vibration
    private static readonly Guid Sensor8Id = Guid.Parse("88888888-8888-8888-8888-888888888888"); // Wrapper - Pressure
    private static readonly Guid Sensor9Id = Guid.Parse("99999999-9999-9999-9999-999999999999"); // Wrapper - Temp
    private static readonly Guid Sensor10Id = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"); // Labeler - Speed
    private static readonly Guid Sensor11Id = Guid.Parse("bbbbbbbb-cccc-dddd-eeee-ffffffffffff"); // Labeler - Vibration

    // Maintenance Task IDs
    private static readonly Guid Task1Id = Guid.Parse("11111111-2222-3333-4444-555555555555"); // Press - Pressure check
    private static readonly Guid Task2Id = Guid.Parse("22222222-3333-4444-5555-666666666666"); // Press - Temp check
    private static readonly Guid Task3Id = Guid.Parse("33333333-4444-5555-6666-777777777777"); // Press - Vibration check
    private static readonly Guid Task4Id = Guid.Parse("44444444-5555-6666-7777-888888888888"); // Conveyor - Speed check
    private static readonly Guid Task5Id = Guid.Parse("55555555-6666-7777-8888-999999999999"); // Conveyor - Temp check
    private static readonly Guid Task6Id = Guid.Parse("66666666-7777-8888-9999-aaaaaaaaaaaa"); // Robot - Temp check
    private static readonly Guid Task7Id = Guid.Parse("77777777-8888-9999-aaaa-bbbbbbbbbbbb"); // Robot - Vibration check
    private static readonly Guid Task8Id = Guid.Parse("88888888-9999-aaaa-bbbb-cccccccccccc"); // Wrapper - Pressure check
    private static readonly Guid Task9Id = Guid.Parse("99999999-aaaa-bbbb-cccc-dddddddddddd"); // Wrapper - Temp check
    private static readonly Guid Task10Id = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"); // Labeler - Speed check
    private static readonly Guid Task11Id = Guid.Parse("bbbbbbbb-cccc-dddd-eeee-ffffffffffff"); // Labeler - Vibration check

    // Maintenance Plan IDs
    private static readonly Guid Plan1Id = Guid.Parse("11111111-1111-2222-3333-444444444444"); // Line A - Plan 1
    private static readonly Guid Plan2Id = Guid.Parse("22222222-2222-3333-4444-555555555555"); // Line A - Plan 2
    private static readonly Guid Plan3Id = Guid.Parse("33333333-3333-4444-5555-666666666666"); // Line B - Plan 1

    // Plan Parameter IDs
    private static readonly Guid PlanParam1Id = Guid.Parse("aaaaaaaa-1111-2222-3333-444444444444");
    private static readonly Guid PlanParam2Id = Guid.Parse("bbbbbbbb-2222-3333-4444-555555555555");
    private static readonly Guid PlanParam3Id = Guid.Parse("cccccccc-3333-4444-5555-666666666666");

    // Plan Task IDs
    private static readonly Guid PlanTask1Id = Guid.Parse("11111111-aaaa-bbbb-cccc-dddddddddddd");
    private static readonly Guid PlanTask2Id = Guid.Parse("22222222-bbbb-cccc-dddd-eeeeeeeeeeee");
    private static readonly Guid PlanTask3Id = Guid.Parse("33333333-cccc-dddd-eeee-ffffffffffff");
    private static readonly Guid PlanTask4Id = Guid.Parse("44444444-dddd-eeee-ffff-aaaaaaaaaaaa");
    private static readonly Guid PlanTask5Id = Guid.Parse("55555555-eeee-ffff-aaaa-bbbbbbbbbbbb");
    private static readonly Guid PlanTask6Id = Guid.Parse("66666666-ffff-aaaa-bbbb-cccccccccccc");
    private static readonly Guid PlanTask7Id = Guid.Parse("77777777-aaaa-bbbb-cccc-dddddddddddd");
    private static readonly Guid PlanTask8Id = Guid.Parse("88888888-bbbb-cccc-dddd-eeeeeeeeeeee");
    private static readonly Guid PlanTask9Id = Guid.Parse("99999999-cccc-dddd-eeee-ffffffffffff");
    private static readonly Guid PlanTask10Id = Guid.Parse("aaaaaaaa-dddd-eeee-ffff-aaaaaaaaaaaa");
    private static readonly Guid PlanTask11Id = Guid.Parse("bbbbbbbb-eeee-ffff-aaaa-bbbbbbbbbbbb");
    private static readonly Guid PlanTask12Id = Guid.Parse("cccccccc-ffff-aaaa-bbbb-cccccccccccc");
    private static readonly Guid PlanTask13Id = Guid.Parse("dddddddd-aaaa-bbbb-cccc-dddddddddddd");
    private static readonly Guid PlanTask14Id = Guid.Parse("eeeeeeee-bbbb-cccc-dddd-eeeeeeeeeeee");
    private static readonly Guid PlanTask15Id = Guid.Parse("ffffffff-cccc-dddd-eeee-ffffffffffff");

    // Plan Validation IDs
    private static readonly Guid Validation1Id = Guid.Parse("11111111-2222-aaaa-bbbb-cccccccccccc");
    private static readonly Guid Validation2Id = Guid.Parse("22222222-3333-bbbb-cccc-dddddddddddd");
    private static readonly Guid Validation3Id = Guid.Parse("33333333-4444-cccc-dddd-eeeeeeeeeeee");

    // Plan Assignment IDs
    private static readonly Guid Assignment1Id = Guid.Parse("aaaaaaaa-1111-bbbb-cccc-dddddddddddd");
    private static readonly Guid Assignment2Id = Guid.Parse("bbbbbbbb-2222-cccc-dddd-eeeeeeeeeeee");
    private static readonly Guid Assignment3Id = Guid.Parse("cccccccc-3333-dddd-eeee-ffffffffffff");

    // Task Execution IDs
    private static readonly Guid Execution1Id = Guid.Parse("11111111-aaaa-bbbb-cccc-dddddddddddd");
    private static readonly Guid Execution2Id = Guid.Parse("22222222-bbbb-cccc-dddd-eeeeeeeeeeee");
    private static readonly Guid Execution3Id = Guid.Parse("33333333-cccc-dddd-eeee-ffffffffffff");
    private static readonly Guid Execution4Id = Guid.Parse("44444444-dddd-eeee-ffff-aaaaaaaaaaaa");
    private static readonly Guid Execution5Id = Guid.Parse("55555555-eeee-ffff-aaaa-bbbbbbbbbbbb");
    private static readonly Guid Execution6Id = Guid.Parse("66666666-ffff-aaaa-bbbb-cccccccccccc");

    // Reinspection Request IDs
    private static readonly Guid Reinspection1Id = Guid.Parse("11111111-2222-aaaa-bbbb-cccccccccccc");
    private static readonly Guid Reinspection2Id = Guid.Parse("22222222-3333-bbbb-cccc-dddddddddddd");

    public DatabaseSeeder(IServiceProvider services, ILogger<DatabaseSeeder> logger)
    {
        _services = services;
        _logger = logger;
    }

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

        // Maintenance domain (after core identity)
        await SeedEquipmentSystemsAsync(context, ct);
        await SeedSensorsAsync(context, ct);
        await SeedMaintenanceTasksAsync(context, ct);
        await SeedMaintenancePlansAsync(context, ct);
        await SeedPlanParametersAsync(context, ct);
        await SeedPlanTasksAsync(context, ct);
        await SeedPlanValidationsAsync(context, ct);
        await SeedPlanAssignmentsAsync(context, ct);
        await SeedTaskExecutionsAsync(context, ct);
        await SeedReinspectionRequestsAsync(context, ct);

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
            Shift = null!,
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

    // ======================= Maintenance Domain =======================

    private static async Task SeedEquipmentSystemsAsync(AppDbContext context, CancellationToken ct)
    {
        var existingIds = await context.EquipmentSystems
            .Where(es => new[] { EqSys1Id, EqSys2Id, EqSys3Id, EqSys4Id, EqSys5Id }.Contains(es.Id))
            .Select(es => es.Id)
            .ToListAsync(ct);

        var systems = new List<EquipmentSystem>();

        if (!existingIds.Contains(EqSys1Id))
            systems.Add(new EquipmentSystem
            {
                Id = EqSys1Id,
                Name = "Hydraulic Press #1",
                Description = "Main hydraulic press for chassis forming",
                OperativeState = "Operational",
                LineId = Line1Id,
                Sensors = new List<Sensor>(),
                MaintenanceTasks = new List<MaintenanceTask>()
            });

        if (!existingIds.Contains(EqSys2Id))
            systems.Add(new EquipmentSystem
            {
                Id = EqSys2Id,
                Name = "Conveyor Belt #A1",
                Description = "Main assembly line conveyor",
                OperativeState = "Operational",
                LineId = Line1Id,
                Sensors = new List<Sensor>(),
                MaintenanceTasks = new List<MaintenanceTask>()
            });

        if (!existingIds.Contains(EqSys3Id))
            systems.Add(new EquipmentSystem
            {
                Id = EqSys3Id,
                Name = "Welding Robot #R1",
                Description = "6-axis welding robot for frame assembly",
                OperativeState = "Operational",
                LineId = Line1Id,
                Sensors = new List<Sensor>(),
                MaintenanceTasks = new List<MaintenanceTask>()
            });

        if (!existingIds.Contains(EqSys4Id))
            systems.Add(new EquipmentSystem
            {
                Id = EqSys4Id,
                Name = "Shrink Wrapper #W1",
                Description = "Automatic shrink wrapping machine",
                OperativeState = "Operational",
                LineId = Line2Id,
                Sensors = new List<Sensor>(),
                MaintenanceTasks = new List<MaintenanceTask>()
            });

        if (!existingIds.Contains(EqSys5Id))
            systems.Add(new EquipmentSystem
            {
                Id = EqSys5Id,
                Name = "Label Applicator #L1",
                Description = "High-speed label applicator",
                OperativeState = "Operational",
                LineId = Line2Id,
                Sensors = new List<Sensor>(),
                MaintenanceTasks = new List<MaintenanceTask>()
            });

        if (systems.Count > 0)
            await context.EquipmentSystems.AddRangeAsync(systems, ct);
    }

    private static async Task SeedSensorsAsync(AppDbContext context, CancellationToken ct)
    {
        var sensorIds = new[] { Sensor1Id, Sensor2Id, Sensor3Id, Sensor4Id, Sensor5Id, Sensor6Id, Sensor7Id, Sensor8Id, Sensor9Id, Sensor10Id, Sensor11Id };
        var existingIds = await context.Sensors
            .Where(s => sensorIds.Contains(s.Id))
            .Select(s => s.Id)
            .ToListAsync(ct);

        var sensors = new List<Sensor>();

        if (!existingIds.Contains(Sensor1Id))
            sensors.Add(new Sensor { Id = Sensor1Id, EquipmentId = EqSys1Id, Type = SensorType.Pressure, Equipment = null! });
        if (!existingIds.Contains(Sensor2Id))
            sensors.Add(new Sensor { Id = Sensor2Id, EquipmentId = EqSys1Id, Type = SensorType.Temperature, Equipment = null! });
        if (!existingIds.Contains(Sensor3Id))
            sensors.Add(new Sensor { Id = Sensor3Id, EquipmentId = EqSys1Id, Type = SensorType.Vibration, Equipment = null! });
        if (!existingIds.Contains(Sensor4Id))
            sensors.Add(new Sensor { Id = Sensor4Id, EquipmentId = EqSys2Id, Type = SensorType.Pressure, Equipment = null! });
        if (!existingIds.Contains(Sensor5Id))
            sensors.Add(new Sensor { Id = Sensor5Id, EquipmentId = EqSys2Id, Type = SensorType.Temperature, Equipment = null! });
        if (!existingIds.Contains(Sensor6Id))
            sensors.Add(new Sensor { Id = Sensor6Id, EquipmentId = EqSys3Id, Type = SensorType.Temperature, Equipment = null! });
        if (!existingIds.Contains(Sensor7Id))
            sensors.Add(new Sensor { Id = Sensor7Id, EquipmentId = EqSys3Id, Type = SensorType.Vibration, Equipment = null! });
        if (!existingIds.Contains(Sensor8Id))
            sensors.Add(new Sensor { Id = Sensor8Id, EquipmentId = EqSys4Id, Type = SensorType.Pressure, Equipment = null! });
        if (!existingIds.Contains(Sensor9Id))
            sensors.Add(new Sensor { Id = Sensor9Id, EquipmentId = EqSys4Id, Type = SensorType.Temperature, Equipment = null! });
        if (!existingIds.Contains(Sensor10Id))
            sensors.Add(new Sensor { Id = Sensor10Id, EquipmentId = EqSys5Id, Type = SensorType.Pressure, Equipment = null! });
        if (!existingIds.Contains(Sensor11Id))
            sensors.Add(new Sensor { Id = Sensor11Id, EquipmentId = EqSys5Id, Type = SensorType.Vibration, Equipment = null! });

        if (sensors.Count > 0)
            await context.Sensors.AddRangeAsync(sensors, ct);
    }

    private static async Task SeedMaintenanceTasksAsync(AppDbContext context, CancellationToken ct)
    {
        var taskIds = new[] { Task1Id, Task2Id, Task3Id, Task4Id, Task5Id, Task6Id, Task7Id, Task8Id, Task9Id, Task10Id, Task11Id };
        var existingIds = await context.Tasks
            .Where(t => taskIds.Contains(t.Id))
            .Select(t => t.Id)
            .ToListAsync(ct);

        var tasks = new List<MaintenanceTask>();

        if (!existingIds.Contains(Task1Id))
            tasks.Add(new MaintenanceTask
            {
                Id = Task1Id,
                Description = "Check hydraulic pressure levels",
                SystemId = EqSys1Id,
                Criticality = Criticality.High,
                TechnicianCreatorId = TechnicianUserId,
                CreationDate = new DateOnly(2026, 1, 15),
                Status = DomainTaskStatus.Active,
                Type = MaintenanceType.Preventive,
                EquipmentSystem = null!,
                Technician = null!,
                PlanTasks = new List<PlanTask>(),
                TaskExecutions = new List<TaskExecution>()
            });

        if (!existingIds.Contains(Task2Id))
            tasks.Add(new MaintenanceTask
            {
                Id = Task2Id,
                Description = "Inspect hydraulic fluid temperature",
                SystemId = EqSys1Id,
                Criticality = Criticality.Medium,
                TechnicianCreatorId = TechnicianUserId,
                CreationDate = new DateOnly(2026, 1, 15),
                Status = DomainTaskStatus.Active,
                Type = MaintenanceType.Preventive,
                EquipmentSystem = null!,
                Technician = null!,
                PlanTasks = new List<PlanTask>(),
                TaskExecutions = new List<TaskExecution>()
            });

        if (!existingIds.Contains(Task3Id))
            tasks.Add(new MaintenanceTask
            {
                Id = Task3Id,
                Description = "Vibration analysis on main cylinder",
                SystemId = EqSys1Id,
                Criticality = Criticality.High,
                TechnicianCreatorId = SupportTechUserId,
                CreationDate = new DateOnly(2026, 1, 20),
                Status = DomainTaskStatus.Active,
                Type = MaintenanceType.Predictive,
                EquipmentSystem = null!,
                Technician = null!,
                PlanTasks = new List<PlanTask>(),
                TaskExecutions = new List<TaskExecution>()
            });

        if (!existingIds.Contains(Task4Id))
            tasks.Add(new MaintenanceTask
            {
                Id = Task4Id,
                Description = "Check belt tension and alignment",
                SystemId = EqSys2Id,
                Criticality = Criticality.Medium,
                TechnicianCreatorId = TechnicianUserId,
                CreationDate = new DateOnly(2026, 1, 15),
                Status = DomainTaskStatus.Active,
                Type = MaintenanceType.Preventive,
                EquipmentSystem = null!,
                Technician = null!,
                PlanTasks = new List<PlanTask>(),
                TaskExecutions = new List<TaskExecution>()
            });

        if (!existingIds.Contains(Task5Id))
            tasks.Add(new MaintenanceTask
            {
                Id = Task5Id,
                Description = "Monitor motor bearing temperature",
                SystemId = EqSys2Id,
                Criticality = Criticality.Medium,
                TechnicianCreatorId = TechnicianUserId,
                CreationDate = new DateOnly(2026, 1, 15),
                Status = DomainTaskStatus.Active,
                Type = MaintenanceType.Preventive,
                EquipmentSystem = null!,
                Technician = null!,
                PlanTasks = new List<PlanTask>(),
                TaskExecutions = new List<TaskExecution>()
            });

        if (!existingIds.Contains(Task6Id))
            tasks.Add(new MaintenanceTask
            {
                Id = Task6Id,
                Description = "Check servo motor temperatures",
                SystemId = EqSys3Id,
                Criticality = Criticality.High,
                TechnicianCreatorId = SupportTechUserId,
                CreationDate = new DateOnly(2026, 1, 20),
                Status = DomainTaskStatus.Active,
                Type = MaintenanceType.Preventive,
                EquipmentSystem = null!,
                Technician = null!,
                PlanTasks = new List<PlanTask>(),
                TaskExecutions = new List<TaskExecution>()
            });

        if (!existingIds.Contains(Task7Id))
            tasks.Add(new MaintenanceTask
            {
                Id = Task7Id,
                Description = "Vibration analysis on robot joints",
                SystemId = EqSys3Id,
                Criticality = Criticality.Medium,
                TechnicianCreatorId = SupportTechUserId,
                CreationDate = new DateOnly(2026, 1, 20),
                Status = DomainTaskStatus.Active,
                Type = MaintenanceType.Predictive,
                EquipmentSystem = null!,
                Technician = null!,
                PlanTasks = new List<PlanTask>(),
                TaskExecutions = new List<TaskExecution>()
            });

        if (!existingIds.Contains(Task8Id))
            tasks.Add(new MaintenanceTask
            {
                Id = Task8Id,
                Description = "Check sealing bar pressure",
                SystemId = EqSys4Id,
                Criticality = Criticality.High,
                TechnicianCreatorId = TechnicianUserId,
                CreationDate = new DateOnly(2026, 1, 15),
                Status = DomainTaskStatus.Active,
                Type = MaintenanceType.Preventive,
                EquipmentSystem = null!,
                Technician = null!,
                PlanTasks = new List<PlanTask>(),
                TaskExecutions = new List<TaskExecution>()
            });

        if (!existingIds.Contains(Task9Id))
            tasks.Add(new MaintenanceTask
            {
                Id = Task9Id,
                Description = "Monitor heating element temperature",
                SystemId = EqSys4Id,
                Criticality = Criticality.Medium,
                TechnicianCreatorId = TechnicianUserId,
                CreationDate = new DateOnly(2026, 1, 15),
                Status = DomainTaskStatus.Active,
                Type = MaintenanceType.Preventive,
                EquipmentSystem = null!,
                Technician = null!,
                PlanTasks = new List<PlanTask>(),
                TaskExecutions = new List<TaskExecution>()
            });

        if (!existingIds.Contains(Task10Id))
            tasks.Add(new MaintenanceTask
            {
                Id = Task10Id,
                Description = "Verify label application pressure",
                SystemId = EqSys5Id,
                Criticality = Criticality.Medium,
                TechnicianCreatorId = TechnicianUserId,
                CreationDate = new DateOnly(2026, 1, 15),
                Status = DomainTaskStatus.Active,
                Type = MaintenanceType.Preventive,
                EquipmentSystem = null!,
                Technician = null!,
                PlanTasks = new List<PlanTask>(),
                TaskExecutions = new List<TaskExecution>()
            });

        if (!existingIds.Contains(Task11Id))
            tasks.Add(new MaintenanceTask
            {
                Id = Task11Id,
                Description = "Vibration check on feed rollers",
                SystemId = EqSys5Id,
                Criticality = Criticality.Medium,
                TechnicianCreatorId = SupportTechUserId,
                CreationDate = new DateOnly(2026, 1, 20),
                Status = DomainTaskStatus.Active,
                Type = MaintenanceType.Predictive,
                EquipmentSystem = null!,
                Technician = null!,
                PlanTasks = new List<PlanTask>(),
                TaskExecutions = new List<TaskExecution>()
            });

        if (tasks.Count > 0)
            await context.Tasks.AddRangeAsync(tasks, ct);
    }

    private static async Task SeedMaintenancePlansAsync(AppDbContext context, CancellationToken ct)
    {
        var planIds = new[] { Plan1Id, Plan2Id, Plan3Id };
        var existingIds = await context.Plans
            .Where(p => planIds.Contains(p.Id))
            .Select(p => p.Id)
            .ToListAsync(ct);

        var plans = new List<MaintenancePlan>();

        if (!existingIds.Contains(Plan1Id))
            plans.Add(new MaintenancePlan
            {
                Id = Plan1Id,
                LineId = Line1Id,
                TechnicianCreatorId = TechnicianUserId,
                CreationDate = new DateOnly(2026, 6, 1),
                Status = PlanStatus.Generated,
                AllCriteriaMet = true,
                PlanParameters = null,
                PlanTasks = new List<PlanTask>(),
                PlanValidations = new List<PlanValidation>(),
                PlanAssignments = new List<PlanAssignment>()
            });

        if (!existingIds.Contains(Plan2Id))
            plans.Add(new MaintenancePlan
            {
                Id = Plan2Id,
                LineId = Line1Id,
                TechnicianCreatorId = SupportTechUserId,
                CreationDate = new DateOnly(2026, 6, 15),
                Status = PlanStatus.Validated,
                AllCriteriaMet = true,
                PlanParameters = null,
                PlanTasks = new List<PlanTask>(),
                PlanValidations = new List<PlanValidation>(),
                PlanAssignments = new List<PlanAssignment>()
            });

        if (!existingIds.Contains(Plan3Id))
            plans.Add(new MaintenancePlan
            {
                Id = Plan3Id,
                LineId = Line2Id,
                TechnicianCreatorId = TechnicianUserId,
                CreationDate = new DateOnly(2026, 6, 10),
                Status = PlanStatus.Generated,
                AllCriteriaMet = true,
                PlanParameters = null,
                PlanTasks = new List<PlanTask>(),
                PlanValidations = new List<PlanValidation>(),
                PlanAssignments = new List<PlanAssignment>()
            });

        if (plans.Count > 0)
            await context.Plans.AddRangeAsync(plans, ct);
    }

    private static async Task SeedPlanParametersAsync(AppDbContext context, CancellationToken ct)
    {
        var paramIds = new[] { PlanParam1Id, PlanParam2Id, PlanParam3Id };
        var existingIds = await context.PlanParameters
            .Where(p => paramIds.Contains(p.Id))
            .Select(p => p.Id)
            .ToListAsync(ct);

        var parameters = new List<PlanParameters>();

        if (!existingIds.Contains(PlanParam1Id))
            parameters.Add(new PlanParameters
            {
                Id = PlanParam1Id,
                PlanId = Plan1Id,
                PreventiveProportion = 0.6,
                CorrectiveProportion = 0.2,
                PredictiveProportion = 0.2,
                TotalTasks = 5,
                SystemCoverage = 0.8
            });

        if (!existingIds.Contains(PlanParam2Id))
            parameters.Add(new PlanParameters
            {
                Id = PlanParam2Id,
                PlanId = Plan2Id,
                PreventiveProportion = 0.5,
                CorrectiveProportion = 0.3,
                PredictiveProportion = 0.2,
                TotalTasks = 6,
                SystemCoverage = 1.0
            });

        if (!existingIds.Contains(PlanParam3Id))
            parameters.Add(new PlanParameters
            {
                Id = PlanParam3Id,
                PlanId = Plan3Id,
                PreventiveProportion = 0.7,
                CorrectiveProportion = 0.1,
                PredictiveProportion = 0.2,
                TotalTasks = 4,
                SystemCoverage = 0.75
            });

        if (parameters.Count > 0)
            await context.PlanParameters.AddRangeAsync(parameters, ct);
    }

    private static async Task SeedPlanTasksAsync(AppDbContext context, CancellationToken ct)
    {
        // PlanTask uses composite key (PlanId, TaskId) - check for specific combinations
        var existingPlanTasks = await context.PlanTasks
            .Where(pt => 
                (pt.PlanId == Plan1Id && new[] { Task1Id, Task2Id, Task3Id, Task4Id, Task5Id }.Contains(pt.TaskId)) ||
                (pt.PlanId == Plan2Id && new[] { Task1Id, Task2Id, Task3Id, Task6Id, Task7Id, Task4Id }.Contains(pt.TaskId)) ||
                (pt.PlanId == Plan3Id && new[] { Task8Id, Task9Id, Task10Id, Task11Id }.Contains(pt.TaskId)))
            .Select(pt => new { pt.PlanId, pt.TaskId })
            .ToListAsync(ct);

        var existingKeys = existingPlanTasks.Select(pt => (pt.PlanId, pt.TaskId)).ToHashSet();

        var planTasks = new List<PlanTask>();

        void AddIfMissing(Guid planId, Guid taskId, int order)
        {
            if (!existingKeys.Contains((planId, taskId)))
                planTasks.Add(new PlanTask { PlanId = planId, TaskId = taskId, Order = order, MaintenancePlan = null!, MaintenanceTask = null! });
        }

        // Plan 1 tasks (Line A - 5 tasks)
        AddIfMissing(Plan1Id, Task1Id, 1);
        AddIfMissing(Plan1Id, Task2Id, 2);
        AddIfMissing(Plan1Id, Task3Id, 3);
        AddIfMissing(Plan1Id, Task4Id, 4);
        AddIfMissing(Plan1Id, Task5Id, 5);
        // Plan 2 tasks (Line A - 6 tasks)
        AddIfMissing(Plan2Id, Task1Id, 1);
        AddIfMissing(Plan2Id, Task2Id, 2);
        AddIfMissing(Plan2Id, Task3Id, 3);
        AddIfMissing(Plan2Id, Task6Id, 4);
        AddIfMissing(Plan2Id, Task7Id, 5);
        AddIfMissing(Plan2Id, Task4Id, 6);
        // Plan 3 tasks (Line B - 4 tasks)
        AddIfMissing(Plan3Id, Task8Id, 1);
        AddIfMissing(Plan3Id, Task9Id, 2);
        AddIfMissing(Plan3Id, Task10Id, 3);
        AddIfMissing(Plan3Id, Task11Id, 4);

        if (planTasks.Count > 0)
            await context.PlanTasks.AddRangeAsync(planTasks, ct);
    }

    private static async Task SeedPlanValidationsAsync(AppDbContext context, CancellationToken ct)
    {
        var validationIds = new[] { Validation1Id, Validation2Id, Validation3Id };
        var existingIds = await context.PlanValidations
            .Where(v => validationIds.Contains(v.Id))
            .Select(v => v.Id)
            .ToListAsync(ct);

        var validations = new List<PlanValidation>();

        if (!existingIds.Contains(Validation1Id))
            validations.Add(new PlanValidation
            {
                Id = Validation1Id,
                MaintenancePlanId = Plan2Id,
                PlantManagerId = PlantManagerUserId,
                ValidationDate = new DateOnly(2026, 6, 16),
                Observations = "All criteria met. Plan approved for execution.",
                Result = ValidationResult.Approved,
                NewPlanRequired = false,
                MaintenancePlan = null!,
                PlantManager = null!
            });

        if (validations.Count > 0)
            await context.PlanValidations.AddRangeAsync(validations, ct);
    }

    private static async Task SeedPlanAssignmentsAsync(AppDbContext context, CancellationToken ct)
    {
        var assignmentIds = new[] { Assignment1Id, Assignment2Id, Assignment3Id };
        var existingIds = await context.PlanAssignments
            .Where(a => assignmentIds.Contains(a.Id))
            .Select(a => a.Id)
            .ToListAsync(ct);

        var assignments = new List<PlanAssignment>();

        if (!existingIds.Contains(Assignment1Id))
            assignments.Add(new PlanAssignment
            {
                Id = Assignment1Id,
                PlanId = Plan1Id,
                OperatorId = OperatorUserId,
                AssignmentDate = new DateOnly(2026, 6, 2),
                IsDeleted = false,
                TaskExecutions = new List<TaskExecution>(),
                MaintenancePlan = null!,
                Operator = null!
            });

        if (!existingIds.Contains(Assignment2Id))
            assignments.Add(new PlanAssignment
            {
                Id = Assignment2Id,
                PlanId = Plan2Id,
                OperatorId = OperatorUserId,
                AssignmentDate = new DateOnly(2026, 6, 17),
                IsDeleted = false,
                TaskExecutions = new List<TaskExecution>(),
                MaintenancePlan = null!,
                Operator = null!
            });

        if (!existingIds.Contains(Assignment3Id))
            assignments.Add(new PlanAssignment
            {
                Id = Assignment3Id,
                PlanId = Plan3Id,
                OperatorId = OperatorUserId,
                AssignmentDate = new DateOnly(2026, 6, 11),
                IsDeleted = false,
                TaskExecutions = new List<TaskExecution>(),
                MaintenancePlan = null!,
                Operator = null!
            });

        if (assignments.Count > 0)
            await context.PlanAssignments.AddRangeAsync(assignments, ct);
    }

    private static async Task SeedTaskExecutionsAsync(AppDbContext context, CancellationToken ct)
    {
        var executionIds = new[] { Execution1Id, Execution2Id, Execution3Id, Execution4Id, Execution5Id, Execution6Id };
        var existingIds = await context.TaskExecutions
            .Where(e => executionIds.Contains(e.Id))
            .Select(e => e.Id)
            .ToListAsync(ct);

        var executions = new List<TaskExecution>();

        if (!existingIds.Contains(Execution1Id))
            executions.Add(new TaskExecution
            {
                Id = Execution1Id,
                TaskId = Task1Id,
                AssignmentId = Assignment1Id,
                Date = new DateOnly(2026, 6, 3),
                Completed = true,
                Observations = "Pressure within normal range (120 bar)",
                MaintenanceTask = null!,
                PlanAssignment = null!,
                ReinspectionRequests = new List<ReinspectionRequest>()
            });

        if (!existingIds.Contains(Execution2Id))
            executions.Add(new TaskExecution
            {
                Id = Execution2Id,
                TaskId = Task2Id,
                AssignmentId = Assignment1Id,
                Date = new DateOnly(2026, 6, 3),
                Completed = true,
                Observations = "Temperature normal (45°C)",
                MaintenanceTask = null!,
                PlanAssignment = null!,
                ReinspectionRequests = new List<ReinspectionRequest>()
            });

        if (!existingIds.Contains(Execution3Id))
            executions.Add(new TaskExecution
            {
                Id = Execution3Id,
                TaskId = Task3Id,
                AssignmentId = Assignment1Id,
                Date = new DateOnly(2026, 6, 3),
                Completed = false,
                Observations = "Elevated vibration on cylinder 2 - needs reinspection",
                MaintenanceTask = null!,
                PlanAssignment = null!,
                ReinspectionRequests = new List<ReinspectionRequest>()
            });

        if (!existingIds.Contains(Execution4Id))
            executions.Add(new TaskExecution
            {
                Id = Execution4Id,
                TaskId = Task1Id,
                AssignmentId = Assignment2Id,
                Date = new DateOnly(2026, 6, 18),
                Completed = true,
                Observations = "Pressure check passed",
                MaintenanceTask = null!,
                PlanAssignment = null!,
                ReinspectionRequests = new List<ReinspectionRequest>()
            });

        if (!existingIds.Contains(Execution5Id))
            executions.Add(new TaskExecution
            {
                Id = Execution5Id,
                TaskId = Task2Id,
                AssignmentId = Assignment2Id,
                Date = new DateOnly(2026, 6, 18),
                Completed = true,
                Observations = "Temperature normal",
                MaintenanceTask = null!,
                PlanAssignment = null!,
                ReinspectionRequests = new List<ReinspectionRequest>()
            });

        if (!existingIds.Contains(Execution6Id))
            executions.Add(new TaskExecution
            {
                Id = Execution6Id,
                TaskId = Task8Id,
                AssignmentId = Assignment3Id,
                Date = new DateOnly(2026, 6, 12),
                Completed = true,
                Observations = "Sealing pressure optimal",
                MaintenanceTask = null!,
                PlanAssignment = null!,
                ReinspectionRequests = new List<ReinspectionRequest>()
            });

        if (executions.Count > 0)
            await context.TaskExecutions.AddRangeAsync(executions, ct);
    }

    private static async Task SeedReinspectionRequestsAsync(AppDbContext context, CancellationToken ct)
    {
        var reinspectionIds = new[] { Reinspection1Id, Reinspection2Id };
        var existingIds = await context.ReinspectionRequests
            .Where(r => reinspectionIds.Contains(r.Id))
            .Select(r => r.Id)
            .ToListAsync(ct);

        var reinspections = new List<ReinspectionRequest>();

        if (!existingIds.Contains(Reinspection1Id))
            reinspections.Add(new ReinspectionRequest
            {
                Id = Reinspection1Id,
                ExecutionId = Execution3Id,
                OperatorId = OperatorUserId,
                SupportTechnicianId = SupportTechUserId,
                RequestDate = new DateOnly(2026, 6, 4),
                Status = ReinspectionStatus.Completed,
                ManualResult = "Vibration reduced after bearing lubrication. Cleared.",
                ResultDate = new DateOnly(2026, 6, 5),
                TaskExecution = null!,
                Operator = null!,
                Technician = null!
            });

        if (!existingIds.Contains(Reinspection2Id))
            reinspections.Add(new ReinspectionRequest
            {
                Id = Reinspection2Id,
                ExecutionId = Execution3Id,
                OperatorId = OperatorUserId,
                SupportTechnicianId = TechnicianUserId,
                RequestDate = new DateOnly(2026, 6, 5),
                Status = ReinspectionStatus.Pending,
                ManualResult = null,
                ResultDate = null,
                TaskExecution = null!,
                Operator = null!,
                Technician = null!
            });

        if (reinspections.Count > 0)
            await context.ReinspectionRequests.AddRangeAsync(reinspections, ct);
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