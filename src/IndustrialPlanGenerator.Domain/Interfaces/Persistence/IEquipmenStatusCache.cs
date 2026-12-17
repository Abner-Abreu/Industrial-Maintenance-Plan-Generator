namespace IndustrialPlanGenerator.Domain.Persistence;

using IndustrialPlanGenerator.Domain.Telemetry;

/// <summary>
/// Cache for equipment status telemetry (RNF-03).
/// </summary>
public interface IEquipmentStatusCache
{
    /// <summary>
    /// Gets cached equipment status.
    /// </summary>
    Task<EquipmentStatus?> GetAsync(Guid equipmentId, CancellationToken ct = default);

    /// <summary>
    /// Inserts or updates equipment status in cache.
    /// </summary>
    Task UpsertAsync(EquipmentStatus status, CancellationToken ct = default);

    /// <summary>
    /// Invalidates cached equipment status.
    /// </summary>
    Task InvalidateAsync(Guid equipmentId, CancellationToken ct = default);
}