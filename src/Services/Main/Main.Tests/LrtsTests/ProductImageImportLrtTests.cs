using Application.Common.Interfaces.Cache;
using Domain.CommonEnums;
using FluentAssertions;
using Main.Entities.Product.Product;
using Main.Modules.Product.Application.Lrts.ProductImageImport;
using Main.Modules.Product.Application.Products.Interfaces;
using Main.Modules.Product.Application.Static;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tests.Extensions;
using Tests.TestContainers.Combined;
using Tests.TestContexts;

namespace Tests.LrtsTests;

public sealed class ProductImageImportLrtTests : CsvLrtIntegrationTest<ProductImageImportLrt, ProductImageImportInputState, ProductImageImportState>
{
	public ProductImageImportLrtTests(CombinedContainerFixture fixture) : base(fixture)
		=> RegisterBasicContext<ProductTestContext>();

	private ProductTestContext TestContext => GetContext<ProductTestContext>();

	[Fact]
	public async Task ImportsExistingKeys_WithoutDuplicatesOrRemovingOtherImages()
	{
		var products = TestContext.Products.Take(2).ToArray();
		var existingImage = ProductImage.Create(products[0].Id, ".png");
		Context.Set<ProductImage>().Add(existingImage);
		await Context.SaveChangesAsync(CancellationToken);
		string[] rows =
		[
			CsvRow(products[0].Id, "Photo.JPG"),
			CsvRow(products[0].Id, "Photo.JPG"),
			CsvRow(products[1].Id, "Other.JPG"),
			CsvRow(products[0].Id, "supplier/Фото товара.webp")
		];

		for (var attempt = 0; attempt < 2; attempt++)
		{
			var execution = await ExecuteCsv(
				"ProductId,FileName",
				rows,
				fileName => new ProductImageImportInputState { FileName = fileName });

			execution.ShouldSucceed();
			var state = execution.State;
			state.Checkpoint!.CurrentLine.Should().Be(4);
			state.Errors.Should().BeEmpty();
		}

		var keys = (await Context.Set<ProductImage>().AsNoTracking().ToListAsync(CancellationToken))
			.Select(image => image.GetId());
		keys.Should()
			.BeEquivalentTo(
				new[]
				{
					existingImage.GetId(),
					(products[0].Id, $"products/{products[0].Id}/Photo.JPG"),
					(products[1].Id, $"products/{products[1].Id}/Other.JPG"),
					(products[0].Id, $"products/{products[0].Id}/supplier/Фото товара.webp")
				});
	}

	[Fact]
	public async Task InvalidRows_AreReportedWithoutDiscardingValidImages()
	{
		var productId = TestContext.Products[0].Id;
		var execution = await ExecuteCsv(
			"ProductId,FileName",
			[
				CsvRow(0, "photo.jpg"),
				CsvRow(-1, "photo.jpg"),
				CsvRow("not-an-id", "photo.jpg"),
				CsvRow(productId, ""),
				CsvRow(productId, "products/"),
				CsvRow(productId, "photo.exe"),
				CsvRow(productId, "../photo.jpg"),
				CsvRow(productId, "https://example.com/photo.jpg"),
				CsvRow(productId, new string('a', 244) + ".jpg"),
				CsvRow(productId, "photo.webp")
			],
			fileName => new ProductImageImportInputState { FileName = fileName });

		execution.ShouldSucceed();
		var state = execution.State;
		state.Checkpoint!.CurrentLine.Should().Be(10);
		state.Errors.Select(error => error.RowIdx).Should().Equal(Enumerable.Range(1, 9));
		var image = (await Context.Set<ProductImage>().AsNoTracking().ToListAsync(CancellationToken))
			.Should()
			.ContainSingle()
			.Which;
		image.GetId().Should().Be((productId, $"products/{productId}/photo.webp"));
	}

	[Fact]
	public async Task MissingProduct_FailsTheJobAndRollsBackTheWholeBatch()
	{
		var productId = TestContext.Products[0].Id;
		var execution = await ExecuteCsv(
			"ProductId,FileName",
			[
				CsvRow(productId, "first.jpg"),
				CsvRow(int.MaxValue, "missing.jpg"),
				CsvRow(productId, "last.jpg")
			],
			fileName => new ProductImageImportInputState { FileName = fileName });

		execution.Job.Status.Should().Be(JobStatus.Failed);
		execution.Job.Attempts.Should().Be(1);
		execution.Job.ErrorMessage.Should().Contain("product_images_product_id_fk");
		execution.State.Checkpoint.Should().BeNull();
		(await Context.Set<ProductImage>().AsNoTracking().ToListAsync(CancellationToken)).Should().BeEmpty();
	}

