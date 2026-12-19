using Application.Common.Attributes;
using Application.Common.Extensions;
using Application.Common.Interfaces.Cqrs;
using Application.Common.Interfaces.Persistence;
using Main.Entities.Product.Exceptions;
using Main.Modules.Product.Application.Dtos.Product;
using Main.Modules.Product.Application.Interfaces.Persistence;
using MediatR;

namespace Main.Modules.Product.Application.Commands.Products.PatchProduct;

[Transactional]
[AutoSave]
public record PatchProductCommand(int ProductId, PatchProductDto PatchProduct) : ICommand;

public class PatchProductHandler(IProductRepository productRepository, IUnitOfWork unitOfWork)
	: ICommandHandler<PatchProductCommand>
{
	public async Task<Unit> Handle(PatchProductCommand request, CancellationToken cancellationToken)
	{
		var patch = request.PatchProduct;
		var product = await productRepository.GetById(request.ProductId, cancellationToken) ??
			throw new ProductNotFoundException(request.ProductId);

		patch.Description.Apply(product.SetDescription);
		patch.GroupId.Apply(product.SetProductGroup);
		patch.Sku.Apply(x => product.SetSku(x));
		patch.ProducerId.Apply(product.SetProducerId);
		patch.Indicator.Apply(x => product.SetIndicator(x));
		patch.PackingUnit.Apply(product.SetPackingUnit);
		patch.Name.Apply(x => product.SetName(x));

		if (patch.PairId.IsSet)
			await SetPairAsync(product, patch.PairId.Value, cancellationToken);

		return Unit.Value;
	}

	private async Task SetPairAsync(
		Entities.Product.Product.Product product,
		int? pairId,
		CancellationToken cancellationToken)
	{
		if (product.PairId == pairId)
			return;

		await UnpairAsync(product, cancellationToken);

		if (pairId is not { } newPairId)
			return;

		var newPair = await productRepository.GetById(newPairId, cancellationToken) ??
			throw new ProductNotFoundException(newPairId);
		await UnpairAsync(newPair, cancellationToken);
		await unitOfWork.SaveChangesAsync(cancellationToken);

		product.PairWith(newPair);
	}

	private async Task UnpairAsync(Entities.Product.Product.Product product, CancellationToken cancellationToken)
		=> product.Unpair(
			product.PairId is { } pairId ? await productRepository.GetById(pairId, cancellationToken) : null);
}
