namespace IndustrialPlanGenerator.Domain.Entities;

using IndustrialPlanGenerator.Domain.Common;
using IndustrialPlanGenerator.Domain.Enums;

public class PlanValidation : Entity
{
    public required Guid MaintenancePlanId { get; set; }
    public required Guid PlantManagerId { get; set; }
    public required DateOnly ValidationDate { get; set; }
    public required string Observations { get; set; }
    public required ValidationResult Result { get; set; }
    public required bool NewPlanRequired { get; set; }

    // Navigation properties
    public MaintenancePlan MaintenancePlan { get; set; } = null!;
    public PlantManager PlantManager { get; set; } = null!;
}