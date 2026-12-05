namespace IndustrialPlanGenerator.Data.Postgres;

using IndustrialPlanGenerator.Domain.Persistence;
using IndustrialPlanGenerator.Domain.Repositories;
using IndustrialPlanGenerator.Data.Postgres.Repositories;
using Microsoft.EntityFrameworkCore.Storage;

/// <summary>
/// PostgreSQL implementation of <see cref="IUnitOfWork"/>.
/// </summary>
public class UnitOfWork : IUnitOfWork
{
    /// <inheritdoc />
    public IEquipmentSystemRepository Equipments { get; }

    /// <inheritdoc />
    public IMaintenancePlanRepository Plans { get; }

    /// <inheritdoc />
    public IMaintenanceTaskRepository Tasks { get; }

    /// <inheritdoc />
    public IOperatorRepository Operators { get; }

    /// <inheritdoc />
    public IPlanAssignmentRepository PlanAssignments { get; }

    /// <inheritdoc />
    public IProductionLineRepository Line { get; }

    /// <inheritdoc />
    public IReinspectionRequestRepository ReinspectionRequests { get; }

    /// <inheritdoc />
    public IShiftRepository Shifts { get; }

    /// <inheritdoc />
    public ITaskExecutionRepository TaskExecutions { get; }

    /// <inheritdoc />
    public ITechnicianRepository Technicians { get; }

    /// <inheritdoc />
    public IUserRepository Users { get; }

    /// <inheritdoc />
    public IAdministratorRepository Administrators {get; }

    /// <inheritdoc />
    public IPlantManagerRepository PlantManagers {get; }

    private readonly AppDbContext _db;
    private IDbContextTransaction? _transaction;

    /// <summary>
    /// Initializes a new instance with all repositories.
    /// </summary>
    public UnitOfWork(AppDbContext db)
    {
        _db = db;

        Equipments = new EquipmentSystemRepository(_db);
        Plans = new MaintenancePlanRepository(_db);
        Tasks = new MaintenanceTaskRepository(_db);
        Operators = new OperatorRepository(_db);
        PlanAssignments = new PlanAssignmentRepository(_db);
        Line = new ProductionLineRepository(_db);
        ReinspectionRequests = new ReinspectionRequestRepository(_db);
        Shifts = new ShiftRepository(_db);
        TaskExecutions = new TaskExecutionRepository(_db);
        Technicians = new TechnicianRepository(_db);
        Users = new UserRepository(_db);
        Administrators = new AdministratorRepository(_db);
        PlantManagers = new PlantManagerRepository(_db);

    }

    /// <inheritdoc />
    public Task<int> SaveChangesAsync(CancellationToken ct = default) =>
        _db.SaveChangesAsync(ct);

    /// <inheritdoc />
    public async Task BeginTransactionAsync(CancellationToken ct = default) =>
        _transaction = await _db.Database.BeginTransactionAsync(ct);

    /// <inheritdoc />
    public async Task CommitAsync(CancellationToken ct = default)
    {
        if (_transaction is null) return;
        await _transaction.CommitAsync(ct);
        await _transaction.DisposeAsync();
        _transaction = null;
    }

    /// <inheritdoc />
    public async Task RollbackAsync(CancellationToken ct = default)
    {
        if (_transaction is null) return;
        await _transaction.RollbackAsync(ct);
        await _transaction.DisposeAsync();
        _transaction = null;
    }
}