	[Fact]
	public async Task Import_InvalidatesCachedProductImages()
	{
		var productId = TestContext.Products[0].Id;
		await Scope.ServiceProvider
			.GetRequiredService<ICache>()
			.RemoveKeyAsync(ProductCacheKeys.Product(productId));
		var provider = Scope.ServiceProvider.GetRequiredService<IProductProvider>();
		var cached = await provider.GetProductOrSetAsync(productId, CancellationToken);
		cached.Images.Should().BeEmpty();

		var execution = await ExecuteCsv(
			"ProductId,FileName",
			[CsvRow(productId, "Photo.JPG")],
			fileName => new ProductImageImportInputState { FileName = fileName });

		execution.ShouldSucceed();
		var updated = await provider.GetProductOrSetAsync(productId, CancellationToken);
		updated.Images
			.Should()
			.ContainSingle()
			.Which
			.Should()
			.Be($"https://images.example.com/products/{productId}/Photo.JPG");
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public async Task SameFileNameForDifferentProducts_UsesSeparateObjects(bool imageAlreadyAssigned)
	{
		var products = TestContext.Products.Take(3).ToArray();
		if (imageAlreadyAssigned)
		{
			Context.Set<ProductImage>().Add(ProductImage.CreateFromStorageKey(products[0].Id, "owned.jpg"));
			await Context.SaveChangesAsync(CancellationToken);
		}

		var rows = new List<string>();
		if (!imageAlreadyAssigned)
			rows.Add(CsvRow(products[0].Id, "owned.jpg"));
		rows.Add(CsvRow(products[2].Id, "fresh.jpg"));
		rows.Add(CsvRow(products[1].Id, "owned.jpg"));

		var execution = await ExecuteCsv(
			"ProductId,FileName",
			rows,
			fileName => new ProductImageImportInputState { FileName = fileName });

		execution.ShouldSucceed();
		execution.Job.Attempts.Should().Be(1);
		var state = execution.State;
		state.Checkpoint!.CurrentLine.Should().Be(rows.Count);
		state.Errors.Should().BeEmpty();
		var images = await Context.Set<ProductImage>().AsNoTracking().ToListAsync(CancellationToken);
		images.Select(image => image.GetId())
			.Should()
			.BeEquivalentTo(
				new[]
				{
					(products[0].Id, $"products/{products[0].Id}/owned.jpg"),
					(products[1].Id, $"products/{products[1].Id}/owned.jpg"),
					(products[2].Id, $"products/{products[2].Id}/fresh.jpg")
				});
	}

	[Fact]
	public async Task DuplicateAcrossBatches_IsIgnoredAndCheckpointAdvances()
	{
		var productId = TestContext.Products[0].Id;
		var execution = await ExecuteCsv(
			"ProductId,FileName",
			Enumerable.Range(1, 1001).Select(_ => CsvRow(productId, "photo.jpg")),
			fileName => new ProductImageImportInputState { FileName = fileName });

		execution.ShouldSucceed();
		var state = execution.State;
		state.Checkpoint!.CurrentLine.Should().Be(1001);
		state.Errors.Should().BeEmpty();
		(await Context.Set<ProductImage>().AsNoTracking().ToListAsync(CancellationToken)).Should()
			.ContainSingle();
	}

	[Fact]
	public async Task ETagColumn_IsStoredWithoutQuotes_AndTooLongValueIsRowError()
	{
		var product = TestContext.Products[0];

		var execution = await ExecuteCsv(
			"ProductId,FileName,ETag",
			[
				CsvRow(product.Id, "with-etag.webp", "\"0123456789abcdef0123456789abcdef\""),
				CsvRow(product.Id, "without-etag.webp", string.Empty),
				CsvRow(product.Id, "too-long.webp", new string('a', ProductImage.StorageETagMaxLength + 1))
			],
			fileName => new ProductImageImportInputState { FileName = fileName });

		execution.ShouldSucceed();
		execution.State.Errors.Should().ContainSingle();
		var images = await Context.Set<ProductImage>().AsNoTracking().ToListAsync(CancellationToken);
		images.Single(image => image.StorageKey.EndsWith("with-etag.webp"))
			.StorageETag.Should()
			.Be("0123456789abcdef0123456789abcdef");
		images.Single(image => image.StorageKey.EndsWith("without-etag.webp")).StorageETag.Should().BeNull();
		images.Should().NotContain(image => image.StorageKey.EndsWith("too-long.webp"));
	}
}
