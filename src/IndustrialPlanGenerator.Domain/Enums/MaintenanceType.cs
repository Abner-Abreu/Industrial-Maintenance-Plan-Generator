namespace IndustrialPlanGenerator.Domain.Enums;

/// <summary>
/// Types of maintenance strategies.
/// </summary>
public enum MaintenanceType
{
    /// <summary>Preventive maintenance - scheduled to prevent failures.</summary>
    Preventive,
    /// <summary>Corrective maintenance - performed after failure detection.</summary>
    Corrective,
    /// <summary>Predictive maintenance - based on condition monitoring.</summary>
    Predictive
}