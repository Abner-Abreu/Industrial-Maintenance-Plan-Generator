using IndustrialPlanGenerator.Domain.Entities;
using IndustrialPlanGenerator.Domain.Repositories;
using IndustrialPlanGenerator.Services.Contracts.PlanExec;
using IndustrialPlanGenerator.Domain.Persistence;

namespace IndustrialPlanGenerator.Services.PlanExecService;

/// <inheritdoc cref="IPlanExecutionService"/>
public sealed class PlanExecutionService(
    IUnitOfWork uow) : IPlanExecutionService
{
    public async Task<List<ExecProgressDto>> GetExecutionProgress(Guid? lineId, Guid userId)
    {
        var myAssigs = (await uow.PlanAssignments.GetByOperatorAsync(userId)).ToList();
        var progress = new List<ExecProgressDto>();

        foreach (var assignment in myAssigs)
        {
            if (lineId is Guid lineIdValue && assignment.MaintenancePlan.LineId != lineIdValue)
            {
                continue;
            }

            var taskExec = (await uow.TaskExecutions.GetByAssigmentAsync(assignment.Id)).ToList();
            var assigDto = new MyAssigDto(assignment.Id, assignment.PlanId, assignment.AssignmentDate);
            var executions = new List<PlanExecutionsDto>();

            foreach (var execution in taskExec)
            {
                var taskDto = new ExecTaskDto(execution.MaintenanceTask.Id, execution.MaintenanceTask.Description, execution.MaintenanceTask.Criticality, execution.MaintenanceTask.SystemId);
                executions.Add(new PlanExecutionsDto(execution.Id, taskDto, execution.Completed, execution.Observations, execution.Date));
            }

            progress.Add(new ExecProgressDto(assigDto, executions));
        }

        return progress;
    }

    public async Task<(List<PlanExecutionsDto> executions, bool notFound, bool unauthorized)> GetExecutionById(Guid id, ExecUserInfo userInfo)
    {
        var assignment = await uow.PlanAssignments.GetByIdAsync(id);
        if (assignment == null)
        {
            return (new List<PlanExecutionsDto>(), true, false);
        }

        if (userInfo.isOperator)
        {
            if (assignment.OperatorId != userInfo.userId)
            {
                return (new List<PlanExecutionsDto>(), false, true);
            }
        }
        else if (userInfo.isTech)
        {
            var technician = await uow.Technicians.GetWithLineAsync(userInfo.userId);
            if (technician == null || !technician.Lines.Select(l => l.LineId).Contains(assignment.MaintenancePlan.LineId))
            {
                return (new List<PlanExecutionsDto>(), false, true);
            }
        }

        var taskExec = (await uow.TaskExecutions.GetByAssigmentAsync(assignment.Id)).ToList();
        var executions = taskExec.Select(execution => new PlanExecutionsDto(
            execution.Id,
            new ExecTaskDto(execution.MaintenanceTask.Id, execution.MaintenanceTask.Description, execution.MaintenanceTask.Criticality, execution.MaintenanceTask.SystemId),
            execution.Completed,
            execution.Observations,
            execution.Date
        )).ToList();
        return (executions, false, false);
    }

    public async Task<(PlanExecutionsDto? execution, bool NotAssig, bool NoTaskPlan, bool IsRegistered)> CreateExecution(Guid assignmentId, ExecCreateDto execInfo)
    {
        var assignment = await uow.PlanAssignments.GetByIdAsync(assignmentId);
        if (assignment == null)
        {
            return (null, true, false, false);
        }

        if (!assignment.MaintenancePlan.PlanTasks.Select(t => t.TaskId).Contains(execInfo.taskId))
        {
            return (null, false, true, false);
        }

        var task = await uow.Tasks.GetByIdAsync(execInfo.taskId);
        if (task == null)
        {
            return (null, false, true, false);
        }

        var taskExecutions = (await uow.TaskExecutions.GetByAssigmentAsync(assignmentId)).Where(e => e.TaskId == execInfo.taskId).ToList();

        if (taskExecutions.Any(t => t.Completed))
        {
            return (null, false, false, true);
        }

        var execution = new TaskExecution
        {
            Id = Guid.CreateVersion7(),
            TaskId = execInfo.taskId,
            AssignmentId = assignmentId,
            Date = DateOnly.FromDateTime(DateTime.UtcNow),
            Observations = execInfo.comments,
            Completed = execInfo.fulfilled,
            ReinspectionRequests = new List<ReinspectionRequest>()
        };

        await uow.TaskExecutions.AddAsync(execution);
        await uow.SaveChangesAsync();

        var taskDto = new ExecTaskDto(task.Id, task.Description, task.Criticality, task.SystemId);
        return (new PlanExecutionsDto(execution.Id, taskDto, execution.Completed, execution.Observations, execution.Date), false, false, false);
    }
}