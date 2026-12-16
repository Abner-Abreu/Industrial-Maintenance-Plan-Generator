using IndustrialPlanGenerator.Services.Contracts.TaskBank;
using IndustrialPlanGenerator.Domain.Entities;
using IndustrialPlanGenerator.Domain.Enums;
using TaskStatus = IndustrialPlanGenerator.Domain.Entities.TaskStatus;
using IndustrialPlanGenerator.Domain.Persistence;
using IndustrialPlanGenerator.Services.Auth;

namespace IndustrialPlanGenerator.Services.TaskBank;

/// <inheritdoc cref="ITaskBankService"/>
public sealed class TaskBankService(
    IUnitOfWork uow,
    ICurrentUser currentUser) : ITaskBankService
{
    public async Task<(List<TaskDto> tasks, bool notAuthorized)> FilterTasks(TaskFilterDto filter)
    {
        if (filter.LineId == null && currentUser.Role == UserRole.Technician)
        {
            var techLineIds = (await uow.Technicians.GetWithLineAsync(currentUser.Id))?.Lines.Select(l => l.LineId).ToList() ?? [];

            var filteredTasks = new List<MaintenanceTask>();
            foreach (var lineId in techLineIds)
            {
                var tasksByLine = await uow.Tasks.FindAsync(filter.SystemId,
                lineId,
                filter.Type,
                filter.Criticality);

                filteredTasks.AddRange(tasksByLine);
            }

            return (filteredTasks.Select(t => new TaskDto(
                t.Id,
                t.Description,
                t.Type,
                t.Criticality,
                t.SystemId)).ToList(),
                false);
        }
        else if (filter.LineId == null && !(currentUser.Role == UserRole.Technician))
        {
            var filteredTasks = await uow.Tasks.FindAsync(filter.SystemId, null, filter.Type, filter.Criticality);
            return (filteredTasks.Select(t => new TaskDto(t.Id, t.Description, t.Type, t.Criticality, t.SystemId)).ToList(), false);
        }
        else if (currentUser.Role == UserRole.Technician && filter.LineId != null)
        {
            var techLineIds = (await uow.Technicians.GetWithLineAsync(currentUser.Id))?.Lines.Select(l => l.LineId).ToList() ?? [];
            if (!techLineIds.Contains(filter.LineId.Value))
            {
                return (new List<TaskDto>(), true);
            }
            var filteredTasks = await uow.Tasks.FindAsync(filter.SystemId, filter.LineId, filter.Type, filter.Criticality);
            return (filteredTasks.Select(t => new TaskDto(t.Id, t.Description, t.Type, t.Criticality, t.SystemId)).ToList(), false);
        }
        else
        {
            var filteredTasks = await uow.Tasks.FindAsync(filter.SystemId, filter.LineId, filter.Type, filter.Criticality);
            return (filteredTasks.Select(t => new TaskDto(t.Id, t.Description, t.Type, t.Criticality, t.SystemId)).ToList(), false);
        }
    }

    public async Task<(TaskDto? result, bool notFound, bool notAuthorized)> GetTaskbyId(Guid id)
    {
        var task = await uow.Tasks.GetByIdAsync(id);
        if (task == null) return (null, true, false);

        if (currentUser.Role == UserRole.Technician)
        {
            var techLineIds = (await uow.Technicians.GetWithLineAsync(currentUser.Id))?.Lines.Select(l => l.LineId).ToList() ?? [];
            if (!techLineIds.Contains(task.EquipmentSystem.LineId))
            {
                return (null, false, true);
            }
        }

        return (new TaskDto(task.Id, task.Description, task.Type, task.Criticality, task.SystemId), false, false);
    }

    public async Task<(TaskDto? result, bool exist, bool notAuthorized, bool badRequest)> CreateTask(TaskCreateDto taskInfo)
    {
        if (currentUser.Role != UserRole.Technician)
        {
            return (null, false, true, false);
        }

        var technician = await uow.Technicians.GetWithLineAsync(currentUser.Id);
        if (technician == null) return (null, false, true, false);

        var techLineIds = technician.Lines.Select(l => l.LineId).ToList();
        var system = await uow.Equipments.GetByIdAsync(taskInfo.SystemId);

        if(system == null)
        {
            return (null, false, false, true);
        }

        if (!techLineIds.Contains(system.LineId))
        {
            return (null, false, true, false);
        }

        var exist = await uow.Tasks.IsActiveTaskDuplicatedAsync(taskInfo.Description.Normalize(), taskInfo.SystemId, taskInfo.Type, taskInfo.Criticality);

        if (exist)
        {
            var similarTasks = (await uow.Tasks.FindAsync(taskInfo.SystemId, null, taskInfo.Type, taskInfo.Criticality)).ToList();
            var task = similarTasks.FirstOrDefault(st => st.Description == taskInfo.Description.Normalize());
            if (task != null)
            {
                return (new TaskDto(task.Id, task.Description.Normalize(), task.Type, task.Criticality, task.SystemId), true, false, false);
            }
        }

        var newTask = new MaintenanceTask
        {
            Id = Guid.CreateVersion7(),
            Description = taskInfo.Description.Normalize(),
            SystemId = taskInfo.SystemId,
            Criticality = taskInfo.Criticality,
            TechnicianCreatorId = currentUser.Id,
            CreationDate = DateOnly.FromDateTime(DateTime.UtcNow),
            Status = TaskStatus.Active,
            Type = taskInfo.Type,
            PlanTasks = new List<PlanTask>(),
            TaskExecutions = new List<TaskExecution>()
        };

        await uow.Tasks.AddAsync(newTask);
        await uow.SaveChangesAsync();

        return (new TaskDto(newTask.Id, newTask.Description, newTask.Type, newTask.Criticality, newTask.SystemId), false, false, false);
    }

    public async Task<(bool inValidPlan, bool notFound, bool notAuthorized)> ReclassifyTask(Guid id, TaskUpdateDto updates)
    {
        if (!(currentUser.Role == UserRole.Technician))
        {
            return (false, false, true);
        }

        var task = await uow.Tasks.GetByIdAsync(id);
        if (task == null) return (false, true, false);

        if (task.PlanTasks.Any(pt => pt.MaintenancePlan.Status == PlanStatus.Validated))
        {
            return (true, false, false);
        }

        if (task.TechnicianCreatorId != currentUser.Id)
        {
            return (false, false, true);
        }
        

        task.SystemId = updates.SystemId;
        task.Type = updates.Type;
        task.Criticality = updates.Criticality;
        uow.Tasks.Update(task);
        await uow.SaveChangesAsync();

        return (false, false, false);
    }

    public async Task<List<TaskDto>> GetDuplicatesTasks()
    {
        var tasks = (await uow.Tasks.FindAsync(null, null, null, null)).ToList();

        var duplicateGroups = tasks
            .GroupBy(t => new { t.Description, t.SystemId, t.Type, t.Criticality })
            .Where(g => g.Count() > 1)
            .Select(g => new { g.Key.Description, g.Key.SystemId, g.Key.Type, g.Key.Criticality })
            .ToList();

        var descriptions = duplicateGroups.Select(d => d.Description).Distinct().ToList();
        var candidates = tasks.Where(t => descriptions.Contains(t.Description)).ToList();

        var keys = duplicateGroups
            .Select(k => (k.Description, k.SystemId, k.Type, k.Criticality))
            .ToHashSet();

        var duplicatesTasks = candidates
            .Where(t => keys.Contains((t.Description, t.SystemId, t.Type, t.Criticality)))
            .OrderBy(t => t.Description)
            .ThenBy(t => t.SystemId)
            .ThenBy(t => t.Type)
            .ThenBy(t => t.Criticality)
            .ToList();

        return duplicatesTasks.Select(t => new TaskDto(t.Id, t.Description, t.Type, t.Criticality, t.SystemId)).ToList();
    }

    public async Task<bool> MarkDuplicateTasks(Guid id)
    {
        var task = await uow.Tasks.GetByIdAsync(id);
        if (task == null) return true;

        task.Status = TaskStatus.Duplicated;
        uow.Tasks.Update(task);
        await uow.SaveChangesAsync();

        return false;
    }
}