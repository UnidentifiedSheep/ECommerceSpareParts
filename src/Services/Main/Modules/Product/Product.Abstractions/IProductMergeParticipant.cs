using Locan.Core.Interfaces;
using Main.Modules.Product.Abstractions.Dtos.Product;
using NamedObject.Core.Interfaces;

namespace Main.Modules.Product.Abstractions;

public interface IProductMergeParticipant : INamedObject
{
	ILocalizableMessage Label { get; }

	int Order { get; }

	Task<int> CountAsync(int sourceId, CancellationToken cancellationToken = default);

	Task MergeAsync(int sourceId, int targetId, CancellationToken cancellationToken = default);

	Task ApplyPreviewAsync(ProductMergePreviewDto preview, CancellationToken cancellationToken = default)
		=> Task.CompletedTask;
}
