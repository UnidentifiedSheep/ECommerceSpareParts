using Application.Common.Models.History;
using HotChocolate;
using Main.Api.GraphQl.Types.User;

namespace Main.Api.GraphQl.Types.History;

[GraphQLName("Activity")]
public sealed record GqlActivity([property: GraphQLIgnore]
	HistoryActivityDto Dto)
{
	[GraphQLName("occurredAt")]
	public DateTime OccurredAt => Dto.OccurredAt;

	[GraphQLName("actor")]
	public GqlUser? Actor => Dto.ActorId is { } id ? new GqlUser(id) : null;

	[GraphQLName("code")]
	public string Code => Dto.Reason.Code;

	[GraphQLName("text")]
	public string Text => Dto.Text;
}
