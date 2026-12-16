using IndustrialPlanGenerator.Domain.Entities;
using IndustrialPlanGenerator.Domain.Enums;
using IndustrialPlanGenerator.Domain.Exceptions;
using IndustrialPlanGenerator.Domain.Persistence;
using IndustrialPlanGenerator.Domain.Repositories;
using IndustrialPlanGenerator.Services.Access;
using IndustrialPlanGenerator.Services.Auth;
using IndustrialPlanGenerator.Services.Contracts.TaskBank;
using IndustrialPlanGenerator.Services.Exceptions;
using IndustrialPlanGenerator.Services.TaskBank;
using Moq;

namespace IndustrialPlanGenerator.Tests.Lines;

public class TaskBankServiceTests
{
    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly Mock<ITechnicianRepository> _technicians = new();
    private readonly Mock<IMaintenanceTaskRepository> _tasks = new();
    private readonly Mock<IProductionLineRepository> _lines = new();
    private readonly Mock<IEquipmentSystemRepository> _equipments = new();
    private readonly Mock<ICurrentUser> _current = new();


    private readonly TaskBankService _service;


    private readonly Guid _userId = Guid.CreateVersion7();
    private readonly Guid _lineId = Guid.Parse("11111111-2222-3333-4444-555555555555");
    private readonly Guid _lineId2 = Guid.Parse("12341234-1111-2222-4444-222222222222");
    private readonly Guid _sysId = Guid.Parse("12341234-1111-2222-4444-123412341234");
    private readonly Guid _sysId2 = Guid.Parse("12341234-1111-2222-4444-333333333333");
    private readonly Guid _taskId = Guid.Parse("12345678-1111-2222-4444-123412341234");
    private readonly Guid _taskId2 = Guid.Parse("12345678-3333-2222-4444-123412341234");
    private readonly Guid _taskId3 = Guid.Parse("12345678-3333-9999-4444-123412341234");
    private readonly Guid _planId = Guid.Parse("12341111-1111-2222-4334-123412341234");
    private readonly Guid _planId2 = Guid.Parse("77775678-3333-2222-4444-123488888888");
    private readonly Guid _planId3 = Guid.Parse("77775678-3663-2222-4444-123477778888");
    private readonly Guid _unexistedId = Guid.Parse("99999999-9999-9999-9999-999999999999");

