using Application.Common.Querying;
using FluentAssertions;
using Search.Entities;
using Search.Index;
using Search.Index.Schemas;
using Search.Reader.Application.Configs;

namespace Search.Reader.Tests.Persistence;

public sealed class SortConfigurationTests
{
	private static readonly Lazy<bool> Configured = new(() =>
	{
		SortByConfig.Configure();
		return true;
	});

	[Fact]
	public void EveryProductSortMapping_ResolvesToASortableIndexField()
		=> AssertResolvable(new ProductIndexSchema());

	[Fact]
	public void EveryCandidateSortMapping_ResolvesToASortableIndexField()
		=> AssertResolvable(new CatalogueCandidateIndexSchema());

	private static void AssertResolvable<TEntity>(IndexSchema<TEntity> schema) where TEntity : class
	{
		_ = Configured.Value;
		var fields = QueryableSortBy.Value.GetFields(typeof(TEntity));
		fields.Should().NotBeEmpty();
		foreach (var field in fields)
		{
			if (field.Selector is { } selector)
				FluentActions.Invoking(() => schema.Sort(selector, false))
					.Should()
					.NotThrow($"sort mapping '{field.Name}' must point to a sortable field");
			if (field.ParameterizedSelector is { } parameterized)
				FluentActions.Invoking(() => schema.Sort(parameterized("MSK"), false))
					.Should()
					.NotThrow($"parameterized sort mapping '{field.Name}' must point to a sortable field");
		}
	}
}
