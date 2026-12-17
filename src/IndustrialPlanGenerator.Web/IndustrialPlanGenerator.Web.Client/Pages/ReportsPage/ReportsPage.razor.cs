using System.Net.Http.Json;
using IndustrialPlanGenerator.Domain.Enums;
using IndustrialPlanGenerator.Services.Contracts.Lines;
using IndustrialPlanGenerator.Web.Client.Components.Table;
using IndustrialPlanGenerator.Web.Client.Services.ReportsService;
using IndustrialPlanGenerator.Web.Client.Services.ReportsService.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace IndustrialPlanGenerator.Web.Client.Pages.ReportsPage;

/// <summary>Reports page: a list of reports on the left, the selected one as an exportable table.</summary>
public partial class ReportsPage : IAsyncDisposable
{
    [Inject] private IReportsService ReportsService { get; set; } = default!;
    [Inject] private HttpClient Http { get; set; } = default!;
    [Inject] private IJSRuntime Js { get; set; } = default!;

    /// <summary>One entry of the left list.</summary>
    private sealed record ReportSection(string Slug, string Title, string Subtitle, bool MultiLine);

    /// <summary>What every view produces: the input of the table and of the PDF.</summary>
    private sealed record ReportTable(string Title, string NameTitle, string[] Titles, string[][] Rows);

    private static readonly ReportSection[] Sections =
    [
        new("plans", "Plan creation", "Date, creator and proportions", false),
        new("executed-tasks", "Most executed tasks", "Ranking by line", false),
        new("performance", "Operator performance", "Compliance by plan", false),
        new("reinspection", "Reinspection", "Comparison by shift", false),
        new("comparison", "Plan comparison", "Distribution and balance", true),
        new("correlation", "Criticality and performance", "Compliance by criticality", true),
        new("non-compliance", "Least fulfilled tasks", "Top 10", true)
    ];

    private ReportSection _current = Sections[0];
    private IReadOnlyList<LineSummaryDto>? _lines;

    // Both selections live in the page, so they survive a change of section.
    private Guid _selectedLineId;
    private readonly HashSet<Guid> _selectedLineIds = [];

    // Plans of the line in _plansLineId, used by the plan filter of the performance report.
    private IReadOnlyList<PlanReportModel> _plans = [];
    private Guid? _plansLineId;
    private Guid _selectedPlanId;

    private ReportTable? _report;
    private SortableTable? _table;
    private bool _isLoading;
    private string? _error;
    private bool _canRetry;

    private bool _isExporting;
    private string? _exportError;
    private IJSObjectReference? _downloadModule;

    private CancellationTokenSource? _loadCts;

    protected override async Task OnInitializedAsync()
    {
        await LoadLinesAsync();
        await LoadReportAsync();
    }

    private Task SelectSectionAsync(ReportSection section)
    {
        _current = section;
        return LoadReportAsync();
    }

