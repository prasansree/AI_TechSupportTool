using TechSupportApi.DTOs;

namespace TechSupportApi.Services;

public interface IReportService
{
    Task<IReadOnlyList<AlarmReportItemDto>> GetAlarmReportAsync(
        long? shuttleId, DateTime? from, DateTime? to, int limit, CancellationToken cancellationToken);

    Task<DashboardDto> GetDashboardAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<TelemetrySummaryDto>> GetTelemetrySummaryAsync(
        long? shuttleId, DateTime? from, DateTime? to, CancellationToken cancellationToken);

    Task<IReadOnlyList<ShuttleTelemetryDto>> GetTelemetryReadingsAsync(
        long shuttleId, DateTime? from, DateTime? to, int limit, CancellationToken cancellationToken);
}
