using Application.Common.Attributes;
using Application.Common.Interfaces.Persistence;
using FluentAssertions;
using Main.Entities.Product.Stock;
using Main.Modules.Product.Abstractions;
using Main.Modules.Product.Persistence.ProductMerging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Persistence.Context;
using Tests.TestContainers.Combined;
using Tests.TestContexts.Storage;

namespace Tests.ProductMergeTests.Participants;

public sealed class ProductStockMergeParticipantTests : ProductMergeParticipantTestsBase<ProductStockMergeParticipant>
{
	public ProductStockMergeParticipantTests(CombinedContainerFixture fixture) : base(fixture)
		=> RegisterBasicContext<StorageTestContext>();

	private string[] StorageCodes
		=> GetContext<StorageTestContext>().Storages.Select(x => x.Code).Order().Take(3).ToArray();

	[Fact]
	public async Task SumsSharedStorages_MovesOthersAndKeepsTargetOnly()
	{
		var (shared, sourceOnly, targetOnly) = (StorageCodes[0], StorageCodes[1], StorageCodes[2]);
		await AddAsync(
			ProductStock.Create(shared, SourceId, 3),
			ProductStock.Create(shared, TargetId, 2),
			ProductStock.Create(sourceOnly, SourceId, 4),
			ProductStock.Create(targetOnly, TargetId, 1));

		(await CountAsync()).Should().Be(2);
		await MergeAsync();

		(await LoadAsync<ProductStock>())
			.Where(x => x.ProductId == SourceId || x.ProductId == TargetId)
			.Select(x => (x.StorageCode, x.ProductId, x.Quantity))
			.Should()
			.BeEquivalentTo([(shared, TargetId, 5), (sourceOnly, TargetId, 4), (targetOnly, TargetId, 1)]);
	}

	[Fact]
	public async Task LocksTargetStocks_UntilTransactionCompletes()
	{
		var (shared, targetOnly) = (StorageCodes[0], StorageCodes[2]);
		await AddAsync(
			ProductStock.Create(shared, SourceId, 3),
			ProductStock.Create(targetOnly, TargetId, 1));

		await Scope.ServiceProvider.GetRequiredService<IApplicationTransaction>()
			.WithSettings(new TransactionalAttribute())
			.ExecuteAsync(
				async (context, cancellationToken) =>
				{
					await context.GetRequiredService<IEnumerable<IProductMergeParticipant>>()
						.OfType<ProductStockMergeParticipant>()
						.Single()
						.MergeAsync(SourceId, TargetId, cancellationToken);

					await using var otherScope = Sp.CreateAsyncScope();
					var otherContext = otherScope.ServiceProvider.GetRequiredService<UnifiedDbContext>();
					var lockUntouchedTargetRow = () => otherContext.Database.ExecuteSqlInterpolatedAsync(
						$"SELECT 1 FROM public.product_stocks WHERE storage_code = {targetOnly} AND product_id = {TargetId} FOR UPDATE NOWAIT",
						cancellationToken);

					(await lockUntouchedTargetRow.Should().ThrowAsync<PostgresException>())
						.Which.SqlState.Should()
						.Be(PostgresErrorCodes.LockNotAvailable);
				},
				CancellationToken);
	}
}
