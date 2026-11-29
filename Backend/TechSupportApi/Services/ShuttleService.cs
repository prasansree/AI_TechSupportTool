using Microsoft.EntityFrameworkCore;
using TechSupportApi.Data;
using TechSupportApi.DTOs;
using TechSupportApi.Entities;

namespace TechSupportApi.Services;

public sealed class ShuttleService(WarehouseDbContext db) : IShuttleService
{
    public async Task<IReadOnlyList<ShuttleMasterDto>> GetAllAsync(CancellationToken cancellationToken)
    {
        var shuttles = await db.Shuttles.AsNoTracking().OrderBy(x => x.ShuttleId).ToListAsync(cancellationToken);
        return shuttles.Select(x => x.ToDto()).ToArray();
    }

    public async Task<ShuttleMasterDto?> GetByIdAsync(long id, CancellationToken cancellationToken) =>
        (await db.Shuttles.AsNoTracking().SingleOrDefaultAsync(x => x.ShuttleId == id, cancellationToken))?.ToDto();

    public async Task<ShuttleMasterDto> CreateAsync(CreateShuttleRequest request, CancellationToken cancellationToken)
    {
        var shuttle = new ShuttleMaster
        {
            ShuttleCode = request.ShuttleCode,
            FirmwareVersion = request.FirmwareVersion,
            BatteryHealth = request.BatteryHealth,
            LastMaintenanceDate = request.LastMaintenanceDate,
            TotalOperationalHours = request.TotalOperationalHours,
            ActiveFlag = request.ActiveFlag
        };
        db.Shuttles.Add(shuttle);
        await db.SaveChangesAsync(cancellationToken);
        return shuttle.ToDto();
    }

    public async Task<ShuttleMasterDto?> UpdateAsync(
        long id, UpdateShuttleRequest request, CancellationToken cancellationToken)
    {
        var shuttle = await db.Shuttles.SingleOrDefaultAsync(x => x.ShuttleId == id, cancellationToken);
        if (shuttle is null)
        {
            return null;
        }
        shuttle.ShuttleCode = request.ShuttleCode;
        shuttle.FirmwareVersion = request.FirmwareVersion;
        shuttle.BatteryHealth = request.BatteryHealth;
        shuttle.LastMaintenanceDate = request.LastMaintenanceDate;
        shuttle.TotalOperationalHours = request.TotalOperationalHours;
        shuttle.ActiveFlag = request.ActiveFlag;
        await db.SaveChangesAsync(cancellationToken);
        return shuttle.ToDto();
    }

    public async Task<bool> DeleteAsync(long id, CancellationToken cancellationToken) =>
        await db.Shuttles.Where(x => x.ShuttleId == id).ExecuteDeleteAsync(cancellationToken) > 0;

    public async Task<IReadOnlyList<ShuttleAlarmDto>> GetAlarmsAsync(CancellationToken cancellationToken)
    {
        // Resolve latest status before filtering so historical alarms do not remain active.
        var latest = db.Telemetry.AsNoTracking().Where(t =>
            t.TelemetryId == db.Telemetry.Where(other => other.ShuttleId == t.ShuttleId)
                .OrderByDescending(other => other.LastPositionUpdate)
                .ThenByDescending(other => other.TelemetryId)
                .Select(other => other.TelemetryId).First());
        var alarms = await latest
            .Where(t => t.AlarmStatus != null && t.AlarmStatus.Trim() != "" &&
                t.AlarmStatus.Trim().ToLower() != "none")
            .OrderBy(t => t.ShuttleId)
            .Select(t => new { Shuttle = t.Shuttle, Telemetry = t })
            .ToListAsync(cancellationToken);
        return alarms.Select(x => new ShuttleAlarmDto(x.Shuttle.ToDto(), x.Telemetry.ToDto())).ToArray();
    }
}
