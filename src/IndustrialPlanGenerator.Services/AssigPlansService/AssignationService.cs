using IndustrialPlanGenerator.Domain.Entities;
using IndustrialPlanGenerator.Domain.Enums;
using IndustrialPlanGenerator.Domain.Repositories;
using IndustrialPlanGenerator.Services.Contracts.PlanAssig;

public class AssignationServiceStub : IAssigPlans
{
    IPlanAssignmentRepository assignmentRepository;
    IMaintenancePlanRepository planRepository;
    IOperatorRepository operatorRepository;
    ITechnicianRepository technicianRepository;

    public AssignationServiceStub(IPlanAssignmentRepository assignmentRepository, IMaintenancePlanRepository planRepository, IOperatorRepository operatorRepository, ITechnicianRepository technicianRepository)
    {
        this.assignmentRepository = assignmentRepository;
        this.planRepository = planRepository;
        this.operatorRepository = operatorRepository;
        this.technicianRepository = technicianRepository;
    }

    public async Task<(AssignationDto? assignation, bool isNotValid, bool notBelongLine, bool IsDouble, bool NotFound)> CreateAssig(AssignationCreateDto assig)
    {
        MaintenancePlan? plan = await planRepository.GetByIdAsync(assig.PlanId);
        Operator? op = await operatorRepository.GetByIdAsync(assig.OperatorId);

        if(plan == null || op == null)
        {
            return (null, false, false, false, true);
        }

        PlanValidation? validation = plan.PlanValidations.OrderByDescending(pv => pv.ValidationDate).FirstOrDefault();

        if(validation == null || validation.Result == ValidationResult.Rejected)
        {
            return (null, true, false, false, false);
        }

        if(!op.Lines.Select(l => l.LineId).Contains(plan.LineId))
        {
            return (null, false, true, false, false);
        }

        if(plan.PlanAssignments.Select(pa => pa.OperatorId).Contains(op.Id))
        {
            return (null, false, false, true, false);
        }

        PlanAssignment assignment = new PlanAssignment
        {
            Id = Guid.CreateVersion7(),
            PlanId = plan.Id,
            OperatorId = op.Id,
            AssignmentDate = DateOnly.FromDateTime(DateTime.UtcNow),
            IsDeleted = false,
            MaintenancePlan = plan,
            Operator = op,
            TaskExecutions = new List<TaskExecution>()
        };
        
        await assignmentRepository.AddAsync(assignment);

        AssignationDto assignation = new AssignationDto(assignment.Id, assignment.PlanId, assignment.OperatorId, assignment.AssignmentDate);

        return (assignation, false, false, false, false);
    }

    public async Task<bool> CancelAssig(Guid id)
    {
        PlanAssignment? assignment = await assignmentRepository.GetByIdAsync(id);
        if(assignment == null)
        {
            return false;
        }
        assignment.IsDeleted = true;
        assignmentRepository.Update(assignment);
        return true;
    }

    public async Task<(List<AssignationDto>, bool unauthorized)> GetAssig(AssigUserInfo user, AssignationFilterDto filter)
    {
        Technician? technician = await technicianRepository.GetByIdAsync(user.userId);

        if (user.isTech)
        {
            if(technician == null)
            {
                return (new List<AssignationDto>(), true);
            }

            List<Guid> techLines = technician.Lines.Select(l => l.LineId).ToList();

            if (filter.lineId is Guid lineId && !techLines.Contains(lineId))
            {
                return (new List<AssignationDto>(), true);
            }

            if (filter.planId is Guid planId)
            {
                MaintenancePlan? plan = await planRepository.GetByIdAsync(planId);
                if(plan is MaintenancePlan maintenancePlan && !techLines.Contains(maintenancePlan.LineId))
                {
                    return (new List<AssignationDto>(), true);
                }
            }
        }

        List<PlanAssignment> assigs = (await assignmentRepository.FindAsync(filter.id, filter.planId, filter.operatorId, filter.lineId, filter.date)).ToList();
        return (assigs.Select(a => new AssignationDto(a.Id, a.PlanId, a.OperatorId, a.AssignmentDate)).ToList(), false);
    }
}