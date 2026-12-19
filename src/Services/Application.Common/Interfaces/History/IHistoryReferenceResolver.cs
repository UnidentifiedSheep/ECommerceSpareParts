namespace Application.Common.Interfaces.History;

public interface IHistoryReferenceResolver
{
	string Type { get; }

	Task<IReadOnlyDictionary<string, string>> ResolveAsync(
		IReadOnlyCollection<string> keys,
		CancellationToken cancellationToken = default);
}
