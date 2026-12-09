using Locan.Core.Interfaces;
using NamedObject.Core.Interfaces;
using Pricing.Application.Interfaces.Pricing.PriceApplier;
using Pricing.Application.Models.Pricing;

namespace Pricing.Application.Services.Pricing.PricePolicies.PriceAppliers;

public abstract class ApplierNamedObjectBase : INamedObject, ILocalizableName, IPriceApplier
{
	public abstract string SystemName { get; }

	public abstract ILocalizableMessage NameLocalizationMessage { get; }

	public abstract int Order { get; }

	public abstract ValueTask<PriceCalculationState> ApplyAsync(
		PriceCalculationState state,
		CancellationToken ct = default);
}
