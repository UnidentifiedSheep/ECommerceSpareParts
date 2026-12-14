using System.Text.Json;
using Domain.CommonEntities.Job;
using FluentAssertions;
using Main.Modules.Product.Application.Lrts.ProductMerge;
using Main.Modules.Product.Application.Lrts.ProductMergeByIds;
using Microsoft.EntityFrameworkCore;
using Tests.Extensions;
using Tests.TestContainers.Combined;
using Tests.TestContexts;

namespace Tests.LrtsTests;

public sealed class ProductMergeByIdsLrtTests
	: CsvLrtIntegrationTest<ProductMergeByIdsLrt, ProductMergeByIdsInputState, ProductMergeByIdsState>
{
	public ProductMergeByIdsLrtTests(CombinedContainerFixture fixture) : base(fixture)
		=> RegisterBasicContext<ProductTestContext>();

	private ProductTestContext TestContext => GetContext<ProductTestContext>();

	[Fact]
	public async Task ValidRows_QueueMergeJobs_AndDuplicatesAreSkipped()
	{
		var products = TestContext.Products.Take(4).ToArray();

		var execution = await ExecuteCsv(
			"SourceId,TargetId",
			[
				CsvRow(products[0].Id, products[1].Id),
				CsvRow(products[2].Id, products[3].Id),
				CsvRow(products[0].Id, products[1].Id),
				CsvRow(products[1].Id, products[0].Id)
			],
			fileName => new ProductMergeByIdsInputState { FileName = fileName });

		execution.ShouldSucceed();
		execution.State.Checkpoint!.CurrentLine.Should().Be(4);
		execution.State.Errors.Should().BeEmpty();

		var inputs = await GetQueuedMergeInputs();
		inputs.Select(x => (x.SourceId, x.TargetId))
			.Should()
			.BeEquivalentTo(
			[
				(products[0].Id, products[1].Id),
				(products[2].Id, products[3].Id)
			]);
		inputs.Should().OnlyContain(x => x.NotifyUserId == null);
	}

	[Fact]
	public async Task InvalidRows_AreReported_AndValidRowsAreQueued()
	{
		var products = TestContext.Products.Take(2).ToArray();

		var execution = await ExecuteCsv(
			"SourceId,TargetId",
			[
				CsvRow(0, products[1].Id),
				CsvRow(products[0].Id, -1),
				CsvRow(products[0].Id, products[0].Id),
				CsvRow(products[0].Id, "not-an-id"),
				CsvRow(products[0].Id, products[1].Id)
			],
			fileName => new ProductMergeByIdsInputState { FileName = fileName });

		execution.ShouldSucceed();
		execution.State.Errors.Select(x => x.RowIdx).Should().Equal(1, 2, 3, 4);

		var inputs = await GetQueuedMergeInputs();
		inputs.Should()
			.ContainSingle()
			.Which
			.Should()
			.Match<ProductMergeInputState>(x => x.SourceId == products[0].Id && x.TargetId == products[1].Id);
	}

	[Fact]
	public async Task SecondRunOfSameFile_DoesNotQueueDuplicateJobs()
	{
		var products = TestContext.Products.Take(2).ToArray();
		string[] rows = [CsvRow(products[0].Id, products[1].Id)];

		(await ExecuteCsv(
				"SourceId,TargetId",
				rows,
				fileName => new ProductMergeByIdsInputState { FileName = fileName }))
			.ShouldSucceed();
		var second = await ExecuteCsv(
			"SourceId,TargetId",
			rows,
			fileName => new ProductMergeByIdsInputState { FileName = fileName });

		second.ShouldSucceed();
		second.State.Errors.Should().BeEmpty();
		(await GetQueuedMergeInputs()).Should().ContainSingle();
	}

	private async Task<List<ProductMergeInputState>> GetQueuedMergeInputs()
		=> (await Context.Set<Job>()
				.AsNoTracking()
				.Where(x => x.SystemName == ProductMergeLrt.Name)
				.Select(x => x.State)
				.ToListAsync(CancellationToken))
			.Select(x => JsonSerializer.Deserialize<ProductMergeInputState>(x)!)
			.ToList();
}
