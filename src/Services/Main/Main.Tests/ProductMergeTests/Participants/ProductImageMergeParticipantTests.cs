using System.Text.Json;
using Domain.CommonEntities.Job;
using FluentAssertions;
using Main.Entities.Product.Product;
using Main.Modules.Product.Application.Lrts.DeleteProductImages;
using Main.Modules.Product.Persistence.ProductMerging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using S3.Core.Options;
using Tests.TestContainers.Combined;

namespace Tests.ProductMergeTests.Participants;

public sealed class ProductImageMergeParticipantTests(CombinedContainerFixture fixture)
	: ProductMergeParticipantTestsBase<ProductImageMergeParticipant>(fixture)
{
	[Fact]
	public async Task MovesUniqueImages_AndRemovesDuplicatesWithStorageCleanup()
	{
		var withoutETag = ProductImage.CreateFromStorageKey(Source.Id, "without-etag.webp");
		var unique = Image(Source.Id, "unique.webp", "unique-etag");
		var duplicate = Image(Source.Id, "duplicate.webp", "shared-etag");
		var targetImage = Image(Target.Id, "target.webp", "shared-etag");
		await AddAsync(withoutETag, unique, duplicate, targetImage);

		(await CountAsync()).Should().Be(3);
		await MergeAsync();

		(await LoadAsync<ProductImage>())
			.Where(x => x.ProductId == Source.Id || x.ProductId == Target.Id)
			.Select(x => (x.ProductId, x.StorageKey))
			.Should()
			.BeEquivalentTo(
			[
				(Target.Id, withoutETag.StorageKey),
				(Target.Id, unique.StorageKey),
				(Target.Id, targetImage.StorageKey)
			]);

		var cleanup = await Context.Set<Job>()
			.AsNoTracking()
			.SingleAsync(job => job.SystemName == DeleteProductImagesLrt.Name, CancellationToken);
		JsonSerializer.Deserialize<DeleteProductImagesInputState>(cleanup.State)!
			.StorageKeys
			.Should()
			.Equal(duplicate.StorageKey);
	}

	private static ProductImage Image(int productId, string fileName, string eTag)
	{
		var image = ProductImage.CreateFromStorageKey(productId, fileName);
		image.SetStorageETag(eTag);
		return image;
	}

	[Fact]
	public async Task Preview_MatchesMergedImages()
	{
		await AddAsync(
			ProductImage.CreateFromStorageKey(Source.Id, "preview-without-etag.webp"),
			Image(Source.Id, "preview-unique.webp", "preview-unique"),
			Image(Source.Id, "preview-duplicate.webp", "preview-shared"),
			Image(Target.Id, "preview-target.webp", "preview-shared"));

		var preview = await PreviewAsync();
		await MergeAsync();

		var imagesBaseUrl = Scope.ServiceProvider.GetRequiredService<IOptions<S3BucketsOptions>>()
			.Value.Images.PublicBaseUrl.TrimEnd('/') + "/";
		preview.Images.Should()
			.BeEquivalentTo(
				(await LoadAsync<ProductImage>())
				.Where(x => x.ProductId == Target.Id)
				.Select(x => imagesBaseUrl + x.StorageKey));
	}
}
