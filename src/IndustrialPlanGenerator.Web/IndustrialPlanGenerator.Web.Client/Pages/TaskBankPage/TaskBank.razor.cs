using IndustrialPlanGenerator.Domain.Enums;
using IndustrialPlanGenerator.Services.Contracts.Lines;
using IndustrialPlanGenerator.Services.Contracts.TaskBank;
using IndustrialPlanGenerator.Web.Client.Services.TaskBankService;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using ITaskBankService = IndustrialPlanGenerator.Web.Client.Services.TaskBankService.ITaskBankService;

namespace IndustrialPlanGenerator.Web.Client.Pages.TaskBankPage;

public partial class TaskBank : IDisposable
{
    [Inject] private ITaskBankService TaskBankService { get; set; } = default!;

    private readonly CancellationTokenSource _cts = new();

    // The page is only reachable by Administrator and Technician, so anyone else is a technician.
    [CascadingParameter] private Task<AuthenticationState>? AuthenticationState { get; set; }

    private bool _isAdministrator;

    // Administrator: tasks ticked in the list and the state of the confirmation dialog.
    private readonly HashSet<Guid> _selected = [];
    private bool _confirmingMark;
    private bool _marking;
    private string? _markError;

    private bool _showCreateDialog;
    private bool _creating;
    private string? _createError;

    // System ID -> names to show. TaskDto only carries the system ID.
    private readonly Dictionary<Guid, SystemLocation> _systems = new();

    private IReadOnlyList<LineSummaryDto> _lines = [];
    private IReadOnlyList<TaskDto>? _tasks;
    private string? _errorMessage;
    private bool _loadingOptions = true;

    private Guid? _lineId;
    private Guid? _systemId;
    private MaintenanceType? _type;
    private Criticality? _criticality;

    // Cancels the previous task request when the filters change.
    private CancellationTokenSource? _tasksCts;

    private bool HasFilters =>
        _lineId is not null || _systemId is not null || _type is not null || _criticality is not null;

    protected override async Task OnInitializedAsync()
    {
        if (AuthenticationState is not null)
        {
            var user = (await AuthenticationState).User;
            _isAdministrator = user.IsInRole("Administrator");
        }

        await Task.WhenAll(LoadTasksAsync(), LoadSystemsAsync(_cts.Token));
        _loadingOptions = false;
    }

    private async Task LoadTasksAsync()
    {
        _tasksCts?.Cancel();
        var request = CancellationTokenSource.CreateLinkedTokenSource(_cts.Token);
        _tasksCts = request;

        _tasks = null;
        _errorMessage = null;

        try
        {
            var filter = new TaskFilterDto(_lineId, _systemId, _type, _criticality);
            var tasks = await TaskBankService.GetTasksAsync(filter, request.Token);

            if (!request.IsCancellationRequested)
            {
                _tasks = tasks;

                // A task that is no longer in the list (filtered out or marked) cannot stay selected.
                _selected.IntersectWith(tasks.Select(task => task.id));
            }
        }
        catch (OperationCanceledException) when (request.IsCancellationRequested)
        {
            // A newer request replaced this one, or the user left the page.
        }
        catch (OperationCanceledException)
        {
            _errorMessage = "The server took too long to respond.";
        }
        catch (HttpRequestException ex)
        {
            if (!request.IsCancellationRequested)
            {
                _errorMessage = ex.StatusCode switch
                {
                    null => "Could not connect to the server.",
                    System.Net.HttpStatusCode.Unauthorized => "You do not have access or your session is not valid.",
                    System.Net.HttpStatusCode.Forbidden => "You do not have permission to view the tasks.",
                    _ => "The tasks could not be loaded."
                };
            }
        }
        finally
        {
            if (_tasksCts == request)
            {
                _tasksCts = null;
            }

            request.Dispose();
        }
    }

    private void ToggleSelected(Guid id, bool isSelected)
    {
        if (isSelected)
        {
            _selected.Add(id);
        }
        else
        {
            _selected.Remove(id);
        }
    }

    // At least one task of each group of equal tasks must stay in the bank,
    // and a task without duplicates cannot be marked.
    private string? GetSelectionProblem()
    {
        if (_tasks is null || _selected.Count == 0)
        {
            return null;
        }

        foreach (var group in TaskDuplicates.Group(_tasks))
        {
            var selectedInGroup = group.Count(task => _selected.Contains(task.id));

            if (selectedInGroup == 0)
            {
                continue;
            }

            if (group.Count == 1)
            {
                return "A selected task has no duplicates.";
            }

            if (selectedInGroup == group.Count)
            {
                return "Keep at least one task of each group of equal tasks.";
            }
        }

        return null;
    }

    private void OpenMarkConfirm()
    {
        _markError = null;
        _confirmingMark = true;
    }

    private void CloseMarkConfirm() => _confirmingMark = false;