    public TaskBankServiceTests()
    {
        _uow.Setup(u => u.Technicians).Returns(_technicians.Object);
        _uow.Setup(u => u.Tasks).Returns(_tasks.Object);
        _uow.Setup(u => u.Line).Returns(_lines.Object);
        _uow.Setup(u => u.Equipments).Returns(_equipments.Object);

        Technician technician = new Technician
            {
                Id = _userId,
                Specialty = "None",
                Lines = new List<TechnicianLine>()
                {
                    new TechnicianLine
                    {
                        TechnicianId = _userId,
                        LineId = _lineId,
                        Permission = TechnicianPermission.Generate
                    }
                }
            };

        List<MaintenanceTask> listTasks = new List<MaintenanceTask>()
        {
            new MaintenanceTask
            {
                Id = _taskId,
                Description = "Task01",
                SystemId = _sysId,
                Criticality = Criticality.Low,
                TechnicianCreatorId = Guid.CreateVersion7(),
                CreationDate = DateOnly.FromDateTime(DateTime.UtcNow),
                Status = IndustrialPlanGenerator.Domain.Entities.TaskStatus.Active,
                Type = MaintenanceType.Preventive
            }
        };

        EquipmentSystem sys1 = new EquipmentSystem
        {
            Id = _sysId,
            Name = "Equipment01",
            Description = "Do nothing and everything",
            OperativeState = "Active",
            LineId = _lineId
        };

        EquipmentSystem sys2 = new EquipmentSystem
        {
            Id = _sysId2,
            Name = "Equipment02",
            Description = "Do nothing and everything",
            OperativeState = "Active",
            LineId = _lineId2
        };

        MaintenancePlan plan1 = new MaintenancePlan
        {
            Id = _planId,
            LineId = _lineId,
            TechnicianCreatorId = Guid.CreateVersion7(),
            CreationDate = DateOnly.FromDateTime(DateTime.UtcNow),
            Status = PlanStatus.Generated,
            AllCriteriaMet = true
        };

        MaintenancePlan plan2 = new MaintenancePlan
        {
            Id = _planId2,
            LineId = _lineId2,
            TechnicianCreatorId = Guid.CreateVersion7(),
            CreationDate = DateOnly.FromDateTime(DateTime.UtcNow),
            Status = PlanStatus.Generated,
            AllCriteriaMet = true
        };

        MaintenancePlan plan3 = new MaintenancePlan
        {
            Id = _planId3,
            LineId = _lineId,
            TechnicianCreatorId = Guid.CreateVersion7(),
            CreationDate = DateOnly.FromDateTime(DateTime.UtcNow),
            Status = PlanStatus.Validated,
            AllCriteriaMet = true
        };

        MaintenanceTask t1 = new MaintenanceTask
        {
            Id = _taskId,
            Description = "Task01",
            SystemId = _sysId,
            Criticality = Criticality.Low,
            TechnicianCreatorId = _userId,
            CreationDate = DateOnly.FromDateTime(DateTime.UtcNow),
            Status = IndustrialPlanGenerator.Domain.Entities.TaskStatus.Active,
            Type = MaintenanceType.Preventive,
            EquipmentSystem = sys1,
            PlanTasks = new List<PlanTask>()
            {
                new PlanTask
                {
                    Order = 1,
                    PlanId = _planId,
                    TaskId = _taskId,
                    MaintenancePlan = plan1
                }
            }
        };

        MaintenanceTask t2 = new MaintenanceTask
        {
            Id = _taskId2,
            Description = "Task02",
            SystemId = _sysId2,
            Criticality = Criticality.Low,
            TechnicianCreatorId = Guid.CreateVersion7(),
            CreationDate = DateOnly.FromDateTime(DateTime.UtcNow),
            Status = IndustrialPlanGenerator.Domain.Entities.TaskStatus.Active,
            Type = MaintenanceType.Preventive,
            EquipmentSystem = sys2,
            PlanTasks = new List<PlanTask>()
            {
                new PlanTask
                {
                    Order = 1,
                    PlanId = _planId2,
                    TaskId = _taskId2,
                    MaintenancePlan = plan2
                }
            }
        };

        MaintenanceTask t3 = new MaintenanceTask
        {
            Id = _taskId3,
            Description = "Task03",
            SystemId = _sysId,
            Criticality = Criticality.Low,
            TechnicianCreatorId = _userId,
            CreationDate = DateOnly.FromDateTime(DateTime.UtcNow),
            Status = IndustrialPlanGenerator.Domain.Entities.TaskStatus.Active,
            Type = MaintenanceType.Preventive,
            EquipmentSystem = sys1,
            PlanTasks = new List<PlanTask>()
            {
                new PlanTask
                {
                    Order = 1,
                    PlanId = _planId3,
                    TaskId = _taskId3,
                    MaintenancePlan = plan3
                }
            }
        };

        

        _technicians.Setup(t => t.GetWithLineAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(technician);
        
        _tasks.Setup(t => t.FindAsync(It.IsAny<Guid?>(), It.IsAny<Guid?>(), It.IsAny<MaintenanceType?>(), It.IsAny<Criticality?>()))
            .ReturnsAsync(listTasks);

        _tasks.Setup(t => t.GetByIdAsync(_taskId))
            .ReturnsAsync(t1);
        
        _tasks.Setup(t => t.GetByIdAsync(_taskId2))
            .ReturnsAsync(t2);

        _tasks.Setup(t => t.GetByIdAsync(_taskId3))
            .ReturnsAsync(t3);

        _tasks.Setup(t => t.IsActiveTaskDuplicatedAsync("Task01", It.IsAny<Guid>(), It.IsAny<MaintenanceType>(), It.IsAny<Criticality>()))
            .ReturnsAsync(true);

        _equipments.Setup(t => t.GetByIdAsync(_sysId))
        .ReturnsAsync(sys1);

        _equipments.Setup(t => t.GetByIdAsync(_sysId2))
        .ReturnsAsync(sys2);


        _current.SetupGet(c => c.Id).Returns(_userId);
        _current.SetupGet(c => c.Role).Returns(UserRole.Technician);

        _service = new TaskBankService(_uow.Object, _current.Object);
    }


    //Tar-1
    [Theory]
    [InlineData(UserRole.Technician, "11111111-2222-3333-4444-555555555555")] //line 1
    [InlineData(UserRole.Technician, "12341234-1111-2222-4444-222222222222")] //line 2
    [InlineData(UserRole.Administrator, "11111111-2222-3333-4444-555555555555")]
    
    public async Task PrevisualizateTasks(UserRole rol, Guid line)
    {
        _current.SetupGet(c => c.Role).Returns(rol);

        TaskFilterDto dto = new TaskFilterDto(line, null, null, null);

        var (result, notAuthorized) = await _service.FilterTasks(dto);

        if(rol == UserRole.Technician)
        {
            if(line == Guid.Parse("11111111-2222-3333-4444-555555555555"))
            {
                Assert.Equal(new List<TaskDto>(){new TaskDto(_taskId,
                    "Task01", MaintenanceType.Preventive, Criticality.Low,
                    _sysId)}, result);
        
                Assert.False(notAuthorized);
            }
            else if(line == Guid.Parse("11111111-2222-3333-4444-222222222222"))
            {
                Assert.True(notAuthorized);
            }
        }
        else
        {
            Assert.Equal(new List<TaskDto>(){new TaskDto(_taskId,
                "Task01", MaintenanceType.Preventive, Criticality.Low,
                _sysId)}, result);
        
            Assert.False(notAuthorized);
        }
    }


    //Tar-2
    [Theory]
    [InlineData(UserRole.Technician, "12345678-1111-2222-4444-123412341234")]       //task01
    [InlineData(UserRole.Technician, "12345678-3333-2222-4444-123412341234")]       //task02
    [InlineData(UserRole.Technician, "99999999-9999-9999-9999-999999999999")]       //unexist
    [InlineData(UserRole.Administrator, "12345678-3333-2222-4444-123412341234")]    //task02
    [InlineData(UserRole.Administrator, "99999999-9999-9999-9999-999999999999")]    //unexist
    
    public async Task GetbyIdTasks(UserRole rol, Guid taskId)
    {
        _current.SetupGet(c => c.Role).Returns(rol);

        var (result, notFound, notAuthorized) = await _service.GetTaskbyId(taskId);

        if(rol == UserRole.Technician)
        {
            if(taskId == _taskId)
            {
                Assert.Equal(new TaskDto(_taskId,
                    "Task01", MaintenanceType.Preventive, Criticality.Low, _sysId),
                    result);
        
                Assert.False(notAuthorized);
                Assert.False(notFound);
            }
            else if(taskId == _taskId2)
            {
                Assert.True(notAuthorized);
            }
            else if(taskId == _unexistedId)
            {
                Assert.True(notFound);
            }
        }
        else
        {
            if(taskId == _taskId2)
            {
                Assert.Equal(new TaskDto(_taskId2,
                    "Task02", MaintenanceType.Preventive, Criticality.Low, _sysId2),
                    result);
        
                Assert.False(notAuthorized);
                Assert.False(notFound);
            }
            else
            {
                Assert.True(notFound);
            }
        }
    }


    //Tar-3
    [Theory]
    [InlineData(UserRole.Technician, "12341234-1111-2222-4444-123412341234", "Task02")]   //sysId1        //Completed
    [InlineData(UserRole.Technician, "12341234-1111-2222-4444-333333333333", "Task02")]   //sysId2        //Unauth
    [InlineData(UserRole.Technician, "99999999-9999-9999-9999-999999999999", "Task02")]   //unexisted system      //Bad Request
    [InlineData(UserRole.Technician, "12341234-1111-2222-4444-123412341234", "Task01")]   //exist an equal task      //Exist
    public async Task CreateTasks(UserRole rol, Guid sysId, string description)
    {
        _current.SetupGet(c => c.Role).Returns(rol);

        TaskCreateDto dto = new TaskCreateDto(
            description,
            sysId,
            MaintenanceType.Corrective,
            Criticality.Medium
        );

        // TaskDto? result, bool exist, bool notAuthorized, bool badRequest
        var (result, exist, notAuthorized, badRequest) = await _service.CreateTask(dto);

        if(sysId == _sysId && description == "Task02")
        {
            Assert.Equal(new TaskDto(result.id, // Is random
            description,
            MaintenanceType.Corrective,
            Criticality.Medium,
            sysId), result);

            Assert.False(notAuthorized);
            Assert.False(exist);
            Assert.False(badRequest);
        }
        else if (sysId == _unexistedId)
        {
            Assert.True(badRequest);
        }
        else if(sysId == _sysId && description == "Task01")
        {
            Assert.True(exist);
        }
        else
        {
            Assert.True(notAuthorized);
        }
    }



    //Tar-4
    [Theory]
    [InlineData(UserRole.Technician, "12345678-1111-2222-4444-123412341234")]   //Completed
    [InlineData(UserRole.Technician, "12345678-3333-2222-4444-123412341234")]   //No created by user
    [InlineData(UserRole.Technician, "12345678-3333-9999-4444-123412341234")]   //Valid Plan
    [InlineData(UserRole.Technician, "99999999-9999-9999-9999-999999999999")]   //Unexist task id
    public async Task RecassifyTasks(UserRole rol, Guid taskId)
    {
        _current.SetupGet(c => c.Role).Returns(rol);

        TaskUpdateDto dto = new TaskUpdateDto(
            _sysId,
            MaintenanceType.Corrective,
            Criticality.High
        );

        // TaskDto? result, bool exist, bool notAuthorized, bool badRequest
        var (inValidPlan, notFound, notAuthorized) = await _service.ReclassifyTask(taskId, dto);

        if(taskId == _taskId)
        {
            Assert.False(inValidPlan);
            Assert.False(notFound);
            Assert.False(notAuthorized);
        }
        else if (taskId == _taskId2)
        {
            Assert.True(notAuthorized);
        }
        else if(taskId == _taskId3)
        {
            Assert.True(inValidPlan);
        }
        else if (taskId == _unexistedId)
        {
            Assert.True(notFound);
        }
    }


}