namespace IndustrialPlanGenerator.Domain.Entities;

using IndustrialPlanGenerator.Domain.Common;

/// <summary>
/// Represents a plant manager who validates maintenance plans.
/// </summary>
public class PlantManager : Entity, ISoftDeletable
{
    /// <inheritdoc />
    public bool IsDeleted { get; set; }

    // Navigation properties
    /// <summary>
    /// Gets or sets the plan validations performed by this manager.
    /// </summary>
    public ICollection<PlanValidation> PlanValidations { get; set; } = new List<PlanValidation>();
}