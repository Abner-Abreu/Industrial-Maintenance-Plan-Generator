using System.Net.Http.Json;
using IndustrialPlanGenerator.Web.Client.Components.Table;
using IndustrialPlanGenerator.Web.Client.Models;

namespace IndustrialPlanGenerator.Web.Client.Services.MyPlansService;

/// <summary>
/// Sends a visible table snapshot to the server-side PDF exporter.
/// QuestPDF runs on the server, so both the real service and the mock use
/// this request.
/// </summary>
internal static class TablePdfRequest
{
    public static async Task<ServiceResult<byte[]>> ExportAsync(
        HttpClient http,
        TableSnapshot snapshot,
        string title,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(http);
        ArgumentNullException.ThrowIfNull(snapshot);

        try
        {
            // The title is part of the query string, so it must be escaped.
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
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            return ServiceResult<byte[]>.Failure(ex.Message);
        }
    }
}
