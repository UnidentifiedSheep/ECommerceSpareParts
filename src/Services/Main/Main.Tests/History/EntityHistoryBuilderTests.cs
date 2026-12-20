using FluentAssertions;
using Main.Modules.History.Abstractions.Interfaces;
using Main.Modules.History.Abstractions.Models;
using Main.Modules.History.Persistence.Builders;

namespace Tests.History;

public sealed class EntityHistoryBuilderTests
{
	[Fact]
	public void Builder_CollectsFieldsAndAggregatePath()
	{
		var builder = new EntityHistoryBuilder<Child, ChildHistory>();
		builder
			.BelongsTo<Parent>(x => x.Parent.Id)
			.Describe(h => h.ParentName, e => e.ParentName)
			.Track(h => h.Count, e => e.Count);

		builder.AggregateType.Should().Be(typeof(Parent));
		builder.AggregateKeyPath.Should().Equal("Parent", "Id");
		builder.Fields.Should().HaveCount(2);
		builder.Fields[0].Should().Match<HistoryFieldDefinition>(f =>
			f.SourceProperty == nameof(Child.ParentName) && !f.IsTracked && f.ValueType == typeof(string));
		builder.Fields[1].Should().Match<HistoryFieldDefinition>(f =>
			f.SourceProperty == nameof(Child.Count) && f.IsTracked && f.ValueType == typeof(int?));
	}

	[Fact]
	public void BelongsTo_ConvertedValueType_IsUnwrapped()
	{
		var builder = new EntityHistoryBuilder<Child, ChildHistory>();
		builder.BelongsTo<Parent>(x => x.ParentId);

		builder.AggregateKeyPath.Should().Equal("ParentId");
	}

	[Fact]
	public void Track_NestedSource_Throws()
	{
		var act = () => new EntityHistoryBuilder<Child, ChildHistory>().Track(h => h.Count, e => e.Parent.Count);

		act.Should().Throw<ArgumentException>();
	}

	[Fact]
	public void Track_NotPropertySource_Throws()
	{
		var act = () => new EntityHistoryBuilder<Child, ChildHistory>().Track(h => h.Count, e => e.Count + 1);

		act.Should().Throw<ArgumentException>();
	}

	[Fact]
	public void Track_SameTargetTwice_Throws()
	{
		var act = () => new EntityHistoryBuilder<Child, ChildHistory>()
			.Track(h => h.Count, e => e.Count)
			.Track(h => h.Count, e => e.Count);

		act.Should().Throw<InvalidOperationException>();
	}

	[Fact]
	public void BelongsTo_Twice_Throws()
	{
		var act = () => new EntityHistoryBuilder<Child, ChildHistory>()
			.BelongsTo<Parent>(x => x.ParentId)
			.BelongsTo<Parent>(x => x.ParentId);

		act.Should().Throw<InvalidOperationException>();
	}

	private sealed class Parent
	{
		public int Id { get; init; }
		public int? Count { get; init; }
	}

	private sealed class Child
	{
		public int ParentId { get; init; }
		public Parent Parent { get; init; } = null!;
		public string ParentName { get; init; } = "";
		public int? Count { get; init; }
	}

	private sealed class ChildHistory : IHistoryModel
	{
		public string ParentName { get; set; } = "";
		public Diff<int?>? Count { get; set; }
	}
}
