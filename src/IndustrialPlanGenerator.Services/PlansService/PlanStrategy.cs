using System.Collections;
using IndustrialPlanGenerator.Domain.Entities;
using IndustrialPlanGenerator.Domain.Enums;
using IndustrialPlanGenerator.Services.Contracts.Plans;

public class SelectFactory : ISelectFactory
{
    private readonly IReadOnlyDictionary<Strategy, ISelectionTask> _strategies;

    public SelectFactory(IEnumerable<ISelectionTask> strategies)
    {
        _strategies = strategies.ToDictionary(e => e.strategy);
    }

    public ISelectionTask MakeFactory(Strategy strategy)
    {
        if (!_strategies.TryGetValue(strategy, out var Implementation))
        {
            throw new PlansRulerExceptions($"Non suported Strategy", 400);
        }

        return Implementation;
    }
}


public sealed class SelectionbyTypeAndCoverage : ISelectionTask
{
    public Strategy strategy => Strategy.TypeAndCoverage;

    public List<MaintenanceTask> SelectTasks(IReadOnlyList<MaintenanceTask> candidates, IReadOnlyList<MaintenanceTask>? selectedTasks, PlanPrevParametersDto parameters)
    {
        List<MaintenanceTask> selected = new List<MaintenanceTask>();
        List<MaintenanceTask> remainingTasks = candidates.ToList();

        HashSet<Guid> systemCoverage = new HashSet<Guid>();

        Dictionary<MaintenanceType, int> typeCounter = new Dictionary<MaintenanceType, int>
        {
            [MaintenanceType.Corrective] = 0,
            [MaintenanceType.Predictive] = 0,
            [MaintenanceType.Preventive] = 0
        };

        while(selected.Count < parameters.TotalTasks && remainingTasks.Count > 0)
        {
            MaintenanceTask First = remainingTasks
            .OrderByDescending(t => CalculateType(t.Type, typeCounter, parameters, selected.Count))
            .ThenByDescending(t => !systemCoverage.Contains(t.SystemId)? 1 : 0)
            .ThenByDescending(t => TranslateCriticality(t.Criticality))
            .ThenBy(t => t.Id)
            .First();
            
            remainingTasks.Remove(First);

            if (selectedTasks == null || selectedTasks.Count == 0 || selectedTasks.Contains(First))
            {
                selected.Add(First);
                systemCoverage.Add(First.SystemId);
                typeCounter[First.Type] ++;
            }
        }
        return selected;
    }

    private static double CalculateType(MaintenanceType type, Dictionary<MaintenanceType, int> count, PlanPrevParametersDto desiredParameters, int totalTasks){
        double desiredValue = type switch
        {
            MaintenanceType.Corrective => desiredParameters.CorrectiveProportion,
            MaintenanceType.Predictive => desiredParameters.PredictiveProportion,
            MaintenanceType.Preventive => desiredParameters.PreventiveProportion,
            _ => 0
        };

        if (totalTasks == 0){
            return desiredValue;
        }

        double actualProp = count[type] / totalTasks;

        return desiredValue - actualProp;
    }

    private int TranslateCriticality(Criticality criticality)
    {
        switch (criticality)
        {
            case Criticality.High:
                return 3;
            
            case Criticality.Medium:
                return 2;
            
            case Criticality.Low:
                return 1;
            
            default:
                return 0;
        }
    }
}

public class SelectbyCriticality : ISelectionTask
{
    public Strategy strategy => Strategy.CriticalityPriority;

    public List<MaintenanceTask> SelectTasks(IReadOnlyList<MaintenanceTask> candidates, IReadOnlyList<MaintenanceTask>? selectionedTaks, PlanPrevParametersDto parameters)
    {
        List<MaintenanceTask> selected = new List<MaintenanceTask>();

        List<MaintenanceTask> sortedTasks = candidates
        .OrderByDescending(t => TranslateCriticality(t.Criticality))
        .ThenBy(t => t.Id)
        .ToList();

        while(selected.Count < parameters.TotalTasks && sortedTasks.Count > 0)
        {
            MaintenanceTask First = sortedTasks.First();
            if(selectionedTaks == null || selectionedTaks.Count == 0 || selectionedTaks.Contains(First))
            {
                selected.Add(First);
            }
            sortedTasks.Remove(First);
        }
        return selected;
    }

    private int TranslateCriticality(Criticality criticality)
    {
        switch (criticality)
        {
            case Criticality.High:
                return 3;
            
            case Criticality.Medium:
                return 2;
            
            case Criticality.Low:
                return 1;
            
            default:
                return 0;
        }
    }
}


public sealed class CriteriaCheck
{
    public bool insuficientTasks {get; private set; }       // If there are less task than expected
    public bool minCriticality {get; private set; }         // If there are a task with criticality less than expected
    public bool minSysCoverage {get; private set; }         // If there are a less systems coverage than expected
    public Dictionary<MaintenanceType, int> typeCounter {get; private set;}
    public int totalTasks {get; private set;}
    public double systemCoverage {get; private set;}

    public CriteriaCheck(){
        insuficientTasks = false;
        minCriticality = false;
        minSysCoverage = false;
        typeCounter = new Dictionary<MaintenanceType, int>
        {
            [MaintenanceType.Corrective] = 0,
            [MaintenanceType.Predictive] = 0,
            [MaintenanceType.Preventive] = 0
        };
        totalTasks = 0;
        systemCoverage = 0;
    }

    public void Analize(List<MaintenanceTask> tasks, PlanPrevParametersDto parameters, int totalSystemsInLine = 0)
    {
        totalTasks = tasks.Count;
        if (totalTasks < parameters.TotalTasks)
        {
            insuficientTasks = true;
        }

        // minCriticality = true when ALL tasks meet minimum criticality (NO task below MinCrit)
        if (!tasks.Any(t => TranslateCriticality(t.Criticality) < TranslateCriticality(parameters.MinCrit)))
        {
            minCriticality = true;
        }

        HashSet<Guid> systemIds = new HashSet<Guid>();

        foreach (MaintenanceTask task in tasks)
        {
            systemIds.Add(task.SystemId);
            typeCounter[task.Type]++;
        }

        // Calculate system coverage as a ratio (0-1)
        if (totalSystemsInLine > 0)
        {
            systemCoverage = (double)systemIds.Count / totalSystemsInLine;
        }
        else
        {
            // Fallback: if total systems unknown, use count (but cannot validate against ratio)
            systemCoverage = systemIds.Count;
        }

        // minSysCoverage = true when achieved coverage meets or exceeds required ratio
        if (totalSystemsInLine > 0 && systemCoverage >= parameters.SystemCoverage)
        {
            minSysCoverage = true;
        }
    }

    private int TranslateCriticality(Criticality criticality)
    {
        switch (criticality)
        {
            case Criticality.High:
                return 3;
            
            case Criticality.Medium:
                return 2;
            
            case Criticality.Low:
                return 1;
            
            default:
                return 0;
        }
    }
}