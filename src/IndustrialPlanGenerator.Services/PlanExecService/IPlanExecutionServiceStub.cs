using IndustrialPlanGenerator.Domain.Entities;
using IndustrialPlanGenerator.Domain.Repositories;
using IndustrialPlanGenerator.Services.Contracts.PlanExec;

public class PlanExecutionServiceStub : IPlanExecService
{
    ITaskExecutionRepository executionRepository;
    IPlanAssignmentRepository assignmentRepository;
    ITechnicianRepository technicianRepository;
    IMaintenanceTaskRepository taskRepository;


    public PlanExecutionServiceStub(ITaskExecutionRepository executionRepository, IPlanAssignmentRepository assignmentRepository, ITechnicianRepository technicianRepository, IMaintenanceTaskRepository taskRepository)
    {
        this.executionRepository = executionRepository;
        this.assignmentRepository = assignmentRepository;
        this.technicianRepository = technicianRepository;
        this.taskRepository = taskRepository;
    }

    public async Task<List<ExecProgressDto>> GetExecutionProgress(Guid? lineid, Guid userId)
    {
        List<PlanAssignment> myAssigs = (await assignmentRepository.GetByOperatorAsync(userId)).ToList();
        List<ExecProgressDto> progress = new List<ExecProgressDto>();

        foreach (PlanAssignment assignment in myAssigs)
        {
            if(lineid is Guid lineId && assignment.MaintenancePlan.LineId != lineId)
            {
                continue;
            }

            List<TaskExecution> taskExec = (await executionRepository.GetByAssigmentAsync(assignment.Id)).ToList();
            
            MyAssigDto assigDto = new MyAssigDto(assignment.Id, assignment.PlanId, assignment.AssignmentDate);
            List<PlanExecutionsDto> executions = new List<PlanExecutionsDto>();

            foreach (TaskExecution execution in taskExec)
            {
                ExecTaskDto taskDto = new ExecTaskDto(execution.MaintenanceTask.Id, execution.MaintenanceTask.Description, execution.MaintenanceTask.Criticality, execution.MaintenanceTask.SystemId);
                executions.Add(new PlanExecutionsDto(execution.Id, taskDto, execution.Completed, execution.Observations));
            }

            progress.Add(new ExecProgressDto(assigDto, executions));
        }

        return progress;
    }

    public async Task<(List<PlanExecutionsDto> executions, bool notFound, bool unauthorized)> GetExecutionbyId(Guid id, ExecUserInfo userInfo)
    {
        PlanAssignment? assignment = await assignmentRepository.GetByIdAsync(id);

        if(assignment == null)
        {
            return (new List<PlanExecutionsDto>(), true, false);
        }

        if (userInfo.isOperator)
        {
            if(assignment.OperatorId != userInfo.userId)
            {
                return (new List<PlanExecutionsDto>(), false, true);
            }
        }
        else if (userInfo.isTech)
        {
            Technician? technician = await technicianRepository.GetByIdAsync(userInfo.userId);
            if(technician == null || !technician.Lines.Select(l => l.LineId).Contains(assignment.MaintenancePlan.LineId))
            {
                return (new List<PlanExecutionsDto>(), false, true);
            }
        }

        List<TaskExecution> taskExec = (await executionRepository.GetByAssigmentAsync(assignment.Id)).ToList();
        
        List<PlanExecutionsDto> executions = new List<PlanExecutionsDto>();

        foreach (TaskExecution execution in taskExec)
        {
            ExecTaskDto taskDto = new ExecTaskDto(execution.MaintenanceTask.Id, execution.MaintenanceTask.Description, execution.MaintenanceTask.Criticality, execution.MaintenanceTask.SystemId);
            executions.Add(new PlanExecutionsDto(execution.Id, taskDto, execution.Completed, execution.Observations));
        }

        return (executions, false, false);
    }

    public async Task<(PlanExecutionsDto? execution, bool NotAssig, bool NoTaskPlan, bool IsRegistered)> CreateExecution(Guid assignationId, ExecCreateDto execinfo)
    {
        PlanAssignment? assignment = await assignmentRepository.GetByIdAsync(assignationId);

        if(assignment == null)
        {
            return (null, true, false, false);
        }

        if(!assignment.MaintenancePlan.PlanTasks.Select(t => t.TaskId).Contains(execinfo.taskId))
        {
            return (null, false, true, false);
        }
        MaintenanceTask task = (await taskRepository.GetByIdAsync(execinfo.taskId))!;
        List<TaskExecution> taskExecutions = (await executionRepository.GetByAssigmentAsync(assignationId)).Where(e => e.TaskId == execinfo.taskId).ToList();

        if(taskExecutions.Any(t => t.Completed))
        {
            return (null, false, false, true);
        }

        TaskExecution execution = new TaskExecution
        {
            Id = Guid.CreateVersion7(),
            TaskId = execinfo.taskId,
            AssignmentId = assignationId,
            Date = DateOnly.FromDateTime(DateTime.UtcNow),
            Observations = execinfo.comments,
            Completed = execinfo.fulfilled,
            PlanAssignment = assignment,
            MaintenanceTask = task,
            ReinspectionRequests = new List<ReinspectionRequest>()
        };

        await executionRepository.AddAsync(execution);

        ExecTaskDto taskDto = new ExecTaskDto(task.Id, task.Description, task.Criticality, task.SystemId);
        return (new PlanExecutionsDto(execution.Id, taskDto, execution.Completed, execution.Observations), false, false, false);
    }


}