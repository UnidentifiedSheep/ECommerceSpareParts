using FluentAssertions;
using Main.Entities.Product;
using Main.Entities.Product.Exceptions;
using Main.Entities.Product.Product;
using Main.Modules.Product.Application.Models.ProductMerge;
using Main.Modules.Product.Application.Queries.Products.GetProductMergePreview;
using Tests.TestContainers.Combined;
using Tests.TestContexts;

namespace Tests.ProductMergeTests;

public sealed class GetProductMergePreviewTests : IntegrationTest
{
	public GetProductMergePreviewTests(CombinedContainerFixture fixture) : base(fixture)
		=> RegisterBasicContext<ProductTestContext>();

	private IReadOnlyList<Product> Products => GetContext<ProductTestContext>().Products;

	[Fact]
	public async Task ReturnsMergedProduct_WarningsAndAffectedRows()
	{
		var (source, target) = (Products[0], Products[1]);
		var otherProducer = Products.First(product => product.ProducerId != target.ProducerId).ProducerId;
		source.SetProducerId(otherProducer);
		source.SetDescription("Source description");
		target.SetDescription(null);
		var image = ProductImage.CreateFromStorageKey(source.Id, "preview.webp");
		await Context.AddRangeAsync([ProductEan.Create(source.Id, "4600000000099"), image], CancellationToken);
		await Context.SaveChangesAsync(CancellationToken);
		DiscardPendingDomainEvents();

		var result = await Mediator.Send(new GetProductMergePreviewQuery(source.Id, target.Id), CancellationToken);

		result.Product.TargetId.Should().Be(target.Id);
		result.Product.Sku.Should().Be(target.Sku.Value);
		result.Product.Description.Should().Be("Source description");
		result.Product.Eans.Should().Contain("4600000000099");
		result.Product.Images.Should().ContainSingle(url => url.EndsWith(image.StorageKey));
		result.Warnings.Should()
			.ContainSingle(warning => warning.Key == ProductMergeWarningProducerDiffersMessage.Key)
			.Which.Message.Should()
			.NotBeNullOrWhiteSpace();
		result.AffectedRows.Should()
			.Contain(rows => rows.Participant == "eans" && rows.Count == 1 && rows.Label.Length > 0)
			.And.Contain(rows => rows.Participant == "images" && rows.Count == 1)
			.And.NotContain(rows => rows.Count == 0);
	}

	[Fact]
	public async Task SameProduct_IsRejected()
	{
		var act = () => Mediator.Send(new GetProductMergePreviewQuery(Products[0].Id, Products[0].Id), CancellationToken);

		await act.Should().ThrowAsync<ProductMergeSelfException>();
	}

	[Fact]
	public async Task MissingProduct_IsRejected()
	{
		var act = () => Mediator.Send(new GetProductMergePreviewQuery(Products[0].Id, int.MaxValue), CancellationToken);

		await act.Should().ThrowAsync<ProductNotFoundException>();
	}
}
