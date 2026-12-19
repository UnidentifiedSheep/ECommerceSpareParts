using HotChocolate.Types;
using Main.Modules.History.Abstractions.Models;

namespace Main.Api.GraphQl.History;

internal sealed class HistoryDiffType<T> : ObjectType<Diff<T>>
{
	protected override void Configure(IObjectTypeDescriptor<Diff<T>> descriptor)
	{
		descriptor.Name(HistorySchema.DiffName(typeof(T)));
		if (typeof(T) != typeof(string))
			return;

		descriptor.Field(diff => diff.Prev).Type<StringType>();
		descriptor.Field(diff => diff.New).Type<StringType>();
	}
}
