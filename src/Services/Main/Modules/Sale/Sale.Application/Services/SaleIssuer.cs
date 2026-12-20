using Main.Modules.Sale.Abstractions.Interfaces;
using Main.Modules.Sale.Abstractions.Models;
using Main.Modules.Sale.Application.Commands.Sales.CreateSale;
using MediatR;

namespace Main.Modules.Sale.Application.Services;

public sealed class SaleIssuer(ISender sender) : ISaleIssuer
{
	public async Task<IssuedSale> IssueAsync(IssueSaleRequest request, CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(request);

		var result = await sender.Send(
			new CreateSaleCommand(
				request.BuyerUserId,
				request.OrganizationId,
				request.CurrencyId,
				request.StorageCode,
				request.SaleDateTime,
				request.Contents,
				request.Comment,
				request.PayedSum,
				request.ForcePayment),
			cancellationToken);

		return new IssuedSale(result.SaleId, result.SaleContentIds);
	}
}
