namespace IndustrialPlanGenerator.Web.Client.Pages.ReportsPage;

public partial class ReportsPage
{
    /// <summary>
    /// Help text of each report, shown by the "?" button. The key is the slug of the section.
    /// A report without an entry, or with an empty text, does not show the button.
    /// </summary>
    private static readonly Dictionary<string, string> Hints = new()
    {
        ["plans"] = "",
        ["executed-tasks"] =
            "Top 10 tasks of the line, most executed first. Sort by System or Criticality to group the rows.",
        ["performance"] =
            "One row per operator for the selected plan: overall compliance and compliance by criticality. " +
            "An empty cell means there are no executions.",
        ["reinspection"] =
            "One row per operator who requested a reinspection. The shift average and the percentage of " +
            "operators who requested one repeat on every row of the same shift.",
        ["comparison"] =
            "Plans are grouped by line. Each table shows the number of tasks by system and criticality, " +
            "with totals in the last row and column.",
        ["correlation"] =
            "One row per line with the compliance rate of each criticality level. " +
            "An empty cell means there are no executions.",
        ["non-compliance"] =
            "Top 10 tasks across the selected lines, highest non-compliance first.",
    };
}