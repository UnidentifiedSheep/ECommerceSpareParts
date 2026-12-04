namespace Main.Modules.Product.Abstractions;

public interface IProductMergeParticipant
{
	int Order { get; }

	Task<int> CountAsync(int sourceId, CancellationToken cancellationToken = default);

	Task MergeAsync(int sourceId, int targetId, CancellationToken cancellationToken = default);
}
