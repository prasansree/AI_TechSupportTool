using TechSupportApi.DTOs;

namespace TechSupportApi.Services;

public interface IShuttleService
{
    Task<IReadOnlyList<ShuttleMasterDto>> GetAllAsync(CancellationToken cancellationToken);
    Task<ShuttleMasterDto?> GetByIdAsync(long id, CancellationToken cancellationToken);
    Task<ShuttleMasterDto> CreateAsync(CreateShuttleRequest request, CancellationToken cancellationToken);
    Task<ShuttleMasterDto?> UpdateAsync(long id, UpdateShuttleRequest request, CancellationToken cancellationToken);
    Task<bool> DeleteAsync(long id, CancellationToken cancellationToken);
    Task<IReadOnlyList<ShuttleAlarmDto>> GetAlarmsAsync(CancellationToken cancellationToken);
}
