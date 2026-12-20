using FluentAssertions;
using Main.Api.GraphQl.References;
using Main.Api.GraphQl.Types;
using Main.Api.GraphQl.Types.Product;
using Main.Api.GraphQl.Types.User;
using SchemaGeneration.Abstractions.Enums;

namespace Tests.GraphQl;

public sealed class GqlReferenceFactoryTests
{
	[Fact]
	public void Create_BuildsObjectsByKey()
	{
		var userId = Guid.NewGuid();

		GqlReferenceFactory.Create(SchemaEntity.Product, 5).Should().BeOfType<GqlProduct>().Which.Id.Should().Be(5);
		GqlReferenceFactory.Create(SchemaEntity.User, userId).Should().BeOfType<GqlUser>().Which.Id.Should().Be(userId);
		GqlReferenceFactory.Create(SchemaEntity.Storage, "MAIN").Should().BeOfType<GqlStorage>().Which.Code.Should().Be("MAIN");
	}

	[Fact]
	public void Create_WrongKeyType_Throws()
	{
		var act = () => GqlReferenceFactory.Create(SchemaEntity.Product, Guid.NewGuid());

		act.Should().Throw<ArgumentException>();
	}

	[Fact]
	public async Task CreateAsync_NullKey_ReturnsNull()
		=> (await GqlReferenceFactory.CreateAsync(SchemaEntity.Currency, null, null!, CancellationToken.None))
			.Should().BeNull();

	[Theory]
	[InlineData(SchemaEntity.Product, "Product")]
	[InlineData(SchemaEntity.Currency, "Currency")]
	[InlineData(SchemaEntity.Storage, "Storage")]
	[InlineData(SchemaEntity.SaleContent, "SaleContent")]
	public void TypeName_MatchesGraphQlType(SchemaEntity entity, string name)
		=> GqlReferenceFactory.TypeName(entity).Should().Be(name);
}
