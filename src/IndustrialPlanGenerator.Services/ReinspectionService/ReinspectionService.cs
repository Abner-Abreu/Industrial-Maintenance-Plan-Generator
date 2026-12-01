using IndustrialPlanGenerator.Domain.Entities;
using IndustrialPlanGenerator.Domain.Enums;
using IndustrialPlanGenerator.Domain.Repositories;
using IndustrialPlanGenerator.Services.Contracts.Reinspection;
using System.Security.Claims;

public class ReinspectionServiceStub : IReinspectionService
{
    IReinspectionRequestRepository reinspectionRepository;
    ITaskExecutionRepository executionRepository;
    ITechnicianRepository technicianRepository;
    IMaintenanceTaskRepository taskRepository;
    IOperatorRepository operatorRepository;


    public ReinspectionServiceStub(IReinspectionRequestRepository reinspectionRepository, ITaskExecutionRepository executionRepository, ITechnicianRepository technicianRepository, IMaintenanceTaskRepository taskRepository, IOperatorRepository operatorRepository)
    {
        this.reinspectionRepository = reinspectionRepository;
        this.executionRepository = executionRepository;
        this.technicianRepository = technicianRepository;
        this.taskRepository = taskRepository;
        this.operatorRepository = operatorRepository;
    }


    public async Task<(ReinspectionDto? reinspection, bool notBelongExec, bool TechUnauthorize, bool NotFound)> GenerateReinspection(ReinspectionCreateDto data, Guid userId)
    {
        TaskExecution? execution = await executionRepository.GetByIdAsync(data.execution.executionId);
        MaintenanceTask? task = await taskRepository.GetByIdAsync(data.execution.taskId);

        if(execution == null || task == null)
        {
            return (null, false, false, true);
        }

        if(execution.PlanAssignment.OperatorId != userId)
        {
            return (null, true, false, false);
        }

        if(data.techId is Guid techId)
        {
            Technician? technician = await technicianRepository.GetByIdAsync(techId);
            if(technician != null && technician.Lines.Where(l => l.LineId == task.EquipmentSystem.LineId).Any(l => l.Permission != TechnicianPermission.Validate))
            {
                return (null, false, true, false);
            }
        }

        ReinspectionRequest reinspection = new ReinspectionRequest
        {
            Id = Guid.CreateVersion7(),
            ExecutionId = data.execution.executionId,
            OperatorId = userId,
            SupportTechnicianId = data.techId,
            RequestDate = DateOnly.FromDateTime(DateTime.UtcNow),
            Status = ReinspectionStatus.Pending,
            ManualResult = null,
            ResultDate = null,
            TaskExecution = execution,
            Operator = (await operatorRepository.GetByIdAsync(userId))!,
            Technician = data.techId is Guid technicianId? await technicianRepository.GetByIdAsync(technicianId) : null      // ???? can be null
        };

        await reinspectionRepository.AddAsync(reinspection);
        ReinspectionExecDto execDto = new ReinspectionExecDto(reinspection.TaskExecution.Id, reinspection.TaskExecution.TaskId, reinspection.TaskExecution.Observations);
        ReinspectionDto reinspectionDto = new ReinspectionDto(reinspection.Id, execDto, data.techId, reinspection.RequestDate, reinspection.Status, reinspection.ManualResult);
        return (reinspectionDto, false, false, false);
    }

