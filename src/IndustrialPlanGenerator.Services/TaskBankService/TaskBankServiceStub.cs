using IndustrialPlanGenerator.Services.Contracts.TaskBank;
using IndustrialPlanGenerator.Domain.Entities;
using TaskStatus = IndustrialPlanGenerator.Domain.Entities.TaskStatus;
using IndustrialPlanGenerator.Domain.Repositories;

public class TaskBankServiceStub : ITaskBankService
{
    private readonly IMaintenanceTaskRepository taskRepository;
    private readonly ITechnicianRepository technicianRepository;
    private readonly IEquipmentSystemRepository equipmentSystemRepository;

    public TaskBankServiceStub(IMaintenanceTaskRepository taskRepository, ITechnicianRepository technicianRepository, IEquipmentSystemRepository equipmentSystemRepository)
    {
        this.taskRepository = taskRepository;
        this.technicianRepository = technicianRepository;
        this.equipmentSystemRepository = equipmentSystemRepository;
    }


    public async Task<(List<TaskDto> tasks, bool notAuthorized)> FilterTasks(TaskUserTechInfo techInfo, TaskFilterDto filter)
    {
        Technician userTech;
        List<Guid> techLineIds = new List<Guid>();
        if (techInfo.isTech)
        {
            userTech = (await technicianRepository.GetByIdAsync(techInfo.techId))!;
            techLineIds = userTech.Lines.Select(line => line.LineId).ToList();
        }

        if(filter.LineId == null && techInfo.isTech)
        {
            List<MaintenanceTask> filteredTasks = new List<MaintenanceTask>();
            foreach (Guid lineId in techLineIds)
            {
                var TasksbyLine = await taskRepository.FindAsync(filter.SystemId, lineId, filter.Type, filter.Criticality);
                filteredTasks.Concat(TasksbyLine);
            }

            return (filteredTasks.Select(t => new TaskDto(t.Id, t.Description, t.Type, t.Criticality, t.SystemId)).ToList(), false);
        }
        else if(filter.LineId == null && !techInfo.isTech)
        {
            var filteredTasks = await taskRepository.FindAsync(filter.SystemId, null, filter.Type, filter.Criticality);
            return (filteredTasks.Select(t => new TaskDto(t.Id, t.Description, t.Type, t.Criticality, t.SystemId)).ToList(), false);
        }
        else if(techInfo.isTech && filter.LineId != null && !techLineIds.Any(l => l == filter.LineId))
        {
            return (new List<TaskDto>(), true);
        }
        else
        {
            var filteredTasks = await taskRepository.FindAsync(filter.SystemId, filter.LineId, filter.Type, filter.Criticality);
            return (filteredTasks.Select(t => new TaskDto(t.Id, t.Description, t.Type, t.Criticality, t.SystemId)).ToList(), false);
        }
    }

    public async Task<(TaskDto? result, bool notFound, bool notAuthorized)> GetTaskbyId(TaskUserTechInfo techInfo, Guid id)
    {
        Technician userTech;
        List<Guid> techLineIds = new List<Guid>();
        if (techInfo.isTech)
        {
            userTech = (await technicianRepository.GetByIdAsync(techInfo.techId))!;
            techLineIds = userTech.Lines.Select(line => line.LineId).ToList();
        }

        MaintenanceTask? task = await taskRepository.GetByIdAsync(id);

        if(task == null)
        {
            return (null, true, false);
        }
        else if(techInfo.isTech && !techLineIds.Any(l => l == task.EquipmentSystem.LineId))
        {
            return (null, false, true);
        }
        else
        {
            return (new TaskDto(task.Id, task.Description, task.Type, task.Criticality, task.SystemId), false, false);
        }
    }

