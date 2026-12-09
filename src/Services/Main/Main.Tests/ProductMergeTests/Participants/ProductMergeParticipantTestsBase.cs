using Attributes;
using Application.Common.Interfaces.Persistence;
using Main.Entities.Product.Product;
using Main.Modules.Product.Abstractions;
using Main.Modules.Product.Abstractions.Models.ProductMerge;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Persistence.Context;
using Tests.TestContainers.Combined;
using Tests.TestContexts;

namespace Tests.ProductMergeTests.Participants;

public abstract class ProductMergeParticipantTestsBase<TParticipant> : IntegrationTest
	where TParticipant : IProductMergeParticipant
{
	protected ProductMergeParticipantTestsBase(CombinedContainerFixture fixture) : base(fixture)
		=> RegisterBasicContext<ProductTestContext>();

	protected IReadOnlyList<Product> Products => GetContext<ProductTestContext>().Products;

	protected virtual Product Source => Products[0];

	protected virtual Product Target => Products[1];

	protected virtual int SourceId => Source.Id;

	protected virtual int TargetId => Target.Id;

	protected TParticipant Participant
		=> Scope.ServiceProvider.GetServices<IProductMergeParticipant>().OfType<TParticipant>().Single();

	protected Task<int> CountAsync() => Participant.CountAsync(SourceId, CancellationToken);

	protected Task MergeAsync()
		=> Scope.ServiceProvider.GetRequiredService<IApplicationTransaction>()
			.WithSettings(new TransactionalAttribute())
			.ExecuteAsync(
				(context, cancellationToken) => context
					.GetRequiredService<IEnumerable<IProductMergeParticipant>>()
					.OfType<TParticipant>()
					.Single()
					.MergeAsync(SourceId, TargetId, cancellationToken),
				CancellationToken);

	protected async Task<ProductMergePreview> PreviewAsync()
	{
		var preview = new ProductMergePreview(SourceId, TargetId);
		await ((IProductMergeParticipant)Participant).ApplyPreviewAsync(preview, CancellationToken);
		return preview;
	}

	protected static IReadOnlyList<string> WarningKeys(ProductMergePreview preview)
		=> preview.Warnings.Select(warning => warning.MessageKey).ToList();

	protected async Task AddAsync(params object[] entities)
	{
		await Context.AddRangeAsync(entities, CancellationToken);
		await Context.SaveChangesAsync(CancellationToken);
		DiscardPendingDomainEvents();
	}

	protected async Task<List<T>> LoadAsync<T>() where T : class
	{
		using var scope = Sp.CreateScope();
		return await scope.ServiceProvider.GetRequiredService<UnifiedDbContext>()
			.Set<T>()
			.AsNoTracking()
			.ToListAsync(CancellationToken);
	}
}
