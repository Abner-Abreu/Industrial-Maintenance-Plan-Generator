using IndustrialPlanGenerator.Domain.Entities;
using IndustrialPlanGenerator.Domain.Enums;
using IndustrialPlanGenerator.Domain.Repositories;
using IndustrialPlanGenerator.Services.Contracts.PlanAssig;
using IndustrialPlanGenerator.Domain.Persistence;

namespace IndustrialPlanGenerator.Services.AssigPlansService;

/// <inheritdoc cref="IAssigPlans"/>
public sealed class AssignationService(
    IUnitOfWork uow) : IAssigPlans
{
    public async Task<(AssignationDto? assignation, bool isNotValid, bool notBelongLine, bool IsDouble, bool NotFound)> CreateAssig(AssignationCreateDto assig)
    {
        var plan = await uow.Plans.GetByIdAsync(assig.PlanId);
        var op = await uow.Operators.GetWithShiftAndLinesAsync(assig.OperatorId);

        if (plan == null || op == null)
        {
            return (null, false, false, false, true);
        }

        var validation = plan.PlanValidations.OrderByDescending(pv => pv.ValidationDate).FirstOrDefault();

        if (validation == null || validation.Result == ValidationResult.Rejected)
        {
            return (null, true, false, false, false);
        }

        if (!op.Lines.Select(l => l.LineId).Contains(plan.LineId))
        {
            return (null, false, true, false, false);
        }

        if (plan.PlanAssignments.Select(pa => pa.OperatorId).Contains(op.Id))
        {
            return (null, false, false, true, false);
        }

        var assignment = new PlanAssignment
        {
            Id = Guid.CreateVersion7(),
            PlanId = plan.Id,
            OperatorId = op.Id,
            AssignmentDate = DateOnly.FromDateTime(DateTime.UtcNow),
            IsDeleted = false,
            TaskExecutions = new List<TaskExecution>()
        };

        await uow.PlanAssignments.AddAsync(assignment);
        await uow.SaveChangesAsync();

        var assignation = new AssignationDto(assignment.Id, assignment.PlanId, assignment.OperatorId, assignment.AssignmentDate);

        return (assignation, false, false, false, false);
    }

    public async Task<bool> CancelAssig(Guid id)
    {
        var assignment = await uow.PlanAssignments.GetByIdAsync(id);
        if (assignment == null)
        {
            return false;
        }
        assignment.IsDeleted = true;
        uow.PlanAssignments.Update(assignment);
        await uow.SaveChangesAsync();
        return true;
    }

    public async Task<(List<AssignationDto>, bool unauthorized)> GetAssig(AssigUserInfo user, AssignationFilterDto filter)
    {
        if (user.isTech)
        {
            var technician = await uow.Technicians.GetWithLineAsync(user.userId);
            if (technician == null)
            {
                return (new List<AssignationDto>(), true);
            }

            var techLines = technician.Lines.Select(l => l.LineId).ToList();

            if (filter.lineId is Guid lineId && !techLines.Contains(lineId))
            {
                return (new List<AssignationDto>(), true);
            }

            if (filter.planId is Guid planId)
            {
                var plan = await uow.Plans.GetByIdAsync(planId);
                if (plan != null && !techLines.Contains(plan.LineId))
                {
                    return (new List<AssignationDto>(), true);
                }
            }
        }

        var assigs = (await uow.PlanAssignments.FindAsync(filter.id, filter.planId, filter.operatorId, filter.lineId, filter.date)).ToList();
        return (assigs.Select(a => new AssignationDto(a.Id, a.PlanId, a.OperatorId, a.AssignmentDate)).ToList(), false);
    }
}