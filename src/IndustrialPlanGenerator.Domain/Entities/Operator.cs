namespace IndustrialPlanGenerator.Domain.Entities;

using IndustrialPlanGenerator.Domain.Common;

public class Operator : Entity, ISoftDeletable
{
    public required int Age { get; set; }

    public required Guid ShiftId { get; set; }

    public bool IsDeleted { get; set; }

    // Navigation properties
    public Shift Shift { get; set; } = null!;
    public ICollection<OperatorLine> Lines { get; set; } = new List<OperatorLine>();
    public ICollection<PlanAssignment> Plans { get; set; } = new List<PlanAssignment>();
    public ICollection<ReinspectionRequest> ReinspectionRequests { get; set; } = new List<ReinspectionRequest>();
}