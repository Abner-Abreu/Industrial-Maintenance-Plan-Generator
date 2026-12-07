using System.Globalization;
using System.Net;
using System.Text;
using IndustrialPlanGenerator.Services.Contracts.Sensors;
using IndustrialPlanGenerator.Services.Contracts.Telemetry;
using IndustrialPlanGenerator.Web.Client.Services.EquipmentMonitoringService;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace IndustrialPlanGenerator.Web.Client.Pages.EquipmentStatusAndTelemetry.Components;

public partial class SensorTelemetryChart
{
    // Chart geometry, in SVG viewBox units.
    private const int Width = 720;
    private const int Height = 320;
    private const int Left = 56;
    private const int Right = 16;
    private const int Top = 16;
    private const int Bottom = 40;
    private const int MaxXLabels = 8;
    private const int TargetYTicks = 5;

    // Default range for each period; the number of periods stays far below the service limit.
    private static readonly (TelemetryPeriod Period, string Label, int Count)[] Options =
    [
        (TelemetryPeriod.Hour, "Hour (last 24 hours)", 24),
        (TelemetryPeriod.Day, "Day (last 30 days)", 30),
        (TelemetryPeriod.Week, "Week (last 12 weeks)", 12),
        (TelemetryPeriod.Month, "Month (last 12 months)", 12)
    ];

    [Parameter, EditorRequired] public SensorDto Sensor { get; set; } = default!;
    [Parameter, EditorRequired] public string EquipmentName { get; set; } = string.Empty;
    [Parameter, EditorRequired] public Guid LineId { get; set; }
    [Parameter] public EventCallback OnClose { get; set; }

    private ElementReference _dialog;
    private CancellationTokenSource? _cts;

    private TelemetryPeriod _period = TelemetryPeriod.Hour;
    private IReadOnlyList<TelemetryPeriodPoint> _points = [];
    private bool _isLoading;
    private string? _error;

    // Derived from the loaded points after every successful load.
    private bool _hasData;
    private double _yMin;
    private double _yMax = 1;
    private double _overallMin;
    private double _overallMax;
    private double _overallAvg;
    private long _totalReadings;
    private MarkupString _svgContent;

    private string? Unit => GetUnit(Sensor.Type);
    private string UnitSuffix => Unit is null ? string.Empty : $" {Unit}";

