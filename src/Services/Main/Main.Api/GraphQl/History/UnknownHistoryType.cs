using HotChocolate.Types;
using Main.Modules.History.Abstractions.Models;

namespace Main.Api.GraphQl.History;

internal sealed class UnknownHistoryType : ObjectType<UnknownHistoryModel>
{
	protected override void Configure(IObjectTypeDescriptor<UnknownHistoryModel> descriptor)
	{
		descriptor.Name("UnknownHistory");
		descriptor.Field(model => model.Raw).Name("raw").Type<NonNullType<AnyType>>();
	}
}
