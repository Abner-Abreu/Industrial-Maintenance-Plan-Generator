using IndustrialPlanGenerator.Domain.Repositories;
using IndustrialPlanGenerator.Domain.Telemetry;
using IndustrialPlanGenerator.Domain.Persistence;
using IndustrialPlanGenerator.Services.Contracts.Telemetry;
using System.Security.Claims;

namespace IndustrialPlanGenerator.Services.Telemetry;

/// <inheritdoc cref="ITelemetryService"/>
public sealed class TelemetryService(
    IUnitOfWork uow,
    ISensorReadingRepository sensorReadingRepository) : ITelemetryService
{
    public async Task<TelemetryCallBackDto> InsertTelemetryReadings(TelemetryReadingDto reading)
    {
        var sensorReading = reading.Reading;
        
        // Validate sensor exists by checking equipment system
        var equipmentSystem = await uow.Equipments.GetByIdAsync(sensorReading.EquipmentId);
        if (equipmentSystem == null)
        {
            return new TelemetryCallBackDto(0, 0, 1);
        }

        // Check if sensor exists in the equipment system
        var sensorExists = equipmentSystem.Sensors.Any(s => s.Id == sensorReading.SensorId);
        if (!sensorExists)
        {
            return new TelemetryCallBackDto(0, 0, 1);
        }

        // Check for duplicate (same sensor + timestamp)
        var existing = await sensorReadingRepository.GetLastBySensorAsync(sensorReading.SensorId);
        if (existing != null && existing.Timestamp == sensorReading.Timestamp)
        {
            return new TelemetryCallBackDto(0, 1, 0);
        }

        var readingEntity = new SensorReading
        {
            Id = Guid.CreateVersion7(),
            SensorId = sensorReading.SensorId,
            EquipmentId = sensorReading.EquipmentId,
            LineId = sensorReading.LineId,
            Type = sensorReading.Type,
            Value = sensorReading.Value,
            Timestamp = sensorReading.Timestamp
        };

        await sensorReadingRepository.AppendAsync(readingEntity);
        
        return new TelemetryCallBackDto(1, 0, 0);
    }

    public async Task<(TelemetryAggregatesInfoDto Information, bool Unauthorized)> GetTelemetryAggregates(TelemetryAggregateParamsDto parameters, ClaimsPrincipal user)
    {
        // Extract user ID and role
        var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value 
            ?? user.FindFirst("sub")?.Value;
        
        if (!Guid.TryParse(userIdClaim, out var userId))
        {
            return (new TelemetryAggregatesInfoDto(0, 0, 0, 0), true);
        }

        var isTech = user.IsInRole("Technician");
        
        if (isTech)
        {
            var technician = await uow.Technicians.GetWithLineAsync(userId);
            if (technician == null || !technician.Lines.Select(l => l.LineId).Contains(parameters.lineId))
            {
                return (new TelemetryAggregatesInfoDto(0, 0, 0, 0), true);
            }
        }

        if (user.IsInRole("Operator"))
        {
            var op = await uow.Operators.GetWithShiftAndLinesAsync(userId);
            if (op == null || !op.Lines.Select(l => l.LineId).Contains(parameters.lineId))
            {
                return (new TelemetryAggregatesInfoDto(0, 0, 0, 0), true);
            }
        }

        var bucket = GetTimeSpan(parameters.Granularity);
        
        var aggregates = await sensorReadingRepository.GetAggregateAsync(
            parameters.equipmentId,
            parameters.lineId,
            parameters.type,
            parameters.Start,
            parameters.Finish,
            bucket);

        if (!aggregates.Any())
        {
            return (new TelemetryAggregatesInfoDto(0, 0, 0, 0), false);
        }

        var min = aggregates.Min(a => a.Min);
        var max = aggregates.Max(a => a.Max);
        var avg = aggregates.Average(a => a.Average);
        var count = (int)aggregates.Sum(a => a.Count);

        var result = new TelemetryAggregatesInfoDto(min, max, avg, count);
        return (result, false);
    }

    private static TimeSpan GetTimeSpan(TelemetryGranularity granularity)
    {
        if (granularity.hour) return TimeSpan.FromHours(1);
        if (granularity.day) return TimeSpan.FromDays(1);
        if (granularity.week) return TimeSpan.FromDays(7);
        if (granularity.month) return TimeSpan.FromDays(30);
        return TimeSpan.FromHours(1); // default
    }
}