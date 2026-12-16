using IndustrialPlanGenerator.Domain.Entities;
using IndustrialPlanGenerator.Domain.Enums;
using IndustrialPlanGenerator.Services.Contracts.Reinspection;
using IndustrialPlanGenerator.Domain.Persistence;
using IndustrialPlanGenerator.Services.Auth;

namespace IndustrialPlanGenerator.Services.Reinspection;

/// <inheritdoc cref="IReinspectionService"/>
public sealed class ReinspectionService(
    IUnitOfWork uow,
    ICurrentUser currentUser) : IReinspectionService
{
    public async Task<(ReinspectionDto? reinspection, bool notBelongExec, bool TechUnauthorize, bool NotFound)> GenerateReinspection(ReinspectionCreateDto data)
    {
        var execution = await uow.TaskExecutions.GetByIdAsync(data.execution.executionId);
        var task = await uow.Tasks.GetByIdAsync(data.execution.taskId);

        if (execution == null || task == null)
        {
            return (null, false, false, true);
        }

        if (execution.PlanAssignment.OperatorId != currentUser.Id)
        {
            return (null, true, false, false);
        }

        if (data.techId is Guid techId)
        {
            var technician = await uow.Technicians.GetWithLineAsync(techId);
            if (technician != null && technician.Lines.Where(l => l.LineId == task.EquipmentSystem.LineId).Any(l => l.Permission != TechnicianPermission.Validate))
            {
                return (null, false, true, false);
            }
        }

        var reinspection = new ReinspectionRequest
        {
            Id = Guid.CreateVersion7(),
            ExecutionId = data.execution.executionId,
            OperatorId = currentUser.Id,
            SupportTechnicianId = data.techId,
            RequestDate = DateOnly.FromDateTime(DateTime.UtcNow),
            Status = ReinspectionStatus.Pending,
            ManualResult = null,
            ResultDate = null
        };

        await uow.ReinspectionRequests.AddAsync(reinspection);
        await uow.SaveChangesAsync();

        var execDto = new ReinspectionExecDto(reinspection.TaskExecution.Id, reinspection.TaskExecution.TaskId, reinspection.TaskExecution.Observations);
        var reinspectionDto = new ReinspectionDto(reinspection.Id, execDto, data.techId, reinspection.RequestDate, reinspection.Status, reinspection.ManualResult);
        return (reinspectionDto, false, false, false);
    }

    public async Task<List<ReinspectionDto>> GetReinspections(ReinspectionFilterDto filter)
    {
        var filteredReinsp = (await uow.ReinspectionRequests.FindAsync(filter.LineId, filter.OperatorId, filter.TechId, filter.Status)).ToList();

        if (currentUser.Role == UserRole.Operator)
        {
            return filteredReinsp
                .Where(r => r.OperatorId == currentUser.Id)
                .Select(r => new ReinspectionDto(
                    r.Id,
                    new ReinspectionExecDto(r.TaskExecution.Id, r.TaskExecution.TaskId, r.TaskExecution.Observations),
                    r.SupportTechnicianId,
                    r.RequestDate,
                    r.Status,
                    r.ManualResult,
                    r.ResultDate)).ToList();
        }
        else if (currentUser.Role == UserRole.Technician)
        {
            var technician = await uow.Technicians.GetWithLineAsync(currentUser.Id);
            if (technician == null) return new List<ReinspectionDto>();
            
            return filteredReinsp
                .Where(r => technician.Lines.Select(l => l.LineId).Contains(r.TaskExecution.PlanAssignment.MaintenancePlan.LineId))
                .Select(r => new ReinspectionDto(
                    r.Id,
                    new ReinspectionExecDto(r.TaskExecution.Id, r.TaskExecution.TaskId, r.TaskExecution.Observations),
                    r.SupportTechnicianId,
                    r.RequestDate,
                    r.Status,
                    r.ManualResult,
                    r.ResultDate)).ToList();
        }
        else
        {
            return filteredReinsp
                .Select(r => new ReinspectionDto(
                    r.Id,
                    new ReinspectionExecDto(r.TaskExecution.Id, r.TaskExecution.TaskId, r.TaskExecution.Observations),
                    r.SupportTechnicianId,
                    r.RequestDate,
                    r.Status,
                    r.ManualResult,
                    r.ResultDate)).ToList();
        }
    }

    public async Task<(ReinspectionDto? reinspection, bool notFound, bool Unauthorized)> GetReinspectionsbyId(Guid id)
    {
        var reinspection = await uow.ReinspectionRequests.GetByIdAsync(id);

        if (reinspection == null)
        {
            return (null, true, false);
        }

        var reinspectionDto = new ReinspectionDto(reinspection.Id,
            new ReinspectionExecDto(reinspection.TaskExecution.Id, reinspection.TaskExecution.TaskId, reinspection.TaskExecution.Observations),
            reinspection.SupportTechnicianId,
            reinspection.RequestDate,
            reinspection.Status,
            reinspection.ManualResult,
            reinspection.ResultDate);

        if (currentUser.Role == UserRole.Operator)
        {
            if (reinspection.OperatorId != currentUser.Id)
            {
                return (null, false, true);
            }
            return (reinspectionDto, false, false);
        }
        else if (currentUser.Role == UserRole.Technician)
        {
            var lineId = reinspection.TaskExecution.PlanAssignment.MaintenancePlan.LineId;
            if (!await uow.Technicians.IsAuthorizedInLineAsync(currentUser.Id, lineId, TechnicianPermission.Validate))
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

    public async Task<(bool notFound, bool Unauthorized, bool unprocessableEntity)> PutReinspectionResult(Guid id, ReinspectionResultDto result)
    {
        var reinspection = await uow.ReinspectionRequests.GetByIdAsync(id);

        if (reinspection == null)
        {
            return (true, false, false);
        }

        if(reinspection.Status != ReinspectionStatus.InProgress)
        {
            return (false, false, true);
        }

        if (reinspection.SupportTechnicianId != null && currentUser.Id != reinspection.SupportTechnicianId)
        {
            return (false, true, false);
        }

        reinspection.ManualResult = result.ManualResult;
        reinspection.ResultDate = DateOnly.FromDateTime(DateTime.UtcNow);
        reinspection.Status = ReinspectionStatus.Completed;

        uow.ReinspectionRequests.Update(reinspection);
        await uow.SaveChangesAsync();

        return (false, false, false);
    }

    public async Task<(bool notFound, bool Unauthorized, bool unprocessableEntity)> PutReinspectionStatus(Guid id)
    {
        var reinspection = await uow.ReinspectionRequests.GetByIdAsync(id);

        if (reinspection == null)
        {
            return (true, false, false);
        }

        if(reinspection.Status != ReinspectionStatus.Pending)
        {
            return (false, false, true);
        }

        var lineId = reinspection.TaskExecution.PlanAssignment.MaintenancePlan.LineId;

        if (reinspection.SupportTechnicianId != null && currentUser.Id != reinspection.SupportTechnicianId)
        {
            return (false, true, false);
        }

        else if (reinspection.SupportTechnicianId == null && !await uow.Technicians.IsAuthorizedInLineAsync(currentUser.Id, lineId, TechnicianPermission.Validate))
        {
            return (false, true, false);
        }

        if (reinspection.SupportTechnicianId == null)
        {
            reinspection.SupportTechnicianId = currentUser.Id;
            reinspection.Technician = (await uow.Technicians.GetByIdAsync(currentUser.Id))!;
        }

        reinspection.Status = ReinspectionStatus.InProgress;

        uow.ReinspectionRequests.Update(reinspection);
        await uow.SaveChangesAsync();

        return (false, false, false);
    }
}