using HotChocolate;
using Locan.Core.Interfaces;
using Locan.Core.Interfaces.Localizers;

namespace Main.Api.GraphQl.History;

[GraphQLName("HistoryReason")]
public sealed record GqlHistoryReason([property: GraphQLIgnore] ILocalizableMessage Reason)
{
	[GraphQLName("key")]
	public string Key => Reason.MessageKey;

	[GraphQLName("text")]
	public string GetText(IContextualLocalizer localizer)
		=> localizer.TryGet(Reason, out var text) ? text : Reason.MessageKey;
}
