using System.Text.Json;
using HotChocolate;
using HotChocolate.Types;
using Main.Api.GraphQl.References;
using Main.Entities.Analytics.Exceptions;
using Main.Modules.Analytics.Abstractions.Models;

namespace Main.Api.GraphQl.Analytics.Types;

[GraphQLName("ChartDataPoint")]
public sealed record GqlChartDataPoint(
	[property: GraphQLIgnore]
	JsonElement Data,
	[property: GraphQLIgnore]
	IReadOnlyList<ChartReference> Refs)
{
	[GraphQLName("value")]
	[GraphQLType<NonNullType<AnyType>>]
	public JsonElement Value => Data;

	[GraphQLName("references")]
	public IReadOnlyList<GqlChartDataPointReference> References
		=> Refs
			.Where(reference => reference.Key is not null)
			.Select(reference => new GqlChartDataPointReference(
				reference.Field,
				reference.Entity,
				Target(reference)))
			.ToArray();

	private static object Target(ChartReference reference)
	{
		try
		{
			return GqlReferenceFactory.Create(reference.Entity, reference.Key!);
		}
		catch (ArgumentException)
		{
			throw new ChartDataPointReferenceInvalidException(reference.Field, reference.Entity.ToString());
		}
	}
}
