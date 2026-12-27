using Domain.CommonEntities;
using Domain.Interfaces;

namespace Application.Common.Interfaces.Settings;

public interface ISettingsService
{
	Task SetSetting<T>(T value, CancellationToken cancellationToken = default) where T : Setting;

	Task<T> GetOrDefault<T>(CancellationToken cancellationToken = default) where T : Setting, ISetting<T>;

	Task<T> GetFromDatabaseOrDefault<T>(CancellationToken cancellationToken = default)
		where T : Setting, ISetting<T>;

	Task InvalidateAsync(CancellationToken cancellationToken = default);
}
