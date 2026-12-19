using Application.Common.Interfaces;
using Application.Common.Interfaces.History;
using Domain.Keys;

namespace Application.Common.Services.History;

public sealed class DisplayHistoryReferenceResolver<TKey, TInfo>(
	string type,
	IDisplay<TKey, TInfo> display,
	Func<TInfo, string?> name) : IHistoryReferenceResolver
	where TKey : notnull
	where TInfo : class
{
	public string Type { get; } = type;

	public async Task<IReadOnlyDictionary<string, string>> ResolveAsync(
		IReadOnlyCollection<string> keys,
		CancellationToken cancellationToken = default)
	{
		var ids = keys.ToDictionary(key => key, EntityKey.ParseSingle<TKey>);
		var infos = await display.GetAsync(ids.Values.Distinct().ToArray(), cancellationToken);

		var result = new Dictionary<string, string>();
		foreach (var (key, id) in ids)
			if (infos.TryGetValue(id, out var info) && name(info) is { Length: > 0 } text)
				result[key] = text;

		return result;
	}
}
