namespace IndustrialPlanGenerator.Domain.Enums;

/// <summary>
/// Permission levels for technicians on production lines.
/// </summary>
public enum TechnicianPermission
{
    /// <summary>Can generate maintenance plans.</summary>
    Generate,
    /// <summary>Can validate maintenance plans.</summary>
    Validate
}