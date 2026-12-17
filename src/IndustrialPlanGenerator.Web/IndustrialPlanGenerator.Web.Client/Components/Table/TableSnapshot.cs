namespace IndustrialPlanGenerator.Web.Client.Components.Table;

/// <summary>
/// What the table is showing at a given moment: headers (the first one is the name column's)
/// and the rows already in their visible order. SortColumn is null when the original order is shown.
/// </summary>
public sealed record TableSnapshot(
    IReadOnlyList<string> Headers,
    IReadOnlyList<IReadOnlyList<string>> Rows,
    int? SortColumn,
    bool Descending);