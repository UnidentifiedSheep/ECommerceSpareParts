using Domain;
using Domain.Keys;
using FluentAssertions;
using Locan.Core.Interfaces;
using Main.Entities;
using Main.Entities.Order.Order;
using DomainOrder = Main.Entities.Order.Order.Order;

namespace Tests.History;

public sealed class EntityReferenceTests
{
	[Fact]
	public void For_IntKey_FormatsTypeAndKey()
	{
		var reference = EntityReference.For<OrderItem, int>(5);

		reference.Type.Should().Be(nameof(OrderItem));
		reference.Key.Should().Be("[5]");
	}

	[Fact]
	public void For_GuidKey_FormatsKey()
	{
		var id = Guid.NewGuid();

		EntityReference.For<DomainOrder, Guid>(id).Key.Should().Be($"[\"{id}\"]");
	}

	[Fact]
	public void For_CompositeKey_DoesNotCheckParts()
	{
		var reference = EntityReference.For(typeof(TestEntity), (0, ""));

		reference.Key.Should().Be("[0,\"\"]");
	}

	[Theory]
	[MemberData(nameof(EmptyKeys))]
	public void For_EmptyKey_Throws(object? key)
	{
		var act = () => EntityReference.For(typeof(TestEntity), key);

		act.Should().Throw<ArgumentException>();
	}

	public static TheoryData<object?> EmptyKeys => new() { null, 0, 0L, Guid.Empty, "", " " };

	[Fact]
	public void ImplicitConversion_UsesConcreteTypeAndId()
	{
		EntityReference reference = new TestEntity(7);

		reference.Should().Be(EntityReference.For<TestEntity, int>(7));
	}

	[Fact]
	public void ImplicitConversion_UnsavedEntity_Throws()
	{
		var act = () => (EntityReference)new TestEntity(0);

		act.Should().Throw<ArgumentException>();
	}

	[Fact]
	public void Restore_EqualsReferenceFromKey()
	{
		var reference = EntityReference.For<OrderItem, int>(5);

		EntityReference.Restore(reference.Type, reference.Key).Should().Be(reference);
	}

	[Fact]
	public void HistoryReasons_FlushReturnsAndClears()
	{
		var entity = new TestEntity(1);
		var reason = SettingFieldMaxLengthMessage.Create("name", 4);

		entity.Explain(reason);

		entity.FlushHistoryReasons().Should().Equal(reason);
		entity.FlushHistoryReasons().Should().BeEmpty();
	}

	private sealed class TestEntity(int id) : Entity<TestEntity, int>
	{
		public int Id { get; } = id;

		public override int GetId() => Id;

		public void Explain(ILocalizableMessage reason) => AddHistoryReason(reason);
	}
}
