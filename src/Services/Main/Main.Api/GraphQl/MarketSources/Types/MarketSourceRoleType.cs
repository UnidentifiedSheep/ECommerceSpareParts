using HotChocolate.Types;
using MarketSources.Enums;

namespace Main.Api.GraphQl.MarketSources.Types;

public sealed class MarketSourceRoleType : EnumType<MarketSourceRoles>
{
	protected override void Configure(IEnumTypeDescriptor<MarketSourceRoles> descriptor)
	{
		descriptor.Name("MarketSourceRole");
		descriptor.Value(MarketSourceRoles.None).Ignore();
	}
}
