using PharmaCare.API.DTOs.Settings;

namespace PharmaCare.API.Interfaces;

public interface ISystemSettingsService
{
    Task<SystemSettingsResponse> GetAsync(CancellationToken cancellationToken = default);
    Task<SystemSettingsResponse> UpdateAsync(UpdateSystemSettingsRequest request, CancellationToken cancellationToken = default);
}
