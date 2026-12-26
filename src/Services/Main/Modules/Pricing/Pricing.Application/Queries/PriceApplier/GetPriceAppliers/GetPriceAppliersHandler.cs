using Application.Common.Interfaces.Cqrs;
using Pricing.Application.Dtos.PriceApplier;
using Pricing.Application.Interfaces.Pricing.PriceApplier;
using Pricing.Entities.Enums;

namespace Pricing.Application.Queries.PriceApplier.GetPriceAppliers;

public record GetPriceAppliersQuery(PriceApplierUsage Usage) : IQuery<GetPriceAppliersResult>;

public record GetPriceAppliersResult(IReadOnlyList<PriceApplierDto> Appliers);

public class GetPriceAppliersHandler(IPriceApplierService service)
	: IQueryHandler<GetPriceAppliersQuery, GetPriceAppliersResult>
{
	public async Task<GetPriceAppliersResult> Handle(
		GetPriceAppliersQuery request,
		CancellationToken cancellationToken)
	{
		var result = await service.GetPriceApplierInfosAsync(request.Usage, cancellationToken);
		return new GetPriceAppliersResult(result);
	}
}
