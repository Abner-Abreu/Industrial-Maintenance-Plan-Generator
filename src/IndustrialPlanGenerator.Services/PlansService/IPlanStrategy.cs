using IndustrialPlanGenerator.Domain.Entities;
using IndustrialPlanGenerator.Services.Contracts.Plans;

public enum Strategy
{
    TypeAndCoverage,
    CriticalityPriority
}

public sealed class PlansRulerExceptions : Exception
{
    public int StatusCode {get; }
    public PlansRulerExceptions(string message, int statusCode) : base(message)
    {
        StatusCode = statusCode;
    }
}

public interface ISelectionTask
{
    Strategy strategy {get; }
    List<MaintenanceTask> SelectTasks(IReadOnlyList<MaintenanceTask> candidates, IReadOnlyList<MaintenanceTask>? selectionedTaks, PlanPrevParametersDto parameters);
}

public interface ISelectFactory
{
    ISelectionTask MakeFactory(Strategy strategy);
}