    public async Task<List<ReinspectionDto>> GetReinspections(ReinspectionUserInfo userInfo, ReinspectionFilterDto filter)
    {
        List<ReinspectionDto> reinspectionDtos= new List<ReinspectionDto>();
        List<ReinspectionRequest> filteredReinsp = (await reinspectionRepository.FindAsync(filter.LineId, filter.OperatorId, filter.TechId, filter.Status)).ToList();

        if (userInfo.isOperator)
        {
            return filteredReinsp
            .Where(r => r.OperatorId == userInfo.userId)
            .Select(r => new ReinspectionDto(
                r.Id,
                new ReinspectionExecDto(r.TaskExecution.Id, r.TaskExecution.TaskId, r.TaskExecution.Observations),
                r.SupportTechnicianId
                ,r.RequestDate,
                r.Status,
                r.ManualResult)).ToList();
        }
        else if (userInfo.isTech)
        {
            Technician technician = (await technicianRepository.GetByIdAsync(userInfo.userId))!;
            return filteredReinsp
            .Where(r => technician.Lines.Select(l => l.LineId).Contains(r.TaskExecution.PlanAssignment.MaintenancePlan.LineId))
            .Select(r => new ReinspectionDto(
                r.Id,
                new ReinspectionExecDto(r.TaskExecution.Id, r.TaskExecution.TaskId, r.TaskExecution.Observations),
                r.SupportTechnicianId
                ,r.RequestDate,
                r.Status,
                r.ManualResult)).ToList();
        }
        else
        {
            return filteredReinsp
            .Select(r => new ReinspectionDto(
                r.Id,
                new ReinspectionExecDto(r.TaskExecution.Id, r.TaskExecution.TaskId, r.TaskExecution.Observations),
                r.SupportTechnicianId
                ,r.RequestDate,
                r.Status,
                r.ManualResult)).ToList();
        }
    }

    public async Task<(ReinspectionDto? reinspection, bool notFound, bool Unauthorized)> GetReinspectionsbyId(Guid id, ReinspectionUserInfo userInfo)
    {
        ReinspectionRequest? reinspection = await reinspectionRepository.GetByIdAsync(id);

        if(reinspection == null)
        {
            return (null, true, false);
        }

        ReinspectionDto reinspectionDto = new ReinspectionDto(reinspection.Id,
            new ReinspectionExecDto(reinspection.TaskExecution.Id,reinspection.TaskExecution.TaskId,reinspection.TaskExecution.Observations),
            reinspection.SupportTechnicianId,
            reinspection.RequestDate,
            reinspection.Status,
            reinspection.ManualResult);

        if (userInfo.isOperator)
        {
            if(reinspection.OperatorId != userInfo.userId)
            {
                return (null, false, true);
            }
            return (reinspectionDto, false, false);
        }
        else if (userInfo.isTech)
        {
            if(! await technicianRepository.IsAuthorizedInLineAsync(userInfo.userId, reinspection.TaskExecution.PlanAssignment.MaintenancePlan.LineId, TechnicianPermission.Validate))
            {
                return (null, false, true);
            }

            return (reinspectionDto, false, false);
        }
        else
        {
            return (reinspectionDto, false, false);
        }
    }

    public async Task<(bool notFound, bool Unauthorized)> PutReinspectionResult(Guid id, ReinspectionUserInfo userInfo, ReinspectionResultDto result)
    {
        ReinspectionRequest? reinspection = await reinspectionRepository.GetByIdAsync(id);

        if(reinspection == null)
        {
            return (true, false);
        }

        Guid lineId = reinspection.TaskExecution.PlanAssignment.MaintenancePlan.LineId;

        List<Technician> technicians = (await technicianRepository.GetByLineAsync(lineId))
        .Where(t => t.Lines.Any(l => l.LineId == lineId && l.Permission == TechnicianPermission.Validate))
        .ToList();

        if(reinspection.SupportTechnicianId != null && userInfo.userId != reinspection.SupportTechnicianId)
        {
            return (false, true);
        }

        else if (reinspection.SupportTechnicianId == null && !technicians.Select(t => t.Id).Contains(userInfo.userId))
        {
            return (false, true);
        }

        reinspection.ManualResult = result.ManualResult;
        reinspection.ResultDate = DateOnly.FromDateTime(DateTime.UtcNow);

        reinspectionRepository.Update(reinspection);

        return (false,false);
    }
}