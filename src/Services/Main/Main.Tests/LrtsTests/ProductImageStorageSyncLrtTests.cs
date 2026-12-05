using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Application.Common.Interfaces.Events;
using Domain.CommonEntities.Job;
using FluentAssertions;
using Main.Entities.Product.Product;
using Main.Modules.Product.Application.Lrts.DeleteProductImages;
using Main.Modules.Product.Application.Lrts.ProductImageStorageSync;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Persistence.Context;
using Tests.Extensions;
using Tests.Stubs;
using Tests.TestContainers.Combined;
using Tests.TestContexts;

namespace Tests.LrtsTests;

public sealed class ProductImageStorageSyncLrtTests
	: LrtIntegrationTest<ProductImageStorageSyncLrt, ProductImageStorageSyncInputState, ProductImageStorageSyncState>
{
	private const string Bucket = "images";

	public ProductImageStorageSyncLrtTests(CombinedContainerFixture fixture) : base(fixture)
		=> RegisterBasicContext<ProductTestContext>();

	private S3StorageServiceStub S3 => Sp.GetRequiredService<S3StorageServiceStub>();

	private int ProductId => GetContext<ProductTestContext>().Products[0].Id;

	[Fact]
	public async Task FillsOnlyEmptyETags_AndKeepsMissingImages_ByDefault()
	{
		var withFile = await AddImageAsync("with-file.webp", "with file content");
		var withETag = await AddImageAsync("with-etag.webp", "with etag content", "old-etag");
		var withoutFile = await AddImageAsync("without-file.webp");

		var execution = await ExecuteLrt(new ProductImageStorageSyncInputState());

		execution.ShouldSucceed();
		var images = await LoadImagesAsync();
		images[withFile.StorageKey].StorageETag.Should().Be(Md5("with file content"));
		images[withETag.StorageKey].StorageETag.Should().Be("old-etag");
		images.Should().ContainKey(withoutFile.StorageKey);
		images[withoutFile.StorageKey].StorageETag.Should().BeNull();

		var state = execution.State;
		state.Total.Should().Be(2);
		state.Processed.Should().Be(2);
		state.Updated.Should().Be(1);
		state.Missing.Should().Be(1);
		state.Deleted.Should().Be(0);
		state.LastStorageKey.Should().Be(new[] { withFile.StorageKey, withoutFile.StorageKey }.Max());
	}

	[Fact]
	public async Task OverwriteExisting_UpdatesChangedETags_AndSkipsUnchanged()
	{
		var stale = await AddImageAsync("stale.webp", "stale content", "old-etag");
		var actual = await AddImageAsync("actual.webp", "actual content", Md5("actual content"));

		var execution = await ExecuteLrt(new ProductImageStorageSyncInputState { OverwriteExisting = true });

		execution.ShouldSucceed();
		var images = await LoadImagesAsync();
		images[stale.StorageKey].StorageETag.Should().Be(Md5("stale content"));
		images[actual.StorageKey].StorageETag.Should().Be(Md5("actual content"));

		var state = execution.State;
		state.Total.Should().Be(2);
		state.Processed.Should().Be(2);
		state.Updated.Should().Be(1);
		state.Missing.Should().Be(0);
	}

	[Fact]
	public async Task DeleteMissing_RemovesImagesWithoutFile_AndQueuesStorageCleanup()
	{
		var withFile = await AddImageAsync("kept.webp", "kept content");
		var withoutFile = await AddImageAsync("lost.webp");

		var execution = await ExecuteLrt(new ProductImageStorageSyncInputState { DeleteMissing = true });

		execution.ShouldSucceed();
		var images = await LoadImagesAsync();
		images.Keys.Should().BeEquivalentTo([withFile.StorageKey]);
		images[withFile.StorageKey].StorageETag.Should().Be(Md5("kept content"));

		var state = execution.State;
		state.Missing.Should().Be(1);
		state.Deleted.Should().Be(1);

		var cleanup = await Context.Set<Job>()
			.AsNoTracking()
			.SingleAsync(job => job.SystemName == DeleteProductImagesLrt.Name, CancellationToken);
		JsonSerializer.Deserialize<DeleteProductImagesInputState>(cleanup.State)!
			.StorageKeys
			.Should()
			.Equal(withoutFile.StorageKey);
	}

	[Fact]
	public async Task DeleteMissing_InterruptsWithoutDeleting_WhenMaxDeletedExceeded()
	{
		var first = await AddImageAsync("first-lost.webp");
		var second = await AddImageAsync("second-lost.webp");

		var execution = await ExecuteLrt(
			new ProductImageStorageSyncInputState
			{
				DeleteMissing = true,
				MaxDeleted = 1
			});

		execution.ShouldBeInterrupted();
		(await LoadImagesAsync()).Keys.Should().BeEquivalentTo([first.StorageKey, second.StorageKey]);
	}

	[Fact]
	public async Task DeleteMissing_InterruptsWithoutDeleting_WhenMissingRatioExceeded()
	{
		await AddImageAsync("present.webp", "present content");
		var lost = await AddImageAsync("lost.webp");

		var execution = await ExecuteLrt(
			new ProductImageStorageSyncInputState
			{
				DeleteMissing = true,
				MaxMissingRatio = 0.4,
				MinCheckedForMissingRatio = 2
			});

		execution.ShouldBeInterrupted();
		(await LoadImagesAsync()).Should().ContainKey(lost.StorageKey);
	}

	[Fact]
	public async Task RepeatedExecution_IsIdempotent()
	{
		var image = await AddImageAsync("repeat.webp", "repeat content");

		var first = await ExecuteLrt(new ProductImageStorageSyncInputState());
		var second = await ExecuteLrt(new ProductImageStorageSyncInputState());

		first.ShouldSucceed();
		second.ShouldSucceed();
		(await LoadImagesAsync())[image.StorageKey].StorageETag.Should().Be(Md5("repeat content"));

		var state = second.State;
		state.Total.Should().Be(0);
		state.Processed.Should().Be(0);
		state.Updated.Should().Be(0);
	}

	private async Task<ProductImage> AddImageAsync(string fileName, string? content = null, string? eTag = null)
	{
		var image = ProductImage.CreateFromStorageKey(ProductId, fileName);
		if (eTag is not null)
			image.SetStorageETag(eTag);

		await Context.AddAsync(image, CancellationToken);
		await Context.SaveChangesAsync(CancellationToken);
		Scope.ServiceProvider.GetRequiredService<IDomainEventScope>().Flush();

		if (content is not null)
			S3.SetFile(Bucket, image.StorageKey, content);

		return image;
	}

	private async Task<Dictionary<string, ProductImage>> LoadImagesAsync()
	{
		using var scope = Sp.CreateScope();
		return await scope.ServiceProvider
			.GetRequiredService<UnifiedDbContext>()
			.Set<ProductImage>()
			.AsNoTracking()
			.ToDictionaryAsync(image => image.StorageKey, CancellationToken);
	}

	private static string Md5(string content)
		=> Convert.ToHexStringLower(MD5.HashData(Encoding.UTF8.GetBytes(content)));
}
