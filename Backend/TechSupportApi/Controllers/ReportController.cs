using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using TechSupportApi.DTOs;
using TechSupportApi.Services;

namespace TechSupportApi.Controllers;

[ApiController]
[Route("api/reports")]
public sealed class ReportController(IReportService service) : ControllerBase
{
    [HttpGet("alarms")]
    [EndpointSummary("Alarm history report, newest first")]
    [ProducesResponseType<IReadOnlyList<AlarmReportItemDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<AlarmReportItemDto>>> GetAlarms(
        long? shuttleId, DateTime? from, DateTime? to,
        CancellationToken cancellationToken, [Range(1, 1000)] int limit = 200) =>
        InvalidRange(from, to) ??
        Ok(await service.GetAlarmReportAsync(shuttleId, from, to, limit, cancellationToken));

    [HttpGet("dashboard")]
    [EndpointSummary("Fleet KPIs based on each shuttle's latest reading")]
    [ProducesResponseType<DashboardDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<DashboardDto>> GetDashboard(CancellationToken cancellationToken) =>
        Ok(await service.GetDashboardAsync(cancellationToken));

    [HttpGet("telemetry")]
    [EndpointSummary("Per-shuttle telemetry summary")]
    [ProducesResponseType<IReadOnlyList<TelemetrySummaryDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<TelemetrySummaryDto>>> GetTelemetrySummary(
        long? shuttleId, DateTime? from, DateTime? to, CancellationToken cancellationToken) =>
        InvalidRange(from, to) ??
        Ok(await service.GetTelemetrySummaryAsync(shuttleId, from, to, cancellationToken));

    [HttpGet("telemetry/{shuttleId:long}")]
    [EndpointSummary("Telemetry readings for one shuttle, newest first")]
    [ProducesResponseType<IReadOnlyList<ShuttleTelemetryDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<ShuttleTelemetryDto>>> GetTelemetryReadings(
        [Range(1, long.MaxValue)] long shuttleId, DateTime? from, DateTime? to,
        CancellationToken cancellationToken, [Range(1, 1000)] int limit = 200) =>
        InvalidRange(from, to) ??
        Ok(await service.GetTelemetryReadingsAsync(shuttleId, from, to, limit, cancellationToken));

    private ActionResult? InvalidRange(DateTime? from, DateTime? to)
    {
        if (from is null || to is null || from <= to)
        {
            return null;
        }
        ModelState.AddModelError(nameof(from), "'from' must not be later than 'to'.");
        return ValidationProblem(ModelState);
    }
}
