using Locan.Core.Interfaces;
using MarketSources.Enums;
using MarketSources.Interfaces;

namespace MarketSources.Extensions;

public static class MarketSourceRolesExtensions
{
	private static readonly MarketSourceRoles[] SingleRoles =
	[
		MarketSourceRoles.Supplier,
		MarketSourceRoles.Competitor,
		MarketSourceRoles.Own
	];

	public static bool HasAnyRole(this IMarketSource source, MarketSourceRoles roles)
		=> (source.Roles & roles) != MarketSourceRoles.None;

	public static IReadOnlyList<MarketSourceRoles> Split(this MarketSourceRoles roles)
		=> SingleRoles.Where(role => roles.HasFlag(role)).ToArray();

	public static MarketSourceRoles Combine(this IEnumerable<MarketSourceRoles> roles)
		=> roles.Aggregate(MarketSourceRoles.None, (result, role) => result | role);

	public static ILocalizableMessage GetNameMessage(this MarketSourceRoles role)
		=> role switch
		{
			MarketSourceRoles.Supplier => MarketSourceRoleSupplierNameMessage.Instance,
			MarketSourceRoles.Competitor => MarketSourceRoleCompetitorNameMessage.Instance,
			MarketSourceRoles.Own => MarketSourceRoleOwnNameMessage.Instance,
			_ => throw new ArgumentOutOfRangeException(nameof(role), role, null)
		};
}