    public async Task<(TaskDto? result, bool exist, bool notAuthorized, bool badRequest)> CreateTask(TaskUserTechInfo techInfo, TaskCreateDto taskinfo)
    {
        Technician userTech = (await technicianRepository.GetByIdAsync(techInfo.techId))!;
        List<Guid> techLineIds = userTech.Lines.Select(line => line.LineId).ToList();
        EquipmentSystem? system = await equipmentSystemRepository.GetByIdAsync(taskinfo.SystemId);

        if(system == null)
        {
            return (null, false, false, true);
        }

        if (!techLineIds.Any(l => l == system.LineId))
        {
            return (null, false, true, false);
        }

        bool exist = await taskRepository.IsActiveTaskDuplicatedAsync(taskinfo.Description.Normalize(), taskinfo.SystemId, taskinfo.Type, taskinfo.Criticality);

        if(exist)
        {
            List<MaintenanceTask> similarTasks = (await taskRepository.FindAsync(taskinfo.SystemId, null, taskinfo.Type, taskinfo.Criticality)).ToList();
            MaintenanceTask task = similarTasks.FirstOrDefault(st => st.Description == taskinfo.Description.Normalize())!;
            return(new TaskDto(task.Id, task.Description.Normalize(), task.Type, task.Criticality, task.SystemId), true, false, false);
        }

        // Create new task
        Technician technician = (await technicianRepository.GetByIdAsync(techInfo.techId))!;

        MaintenanceTask newTask = new MaintenanceTask
        {
            Id = Guid.CreateVersion7(),
            Description = taskinfo.Description.Normalize(),
            SystemId = taskinfo.SystemId,
            Criticality = taskinfo.Criticality,
            TechnicianCreatorId = techInfo.techId,
            CreationDate = DateOnly.FromDateTime(DateTime.UtcNow),
            Status = TaskStatus.Active,
            Type = taskinfo.Type,
            EquipmentSystem = system,
            Technician = technician,
            PlanTasks = new List<PlanTask>(),
            TaskExecutions = new List<TaskExecution>()
        };

        await taskRepository.AddAsync(newTask);
        TaskDto results = new TaskDto(newTask.Id, newTask.Description, newTask.Type, newTask.Criticality, newTask.SystemId);

        return (results, false, false, false);
    }

    public async Task<(bool inValidPlan, bool notFound, bool notAuthorized)> ReclassifyTask(Guid id, TaskUserTechInfo techInfo, TaskUpdateDto updates)
    {
        // Find Maintenance Task
        MaintenanceTask? task = await taskRepository.GetByIdAsync(id);

        // If not found
        if (task == null)
        {
            return (false, true, false);
        }

        if (task.PlanTasks.Any(pt => pt.MaintenancePlan.Status == PlanStatus.Validated))
        {
            return (true, false, false);
        }

        Technician userTech = (await technicianRepository.GetByIdAsync(techInfo.techId))!;

        if(task.TechnicianCreatorId != userTech.Id)
        {
            return (false, false, true);
        }

        // Update Task
        task.SystemId = updates.SystemId;
        task.Type = updates.Type;
        task.Criticality = updates.Criticality;

        taskRepository.Update(task);

        return(false, false, false);
    }

    public async Task<List<TaskDto>> GetDuplicatesTasks()
    {
        // Obtain All Tasks
        List<MaintenanceTask> tasks = (await taskRepository.FindAsync(null, null, null, null)).ToList();

        // Obtain Duplicates values (Description, SystemId, Type, Criticality)
        var duplicatesValues = tasks
        .GroupBy(t => new {t.Description, t.SystemId, t.Type, t.Criticality})
        .Where(g => g.Count() > 1)
        .Select(g => new
        {
            g.Key.Description,
            g.Key.SystemId,
            g.Key.Type,
            g.Key.Criticality
        })
        .ToList();

        // Obtain Descriptions (All distinct) of all duplicates values
        var descriptions = duplicatesValues.Select(d => d.Description).Distinct().ToList();

        // Obtain candidates with same descriptions
        List<MaintenanceTask> candidates = tasks.Where(t => descriptions.Contains(t.Description)).ToList();

        // Create keys of Duplicates Values
        var Keys = duplicatesValues
        .Select(k => (k.Description, k.SystemId, k.Type, k.Criticality))
        .ToHashSet();

        // Obtain Duplicates Tasks that contain a Key in their body
        List<MaintenanceTask> duplicatesTasks = candidates
        .Where(t => Keys.Contains((t.Description, t.SystemId, t.Type, t.Criticality)))
        .OrderBy(t => t.Description)
        .OrderBy(t => t.SystemId)
        .OrderBy(t => t.Type)
        .OrderBy(t => t.Criticality)
        .ToList();

        return duplicatesTasks.Select(t => new TaskDto(t.Id, t.Description, t.Type, t.Criticality, t.SystemId)).ToList();
    }

    public async Task<bool> MarkDuplicateTasks(Guid id)
    {
        MaintenanceTask? task = await taskRepository.GetByIdAsync(id);
        
        if(task == null)
        {
            return true;
        }

        task.Status = TaskStatus.Duplicated;
        taskRepository.Update(task);

        return false;
    }

}