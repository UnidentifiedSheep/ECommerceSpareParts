namespace MarketSources.Enums;

[Flags]
public enum MarketSourceRoles
{
	None = 0,

	Supplier = 1 << 0,

	Competitor = 1 << 1,

	Own = 1 << 2
}
