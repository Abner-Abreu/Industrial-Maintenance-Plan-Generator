using System.Net.Http.Json;
using IndustrialPlanGenerator.Web.Client.Components.Table;
using IndustrialPlanGenerator.Web.Client.Models;

namespace IndustrialPlanGenerator.Web.Client.Services.LinePlansService;

/// <summary>
/// PDF export for the Line Plans &amp; Traceability page. The component provides the
/// visible table snapshot and this service talks to the server-side exporter.
/// </summary>
public sealed partial class LinePlansService
{
    /// <inheritdoc />
    public async Task<ServiceResult<byte[]>> ExportTablePdfAsync(
        TableSnapshot snapshot, string title, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        try
        {
            // QuestPDF runs on the server; the snapshot keeps the visible
            // filters and sort order chosen in the table.
            var encodedTitle = Uri.EscapeDataString(title);
            using var response = await http.PostAsJsonAsync(
                $"api/table/pdf?title={encodedTitle}", snapshot, ct);

            if (response.IsSuccessStatusCode)
            {
                var pdf = await response.Content.ReadAsByteArrayAsync(ct);
                return ServiceResult<byte[]>.Success(pdf);
            }

            return await ApiError.HandleAsync<byte[]>(response);
        }
        catch (Exception ex)
        {
            return ServiceResult<byte[]>.Failure(ex.Message);
        }
    }
}
