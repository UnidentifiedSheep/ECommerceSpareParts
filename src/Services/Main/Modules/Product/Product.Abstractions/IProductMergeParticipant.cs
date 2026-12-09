using Locan.Core.Interfaces;
using Main.Modules.Product.Abstractions.Models.ProductMerge;
using NamedObject.Core.Interfaces;

namespace Main.Modules.Product.Abstractions;

public interface IProductMergeParticipant : INamedObject
{
	ILocalizableMessage Label { get; }

	int Order { get; }

	Task<int> CountAsync(int sourceId, CancellationToken cancellationToken = default);

	Task MergeAsync(int sourceId, int targetId, CancellationToken cancellationToken = default);

	Task ApplyPreviewAsync(ProductMergePreview preview, CancellationToken cancellationToken = default)
		=> Task.CompletedTask;
}
