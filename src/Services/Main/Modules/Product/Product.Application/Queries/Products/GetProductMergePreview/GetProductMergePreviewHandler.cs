using Application.Common.Interfaces.Cqrs;
using Application.Common.Interfaces.Repositories;
using Locan.Core.Interfaces.Localizers;
using Main.Entities.Product.Exceptions;
using Main.Modules.Product.Abstractions;
using Main.Modules.Product.Abstractions.Models.ProductMerge;
using Main.Modules.Product.Application.Dtos.Product;
using Main.Modules.Product.Application.Models.ProductMerge;
using Microsoft.EntityFrameworkCore;
using NamedObject.Core.Interfaces;
using ProductEntity = Main.Entities.Product.Product.Product;

namespace Main.Modules.Product.Application.Queries.Products.GetProductMergePreview;

public record GetProductMergePreviewQuery(int SourceId, int TargetId) : IQuery<ProductMergePreviewResult>;

public class GetProductMergePreviewHandler(
	IReadRepository<ProductEntity, int> products,
	INamedObjectRegistry<IProductMergeParticipant> participants,
	IContextualLocalizer localizer) : IQueryHandler<GetProductMergePreviewQuery, ProductMergePreviewResult>
{
	public async Task<ProductMergePreviewResult> Handle(
		GetProductMergePreviewQuery request,
		CancellationToken cancellationToken)
	{
		if (request.SourceId == request.TargetId)
			throw new ProductMergeSelfException();

		var ids = new[] { request.SourceId, request.TargetId };
		var existing = await products.Query
			.Where(product => ids.Contains(product.Id))
			.Select(product => product.Id)
			.ToListAsync(cancellationToken);
		foreach (var id in ids.Where(id => !existing.Contains(id)))
			throw new ProductNotFoundException(id);

		var preview = new ProductMergePreview(request.SourceId, request.TargetId);
		var affectedRows = new List<ProductMergeAffectedRows>();

		foreach (var participant in participants.All.OrderBy(participant => participant.Order))
		{
			await participant.ApplyPreviewAsync(preview, cancellationToken);

			var count = await participant.CountAsync(request.SourceId, cancellationToken);
			if (count > 0)
				affectedRows.Add(
					new ProductMergeAffectedRows(participant.SystemName, localizer.Get(participant.Label), count));
		}

		return new ProductMergePreviewResult(
			preview,
			preview.Warnings
				.Select(warning => new ProductMergeWarning(warning.MessageKey, localizer.Get(warning)))
				.DistinctBy(warning => warning.Key)
				.ToList(),
			affectedRows);
	}
}
