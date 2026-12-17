namespace IndustrialPlanGenerator.Domain.Persistence;

using IndustrialPlanGenerator.Domain.Repositories;

/// <summary>
/// Unit of work interface for coordinating repository operations.
/// </summary>
public interface IUnitOfWork
{
    /// <summary>Equipment system repository.</summary>
    IEquipmentSystemRepository Equipments { get; }

    /// <summary>Maintenance plan repository.</summary>
    IMaintenancePlanRepository Plans { get; }

    /// <summary>Maintenance task repository.</summary>
    IMaintenanceTaskRepository Tasks { get; }

    /// <summary>Operator repository.</summary>
    IOperatorRepository Operators { get; }

    /// <summary>Plan assignment repository.</summary>
    IPlanAssignmentRepository PlanAssignments { get; }

    /// <summary>Production line repository.</summary>
    IProductionLineRepository Line { get; }

    /// <summary>Reinspection request repository.</summary>
    IReinspectionRequestRepository ReinspectionRequests { get; }

    /// <summary>Shift repository.</summary>
    IShiftRepository Shifts { get; }

    /// <summary>Task execution repository.</summary>
    ITaskExecutionRepository TaskExecutions { get; }

    /// <summary>Technician repository.</summary>
    ITechnicianRepository Technicians { get; }

    /// <summary>User repository.</summary>
    IUserRepository Users { get; }

    /// <summary>Administrator repository.</summary>
    IAdministratorRepository Administrators {get;}
    
    /// <summary>Plant Manager repository repository.</summary>
    IPlantManagerRepository PlantManagers {get;}

    /// <summary>
    /// Saves all pending changes.
    /// </summary>
    Task<int> SaveChangesAsync(CancellationToken ct = default);

    /// <summary>
    /// Begins a database transaction.
    /// </summary>
    Task BeginTransactionAsync(CancellationToken ct = default);

    /// <summary>
    /// Commits the current transaction.
    /// </summary>
    Task CommitAsync(CancellationToken ct = default);

    /// <summary>
    /// Rolls back the current transaction.
    /// </summary>
    Task RollbackAsync(CancellationToken ct = default);
}