    private async Task LoadLinesAsync()
    {
        _isLoading = true;
        _error = null;

        try
        {
            _lines = await ReportsService.LoadLinesAsync();

            if (_lines.Count > 0)
            {
                _selectedLineId = _lines[0].Id;
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or UnauthorizedAccessException or OperationCanceledException)
        {
            _error = "The lines could not be loaded.";
            _canRetry = true;
        }
        finally
        {
            _isLoading = false;
        }
    }

    private async Task RetryAsync()
    {
        if (_lines is null)
            await LoadLinesAsync();

        await LoadReportAsync();
    }

    private Task ToggleLineAsync(Guid lineId, bool selected)
    {
        if (selected)
            _selectedLineIds.Add(lineId);
        else
            _selectedLineIds.Remove(lineId);

        return LoadReportAsync();
    }

    private async Task LoadReportAsync()
    {
        // Without lines there is nothing to load; keep the message of LoadLinesAsync, if any.
        if (_lines is null || _lines.Count == 0)
            return;

        // A newer request cancels the previous one, so a late answer never overwrites the screen.
        _loadCts?.Cancel();
        _loadCts = new CancellationTokenSource();
        var token = _loadCts.Token;

        _report = null;
        _error = null;
        _exportError = null;

        if (_current.MultiLine && _selectedLineIds.Count == 0)
        {
            _isLoading = false;
            return;
        }

        _isLoading = true;

        try
        {
            var report = await BuildReportAsync(_current, token);
            if (token.IsCancellationRequested)
                return;

            _report = report;
        }
        catch (Exception) when (token.IsCancellationRequested)
        {
            return;
        }
        catch (UnauthorizedAccessException)
        {
            _error = _current.MultiLine
                ? "You do not have access to the reports of one of the selected lines."
                : "You do not have access to the reports of this line.";
            _canRetry = false;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException)
        {
            _error = "The report could not be loaded.";
            _canRetry = true;
        }

        _isLoading = false;
    }

    /// <summary>
    /// Each iteration adds one case here: load with the service and convert to title, columns and rows.
    /// Null means the view is not implemented yet.
    /// </summary>
    private Task<ReportTable?> BuildReportAsync(ReportSection section, CancellationToken ct) =>
        section.Slug switch
        {
            "plans" => BuildPlansReportAsync(ct),
            "executed-tasks" => BuildExecutedTasksReportAsync(ct),
            "performance" => BuildPerformanceReportAsync(ct),
            "reinspection" => BuildReinspectionReportAsync(ct),
            "comparison" => BuildComparisonReportAsync(ct),
            "correlation" => BuildCorrelationReportAsync(ct),
            "non-compliance" => BuildNonComplianceReportAsync(ct),
            _ => Task.FromResult<ReportTable?>(null)
        };

    /// <summary>Plan creation (RF-27): newest plans first.</summary>
    private async Task<ReportTable?> BuildPlansReportAsync(CancellationToken ct)
    {
        // Read the selection before awaiting: the user may change it while the request is running.
        var line = _lines!.First(l => l.Id == _selectedLineId);
        var plans = await ReportsService.LoadLinePlansAsync(line.Id, ct);

        var rows = plans
            .OrderByDescending(p => p.CreationDate)
            .Select(ToPlanRow)
            .ToArray();

        return new ReportTable(
            $"Plan creation - {line.Name}",
            "Creation date",
            ["Creator", "Preventive", "Corrective", "Predictive"],
            rows);
    }

    private static string[] ToPlanRow(PlanReportModel plan)
    {
        // Accepts fractions (0 to 1) and percentages (0 to 100): the three proportions add up to the whole.
        var scale = plan.Preventive + plan.Corrective + plan.Predictive <= 1.01 ? 100 : 1;

        // Whole numbers, so the text order of the table matches the numeric order.
        string Percent(double value) => $"{Math.Round(value * scale):0}%";

        return
        [
            plan.CreationDate.ToString("yyyy-MM-dd"),
            plan.CreatorName,
            Percent(plan.Preventive),
            Percent(plan.Corrective),
            Percent(plan.Predictive)
        ];
    }

    /// <summary>Most executed tasks (RF-18): the ranking of the line, most executed first.</summary>
    private async Task<ReportTable?> BuildExecutedTasksReportAsync(CancellationToken ct)
    {
        var line = _lines!.First(l => l.Id == _selectedLineId);
        var tasks = await ReportsService.LoadMostExecutedTasksAsync(line.Id, ct: ct);

        // Sorting by system or criticality groups the rows; ties keep this ranking order.
        var rows = tasks
            .OrderByDescending(t => t.Executions)
            .Select(t => new[] { t.Description, t.SystemName, t.Criticality.ToString(), t.Executions.ToString() })
            .ToArray();

        return new ReportTable(
            $"Most executed tasks - {line.Name}",
            "Task",
            ["System", "Criticality", "Executions"],
            rows);
    }

    /// <summary>Operator performance (RF-20): compliance of each operator in the selected plan.</summary>
    private async Task<ReportTable?> BuildPerformanceReportAsync(CancellationToken ct)
    {
        var line = _lines!.First(l => l.Id == _selectedLineId);

        // The plans are loaded again only when the line changes; the newest one is selected.
        if (_plansLineId != line.Id)
        {
            var plans = await ReportsService.LoadLinePlansAsync(line.Id, ct);
            ct.ThrowIfCancellationRequested();

            _plans = plans.OrderByDescending(p => p.CreationDate).ToArray();
            _plansLineId = line.Id;
            _selectedPlanId = _plans.Count > 0 ? _plans[0].PlanId : Guid.Empty;
        }

        string[] titles = ["Total", "Low", "Medium", "High"];

        var plan = _plans.FirstOrDefault(p => p.PlanId == _selectedPlanId);
        if (plan is null)
            return new ReportTable($"Operator performance - {line.Name}", "Operator", titles, []);

        var title = $"Operator performance - {line.Name} - plan {PlanLabel(plan)}";
        var operators = await ReportsService.LoadOperatorPerformanceAsync(line.Id, plan.PlanId, ct);

        var rows = operators
            .OrderBy(o => o.OperatorName)
            .Select(o => new[]
            {
                o.OperatorName,
                RateText(o.Total),
                RateText(ComplianceOf(o.ByCriticality, Criticality.Low)),
                RateText(ComplianceOf(o.ByCriticality, Criticality.Medium)),
                RateText(ComplianceOf(o.ByCriticality, Criticality.High))
            })
            .ToArray();

        return new ReportTable(title, "Operator", titles, rows);
    }

    private static ComplianceModel? ComplianceOf(
        IReadOnlyList<CriticalityComplianceModel> levels, Criticality criticality) =>
        levels.FirstOrDefault(c => c.Criticality == criticality)?.Compliance;

    /// <summary>Empty when there are no executions, so the table places it last.</summary>
    private static string RateText(ComplianceModel? compliance) =>
        compliance?.Rate is double rate ? $"{Math.Round(rate * 100):0}%" : "";

    /// <summary>Date and creator, numbered when two plans of the line share both.</summary>
    private string PlanLabel(PlanReportModel plan)
    {
        var label = $"{plan.CreationDate:yyyy-MM-dd} - {plan.CreatorName}";
        var twins = _plans
            .Where(p => p.CreationDate == plan.CreationDate && p.CreatorName == plan.CreatorName)
            .ToList();

        return twins.Count > 1 ? $"{label} #{twins.IndexOf(plan) + 1}" : label;
    }

    /// <summary>Reinspection (RF-22): compliance of the operators who requested one against their shift.</summary>
    private async Task<ReportTable?> BuildReinspectionReportAsync(CancellationToken ct)
    {
        var line = _lines!.First(l => l.Id == _selectedLineId);
        var shifts = await ReportsService.LoadReinspectionComparisonAsync(line.Id, ct);

        var rows = shifts
            .OrderBy(s => s.ShiftName)
            .SelectMany(ToReinspectionRows)
            .ToArray();

        return new ReportTable(
            $"Reinspection - {line.Name}",
            "Operator",
            ["Shift", "Operator compliance", "Shift average", "Operators who requested"],
            rows);
    }

    /// <summary>One row per requester; a shift without requests keeps one row with its average.</summary>
    private static IEnumerable<string[]> ToReinspectionRows(ShiftReinspectionModel shift)
    {
        var average = RateText(shift.ShiftAverage);
        // RequestersPercentage already comes from 0 to 100.
        var requested = $"{Math.Round(shift.RequestersPercentage):0}%";

        if (shift.Requesters.Count == 0)
            return [["No requests", shift.ShiftName, "", average, requested]];

        return shift.Requesters
            .OrderBy(r => r.OperatorName)
            .Select(r => new[] { r.OperatorName, shift.ShiftName, RateText(r.Compliance), average, requested });
    }

    /// <summary>Plan comparison (RF-21): one row per line, plan and system.</summary>
    private async Task<ReportTable?> BuildComparisonReportAsync(CancellationToken ct)
    {
        var (lineIds, scope) = SelectedLines();
        var lines = await ReportsService.LoadPlanComparisonAsync(lineIds, ct);

        var rows = lines
            .OrderBy(l => l.LineName)
            .SelectMany(l => l.Plans.SelectMany(p => ToComparisonRows(l.LineName, p)))
            .ToArray();

        return new ReportTable(
            $"Plan comparison - {scope}",
            "Plan",
            ["Line", "System", "Low", "Medium", "High", "Balance criteria", "Creation date", "Creator"],
            rows);
    }

    /// <summary>The distribution of a plan, with the task count of each criticality in its own column.</summary>
    private static IEnumerable<string[]> ToComparisonRows(string lineName, PlanComparisonModel plan)
    {
        var criteria = plan.CriteriaMet ? "Met" : "Not met";
        var date = plan.CreationDate?.ToString("yyyy-MM-dd") ?? "";

        string[] Row(string system, string low, string medium, string high) =>
            [plan.Label, lineName, system, low, medium, high, criteria, date, plan.CreatorName ?? ""];

        // A plan without tasks still shows whether it met the criteria.
        if (plan.Distribution.Count == 0)
            return [Row("", "0", "0", "0")];

        return plan.Distribution
            .GroupBy(d => d.SystemName)
            .OrderBy(g => g.Key)
            .Select(g =>
            {
                string Count(Criticality criticality) =>
                    g.Where(d => d.Criticality == criticality).Sum(d => d.TaskCount).ToString();

                return Row(g.Key, Count(Criticality.Low), Count(Criticality.Medium), Count(Criticality.High));
            });
    }

    /// <summary>Criticality and performance (RF-22): compliance by criticality level in each line.</summary>
    private async Task<ReportTable?> BuildCorrelationReportAsync(CancellationToken ct)
    {
        var (lineIds, scope) = SelectedLines();
        var lines = await ReportsService.LoadCriticalityCorrelationAsync(lineIds, ct);

        var rows = lines
            .OrderBy(l => l.LineName)
            .Select(l => new[]
            {
                l.LineName,
                RateText(ComplianceOf(l.Levels, Criticality.Low)),
                RateText(ComplianceOf(l.Levels, Criticality.Medium)),
                RateText(ComplianceOf(l.Levels, Criticality.High))
            })
            .ToArray();

        return new ReportTable(
            $"Criticality and performance - {scope}",
            "Line",
            ["Low", "Medium", "High"],
            rows);
    }

    /// <summary>Least fulfilled tasks (RF-22): top 10 of the checked lines, highest non-compliance first.</summary>
    private async Task<ReportTable?> BuildNonComplianceReportAsync(CancellationToken ct)
    {
        var (lineIds, scope) = SelectedLines();
        var tasks = await ReportsService.LoadTopNonComplianceTasksAsync(lineIds, ct: ct);

        var rows = tasks
            .OrderByDescending(t => 1 - t.Compliance.Rate)
            .Select(t => new[]
            {
                t.Description,
                t.LineName,
                t.TechnicianName ?? "",
                t.Compliance.Rate is double rate ? $"{Math.Round((1 - rate) * 100):0}%" : ""
            })
            .ToArray();

        return new ReportTable(
            $"Least fulfilled tasks - {scope}",
            "Task",
            ["Line", "Technician", "Non-compliance"],
            rows);
    }

    /// <summary>The checked lines and how to name them in the title of the report.</summary>
    private (IReadOnlyList<Guid> Ids, string Scope) SelectedLines()
    {
        var selected = _lines!.Where(l => _selectedLineIds.Contains(l.Id)).ToList();

        var scope = selected.Count == _lines!.Count ? "all lines"
            : selected.Count <= 3 ? string.Join(", ", selected.Select(l => l.Name))
            : $"{selected.Count} lines";

        return (selected.Select(l => l.Id).ToArray(), scope);
    }

    private async Task ExportAsync()
    {
        if (_table is null || _report is null)
            return;

        _isExporting = true;
        _exportError = null;

        try
        {
            var title = Uri.EscapeDataString($"{_report.Title} ({DateTime.Now:yyyy-MM-dd})");
            using var response = await Http.PostAsJsonAsync($"api/table/pdf?title={title}", _table.GetSnapshot());
            response.EnsureSuccessStatusCode();

            using var reference = new DotNetStreamReference(await response.Content.ReadAsStreamAsync());
            _downloadModule ??= await Js.InvokeAsync<IJSObjectReference>("import", "./js/download.js");
            await _downloadModule.InvokeVoidAsync("downloadFile", $"report-{_current.Slug}.pdf", reference);
        }
        catch (Exception ex) when (ex is HttpRequestException or JSException or OperationCanceledException)
        {
            _exportError = "The PDF could not be exported.";
        }
        finally
        {
            _isExporting = false;
        }
    }

    public async ValueTask DisposeAsync()
    {
        _loadCts?.Cancel();

        if (_downloadModule is null)
            return;

        try
        {
            await _downloadModule.DisposeAsync();
        }
        catch (JSDisconnectedException)
        {
            // The connection is already gone; nothing to dispose.
        }
    }
}