    private async Task MarkSelectedAsync()
    {
        _marking = true;
        _markError = null;

        try
        {
            foreach (var id in _selected.ToList())
            {
                // NotFound is fine: the task is already gone from the bank.
                await TaskBankService.MarkAsDuplicateAsync(id, _cts.Token);
                _selected.Remove(id);
            }

            _confirmingMark = false;
        }
        catch (OperationCanceledException) when (_cts.IsCancellationRequested)
        {
            return;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException)
        {
            _markError = GetMarkErrorMessage(ex);
        }
        finally
        {
            _marking = false;
        }

        // Reload even after a partial failure, so the list shows what was already marked.
        await LoadTasksAsync();

        if (_selected.Count == 0)
        {
            _confirmingMark = false;
        }
    }

    private static string GetMarkErrorMessage(Exception ex) =>
        ex is HttpRequestException http
            ? http.StatusCode switch
            {
                null => "Could not connect to the server.",
                System.Net.HttpStatusCode.Unauthorized => "You do not have access or your session is not valid.",
                System.Net.HttpStatusCode.Forbidden => "You do not have permission to mark tasks as duplicated.",
                _ => "The tasks could not be marked."
            }
            : "The server took too long to respond.";

    // PDF export: the page button only opens the dialog; the export itself happens inside it.
    // Titles of the VALUE columns only; the first column (Description) is the table's name column.
    private static readonly string[] _exportTitles = ["Location", "Type", "Criticality"];

    private bool _showExportDialog;
    private string[][] _exportRows = [];

    private void OpenExportDialog()
    {
        if (_tasks is null || _tasks.Count == 0)
        {
            return;
        }

        // Built once per opening from the tasks currently listed (filters applied).
        // Row = [description, location, type, criticality], matching _exportTitles.
        _exportRows = _tasks
            .Select(task => new[]
            {
                task.description,
                GetLocation(task.systemId),
                task.type.ToString(),
                task.criticality.ToString()
            })
            .ToArray();

        _showExportDialog = true;
    }

    private void CloseExportDialog() => _showExportDialog = false;

    private void OpenCreateDialog()
    {
        _createError = null;
        _showCreateDialog = true;
    }

    private void CloseCreateDialog() => _showCreateDialog = false;

    private async Task CreateTaskAsync(TaskCreateDto request)
    {
        _creating = true;
        _createError = null;

        try
        {
            var result = await TaskBankService.CreateTaskAsync(request, _cts.Token);

            if (result.Status == CreateTaskStatus.Duplicate)
            {
                // Keep the dialog open so the technician can change the data.
                _createError = "An equal task already exists in the bank.";
                return;
            }

            _showCreateDialog = false;
        }
        catch (OperationCanceledException) when (_cts.IsCancellationRequested)
        {
            return;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException)
        {
            _createError = GetCreateErrorMessage(ex);
            return;
        }
        finally
        {
            _creating = false;
        }

        await LoadTasksAsync();
    }

    private static string GetCreateErrorMessage(Exception ex) =>
        ex is HttpRequestException http
            ? http.StatusCode switch
            {
                null => "Could not connect to the server.",
                System.Net.HttpStatusCode.BadRequest => "The task data is not valid.",
                System.Net.HttpStatusCode.Unauthorized => "You do not have access or your session is not valid.",
                System.Net.HttpStatusCode.Forbidden => "You do not have permission to add tasks.",
                _ => "The task could not be created."
            }
            : "The server took too long to respond.";

    private Task OnLineChangedAsync()
    {
        // The selected system may not belong to the new line.
        _systemId = null;
        return LoadTasksAsync();
    }

    private Task ClearFiltersAsync()
    {
        _lineId = null;
        _systemId = null;
        _type = null;
        _criticality = null;
        return LoadTasksAsync();
    }

    private IEnumerable<KeyValuePair<Guid, SystemLocation>> GetSystemOptions() =>
        _systems
            .Where(system => _lineId is null || system.Value.LineId == _lineId)
            .OrderBy(system => system.Value.SystemName)
            .ThenBy(system => system.Value.LineName);

    // Lines and systems are secondary information: a failure here must not hide the task list.
    private async Task LoadSystemsAsync(CancellationToken ct)
    {
        try
        {
            _lines = await TaskBankService.GetLinesAsync(ct);

            await Task.WhenAll(_lines
                .Where(line => line.SystemCount > 0)
                .Select(line => LoadLineSystemsAsync(line, ct)));
        }
        catch (HttpRequestException)
        {
        }
        catch (OperationCanceledException)
        {
        }
    }

    private async Task LoadLineSystemsAsync(LineSummaryDto line, CancellationToken ct)
    {
        try
        {
            foreach (var system in await TaskBankService.GetSystemsAsync(line.Id, ct))
            {
                _systems[system.Id] = new SystemLocation(system.Name, line.Id, line.Name);
            }
        }
        catch (HttpRequestException)
        {
        }
    }

    private string GetLocation(Guid systemId) =>
        _systems.TryGetValue(systemId, out var location)
            ? $"{location.SystemName} · {location.LineName}"
            : "System not available";

    private static string GetCriticalityClass(Criticality criticality) => criticality switch
    {
        Criticality.Low => "low",
        Criticality.Medium => "medium",
        Criticality.High => "high",
        _ => string.Empty
    };

    public void Dispose()
    {
        _cts.Cancel();
        _cts.Dispose();
    }

    private sealed record SystemLocation(string SystemName, Guid LineId, string LineName);
}