    protected override async Task OnInitializedAsync() => await LoadAsync();

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        // Move the focus into the dialog so Escape and keyboard navigation work right away.
        if (firstRender)
        {
            await _dialog.FocusAsync();
        }
    }

    private async Task OnPeriodChangedAsync(ChangeEventArgs e)
    {
        if (!Enum.TryParse<TelemetryPeriod>(e.Value?.ToString(), out var period)) return;

        _period = period;
        await LoadAsync();
    }

    /// <summary>Loads one aggregate per period for the sensor (TEL-2 through the period series).</summary>
    private async Task LoadAsync()
    {
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = new CancellationTokenSource();
        var ct = _cts.Token;

        _isLoading = true;
        _error = null;

        try
        {
            var finish = DateTime.UtcNow;
            var start = GetRangeStart(finish, _period);

            // The sensor ID already identifies what is measured, so no sensor type filter is sent.
            var parameters = new TelemetryAggregateParamsDto(
                Sensor.Id,
                Sensor.Type,
                LineId,
                start,
                finish,
                TelemetryPeriods.ToGranularity(_period),
                null);

            var points = await MonitoringService.LoadPeriodSeriesAsync(parameters, _period, ct);
            if (ct.IsCancellationRequested) return;

            _points = points;
            Rebuild();
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception)
        {
            _points = [];
            _hasData = false;
            _svgContent = default;
            _error = "The telemetry could not be loaded. Please try again.";
        }

        _isLoading = false;
    }

    // ------------------------------ Data and scale ------------------------------

    private static bool HasReadings(TelemetryPeriodPoint point) => point.Aggregate.QuantityPeriod > 0;

    /// <summary>Recomputes the summary, the vertical scale and the SVG after a successful load.</summary>
    private void Rebuild()
    {
        var withData = _points.Where(HasReadings).ToList();
        _hasData = withData.Count > 0;

        if (!_hasData)
        {
            _svgContent = default;
            return;
        }

        _overallMin = withData.Min(p => p.Aggregate.Min);
        _overallMax = withData.Max(p => p.Aggregate.Max);
        _totalReadings = withData.Sum(p => (long)p.Aggregate.QuantityPeriod);

        // Average weighted by the number of readings in each period.
        _overallAvg = withData.Sum(p => p.Aggregate.Avg * p.Aggregate.QuantityPeriod) / _totalReadings;

        var ticks = BuildNiceTicks(_overallMin, _overallMax, TargetYTicks);
        _yMin = ticks[0];
        _yMax = ticks[^1];

        _svgContent = new MarkupString(BuildSvg(ticks));
    }

    /// <summary>Round tick values (1, 2, 5 times a power of ten) that cover [min, max].</summary>
    private static List<double> BuildNiceTicks(double min, double max, int target)
    {
        if (max <= min)
        {
            // Flat series: give the axis some room so the marks stay visible.
            min -= 1;
            max += 1;
        }

        var rawStep = (max - min) / (target - 1);
        var magnitude = Math.Pow(10, Math.Floor(Math.Log10(rawStep)));
        var fraction = rawStep / magnitude;
        var step = magnitude * (fraction <= 1 ? 1 : fraction <= 2 ? 2 : fraction <= 5 ? 5 : 10);

        var first = Math.Floor(min / step) * step;
        var last = Math.Ceiling(max / step) * step;

        var ticks = new List<double>();
        for (var value = first; value <= last + step / 2; value += step)
        {
            ticks.Add(Math.Round(value, 6));
        }

        return ticks;
    }

    private double PlotWidth => Width - Left - Right;
    private double PlotHeight => Height - Top - Bottom;

    /// <summary>Horizontal center of the slot of period <paramref name="index"/>.</summary>
    private double X(int index) => Left + (index + 0.5) / _points.Count * PlotWidth;

    private double Y(double value) => Top + (1 - (value - _yMin) / (_yMax - _yMin)) * PlotHeight;

    // ------------------------------ SVG ------------------------------

    /// <summary>
    /// Builds the whole chart as markup. Razor reserves the &lt;text&gt; tag inside code blocks
    /// (error RZ1023), so the SVG is assembled here and all text is HTML-encoded.
    /// </summary>
    private string BuildSvg(IReadOnlyList<double> yTicks)
    {
        var sb = new StringBuilder();
        var slot = PlotWidth / _points.Count;

        // Horizontal grid and Y labels.
        foreach (var tick in yTicks)
        {
            var y = Y(tick);
            sb.Append($"<line x1=\"{F(Left)}\" x2=\"{F(Width - Right)}\" y1=\"{F(y)}\" y2=\"{F(y)}\" class=\"grid\" />");
            AppendText(sb, Left - 8, y, F(tick), "tick", "end", middle: true);
        }

        if (Unit is not null)
        {
            AppendText(sb, Left, Top - 4, Unit, "axis-unit", "start");
        }

        // Columns of periods without readings, so gaps are visible at a glance.
        for (var i = 0; i < _points.Count; i++)
        {
            if (HasReadings(_points[i])) continue;

            sb.Append($"<rect x=\"{F(Left + i * slot)}\" y=\"{F(Top)}\" width=\"{F(slot)}\" height=\"{F(PlotHeight)}\" class=\"gap\" />");
        }

        // Continuous runs of periods with data. A gap breaks the band and the line.
        foreach (var run in GetRuns())
        {
            if (run.Count >= 2)
            {
                var upper = run.Select(i => $"{F(X(i))},{F(Y(_points[i].Aggregate.Max))}");
                var lower = run.AsEnumerable().Reverse().Select(i => $"{F(X(i))},{F(Y(_points[i].Aggregate.Min))}");
                sb.Append($"<polygon points=\"{string.Join(' ', upper.Concat(lower))}\" class=\"band\" />");

                var avg = run.Select(i => $"{F(X(i))},{F(Y(_points[i].Aggregate.Avg))}");
                sb.Append($"<polyline points=\"{string.Join(' ', avg)}\" class=\"line\" />");
            }
            else
            {
                // A lone period has no neighbors to connect: draw its min-max range as a short bar.
                var i = run[0];
                sb.Append($"<line x1=\"{F(X(i))}\" x2=\"{F(X(i))}\" y1=\"{F(Y(_points[i].Aggregate.Min))}\" y2=\"{F(Y(_points[i].Aggregate.Max))}\" class=\"range-bar\" />");
            }

            foreach (var i in run)
            {
                sb.Append($"<circle cx=\"{F(X(i))}\" cy=\"{F(Y(_points[i].Aggregate.Avg))}\" r=\"3\" class=\"dot\" />");
            }
        }

        // X labels, thinned so they never overlap.
        var step = (int)Math.Ceiling(_points.Count / (double)MaxXLabels);
        for (var i = 0; i < _points.Count; i += step)
        {
            AppendText(sb, X(i), Height - Bottom + 18, PeriodLabel(_points[i]), "tick", "middle");
        }

        // Axis baseline.
        sb.Append($"<line x1=\"{F(Left)}\" x2=\"{F(Width - Right)}\" y1=\"{F(Height - Bottom)}\" y2=\"{F(Height - Bottom)}\" class=\"axis\" />");

        // Hover areas on top: one tooltip per period.
        for (var i = 0; i < _points.Count; i++)
        {
            sb.Append($"<rect x=\"{F(Left + i * slot)}\" y=\"{F(Top)}\" width=\"{F(slot)}\" height=\"{F(PlotHeight)}\" class=\"hit\">");
            sb.Append($"<title>{WebUtility.HtmlEncode(Tooltip(_points[i]))}</title></rect>");
        }

        return sb.ToString();
    }

    /// <summary>Groups the indexes of consecutive periods that have readings.</summary>
    private List<List<int>> GetRuns()
    {
        var runs = new List<List<int>>();
        List<int>? current = null;

        for (var i = 0; i < _points.Count; i++)
        {
            if (!HasReadings(_points[i]))
            {
                current = null;
                continue;
            }

            if (current is null)
            {
                current = [];
                runs.Add(current);
            }

            current.Add(i);
        }

        return runs;
    }

    private static void AppendText(StringBuilder sb, double x, double y, string content, string cssClass, string anchor, bool middle = false)
    {
        var baseline = middle ? " dominant-baseline=\"middle\"" : string.Empty;
        sb.Append($"<text x=\"{F(x)}\" y=\"{F(y)}\" class=\"{cssClass}\" text-anchor=\"{anchor}\"{baseline}>{WebUtility.HtmlEncode(content)}</text>");
    }

    private string Tooltip(TelemetryPeriodPoint point)
    {
        var label = PeriodLabel(point, full: true);

        if (!HasReadings(point))
        {
            return $"{label}: no readings";
        }

        var a = point.Aggregate;
        return $"{label}: min {F(a.Min)}{UnitSuffix}, max {F(a.Max)}{UnitSuffix}, avg {F(a.Avg)}{UnitSuffix} ({a.QuantityPeriod} readings)";
    }

    // ------------------------------ Helpers ------------------------------

    /// <summary>Start of the first period shown, aligned to the period boundary (UTC).</summary>
    private static DateTime GetRangeStart(DateTime nowUtc, TelemetryPeriod period)
    {
        var count = Options.First(o => o.Period == period).Count;
        var current = AlignToPeriodStart(nowUtc, period);

        return period switch
        {
            TelemetryPeriod.Hour => current.AddHours(-(count - 1)),
            TelemetryPeriod.Day => current.AddDays(-(count - 1)),
            TelemetryPeriod.Week => current.AddDays(-7 * (count - 1)),
            _ => current.AddMonths(-(count - 1))
        };
    }

    private static DateTime AlignToPeriodStart(DateTime utc, TelemetryPeriod period) => period switch
    {
        TelemetryPeriod.Hour => new DateTime(utc.Year, utc.Month, utc.Day, utc.Hour, 0, 0, DateTimeKind.Utc),
        TelemetryPeriod.Day => DateTime.SpecifyKind(utc.Date, DateTimeKind.Utc),
        // Weeks start on Monday.
        TelemetryPeriod.Week => DateTime.SpecifyKind(utc.Date.AddDays(-(((int)utc.DayOfWeek + 6) % 7)), DateTimeKind.Utc),
        _ => new DateTime(utc.Year, utc.Month, 1, 0, 0, 0, DateTimeKind.Utc)
    };

    /// <summary>Short label for the axis, or a full one for tooltips.</summary>
    private string PeriodLabel(TelemetryPeriodPoint point, bool full = false) => _period switch
    {
        TelemetryPeriod.Hour => point.PeriodStart.ToString(full ? "yyyy-MM-dd HH:mm" : "dd HH:mm", CultureInfo.InvariantCulture),
        TelemetryPeriod.Month => point.PeriodStart.ToString("yyyy-MM", CultureInfo.InvariantCulture),
        TelemetryPeriod.Week => full
            ? $"Week of {point.PeriodStart.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}"
            : point.PeriodStart.ToString("MM-dd", CultureInfo.InvariantCulture),
        _ => point.PeriodStart.ToString(full ? "yyyy-MM-dd" : "MM-dd", CultureInfo.InvariantCulture)
    };

    /// <summary>Fixed units per sensor type, kept in one place.</summary>
    /// TODO: add as an external module, managing enum types
    private static string? GetUnit(string type) => type.Trim().ToLowerInvariant() switch
    {
        "temperature" => "°C",
        "vibration" => "mm/s",
        "pressure" => "bar",
        _ => null
    };

    /// <summary>Invariant formatting: SVG attributes need a dot as decimal separator in any culture.</summary>
    private static string F(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);

    private async Task OnKeyDownAsync(KeyboardEventArgs e)
    {
        if (e.Key == "Escape")
        {
            await CloseAsync();
        }
    }

    private Task CloseAsync() => OnClose.InvokeAsync();

    public void Dispose()
    {
        _cts?.Cancel();
        _cts?.Dispose();
    }
}