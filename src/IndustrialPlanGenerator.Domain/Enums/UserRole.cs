namespace IndustrialPlanGenerator.Domain.Enums;

/// <summary>
/// User roles in the system.
/// </summary>
public enum UserRole
{
    /// <summary>System administrator with full access.</summary>
    Administrator,
    /// <summary>Maintenance technician.</summary>
    Technician,
    /// <summary>Production line operator.</summary>
    Operator,
    /// <summary>Plant manager who validates plans.</summary>
    PlantManager
}