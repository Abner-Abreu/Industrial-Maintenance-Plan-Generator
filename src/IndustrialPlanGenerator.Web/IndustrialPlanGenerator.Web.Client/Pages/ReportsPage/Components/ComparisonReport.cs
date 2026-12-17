using IndustrialPlanGenerator.Domain.Enums;
using IndustrialPlanGenerator.Web.Client.Services.ReportsService.Models;

namespace IndustrialPlanGenerator.Web.Client.Pages.ReportsPage.Components;

/// <summary>Plan comparison grouped by line and plan. The screen and the PDF are built from it.</summary>
public sealed record ComparisonReport(string Title, IReadOnlyList<ComparisonLine> Lines);

public sealed record ComparisonLine(string Name, IReadOnlyList<ComparisonPlan> Plans);

/// <summary>One plan; it is identified by its position in the line, because PlanId can be null.</summary>
public sealed record ComparisonPlan(
    string Label, DateOnly? CreationDate, string? CreatorName, bool CriteriaMet,
    IReadOnlyList<ComparisonRow> Systems, ComparisonRow Totals)
{
    /// <summary>"yyyy-MM-dd - Creator", with only the parts that exist.</summary>
    public string Details => string.Join(" - ",
        new[] { CreationDate?.ToString("yyyy-MM-dd"), CreatorName }.Where(t => !string.IsNullOrEmpty(t)));

    public string CriteriaText => $"Balance criteria: {(CriteriaMet ? "Met" : "Not met")}";

    public string TaskCountText => Totals.Total == 1 ? "1 task" : $"{Totals.Total} tasks";

    public static ComparisonPlan From(PlanComparisonModel plan)
    {
        var systems = plan.Distribution
            .GroupBy(d => d.SystemName)
            .OrderBy(g => g.Key)
            .Select(g => ComparisonRow.From(g.Key, g))
            .ToArray();

        return new ComparisonPlan(
            plan.Label, plan.CreationDate, plan.CreatorName, plan.CriteriaMet,
            systems, ComparisonRow.From("Total", plan.Distribution));
    }
}

/// <summary>Task count by criticality of one system, or of the whole plan.</summary>
public sealed record ComparisonRow(string System, int Low, int Medium, int High)
{
    public int Total => Low + Medium + High;

    public static ComparisonRow From(string system, IEnumerable<DistributionModel> entries)
    {
        var list = entries.ToList();
        int Count(Criticality criticality) =>
            list.Where(d => d.Criticality == criticality).Sum(d => d.TaskCount);

        return new ComparisonRow(system, Count(Criticality.Low), Count(Criticality.Medium), Count(Criticality.High));
    }
}