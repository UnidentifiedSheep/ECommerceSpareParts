using FluentAssertions;
using Lucene.Net.Index;
using Search.Writer.Persistence.Indexing.Operations;
using Search.Writer.Persistence.Interfaces;

namespace Search.Writer.Tests.Persistence.Reindexing;

public sealed class ReindexFromPreviousVersionTests
{
	private static readonly ReindexTestSchema Previous = new(1, indexTag: false);
	private static readonly ReindexTestSchema Current = new(2, indexTag: true);

	private static CancellationToken Token => TestContext.Current.CancellationToken;

	[Fact]
	public async Task Start_ReindexesPreviousVersionAndDeletesIt()
	{
		await using var index = await TestIndex<ReindexTestEntity>.Start(
			Current,
			root => Previous.WriteIndex(
				root,
				[ReindexTestSchema.Entity(1), ReindexTestSchema.Entity(2), ReindexTestSchema.Entity(3)],
				2));

		await index.Host.Enqueue(Upsert(ReindexTestSchema.Entity(4)), Token);

		index.ReadCommitted().Select(entity => entity.Id).Should().BeEquivalentTo([1, 3, 4]);
		index.Count(new Lucene.Net.Search.TermQuery(Current.Tag!.Term("tag-3"))).Should().Be(1);
		Directory.Exists(Path.Combine(index.Root, Previous.VersionedName)).Should().BeFalse();
	}

	[Fact]
	public async Task Start_AfterInterruptedReindex_RebuildsFromScratch()
	{
		await using var index = await TestIndex<ReindexTestEntity>.Start(
			Current,
			root =>
			{
				Previous.WriteIndex(root, [ReindexTestSchema.Entity(1), ReindexTestSchema.Entity(2)]);
				Current.WriteIndex(root, [ReindexTestSchema.Entity(1), ReindexTestSchema.Entity(99)]);
			});

		await index.Host.Enqueue(Upsert(), Token);

		index.ReadCommitted().Select(entity => entity.Id).Should().BeEquivalentTo([1, 2]);
	}

	[Fact]
	public async Task Start_DoesNotPublishOrApplyOperationsUntilReindexCompletes()
	{
		var reindexer = new BlockingReindexer();
		await using var index = await TestIndex<ReindexTestEntity>.Start(
			Current,
			root => Previous.WriteIndex(root, [ReindexTestSchema.Entity(1)]),
			reindexer);
		reindexer.Started.Wait(Token);

		var operation = index.Host.Enqueue(Upsert(ReindexTestSchema.Entity(2)), Token);
		await Task.Delay(100, Token);

		index.Host.Replicator.CheckForUpdate(null).Should().BeNull();
		operation.IsCompleted.Should().BeFalse();

		reindexer.Release.Set();
		await operation;

		index.Host.Replicator.CheckForUpdate(null).Should().NotBeNull();
	}

	[Fact]
	public async Task Start_WithoutPreviousVersion_PublishesImmediately()
	{
		await using var index = await TestIndex<ReindexTestEntity>.Start(Current);

		index.Host.Replicator.CheckForUpdate(null).Should().NotBeNull();
	}

	[Fact]
	public async Task Start_WhenReindexDisabled_DeletesPreviousVersionWithoutCopying()
	{
		await using var index = await TestIndex<ReindexTestEntity>.Start(
			Current,
			root => Previous.WriteIndex(root, [ReindexTestSchema.Entity(1)]),
			reindexFromPreviousVersion: false);

		await index.Host.Enqueue(Upsert(), Token);

		index.ReadCommitted().Should().BeEmpty();
		Directory.Exists(Path.Combine(index.Root, Previous.VersionedName)).Should().BeFalse();
	}

	private static UpsertOperation<ReindexTestEntity> Upsert(params ReindexTestEntity[] entities) => new(entities);

	private sealed class BlockingReindexer : IIndexReindexer<ReindexTestEntity>
	{
		public ManualResetEventSlim Started { get; } = new();

		public ManualResetEventSlim Release { get; } = new();

		public long Reindex(IndexWriter target, string previousDirectory, CancellationToken cancellationToken)
		{
			Started.Set();
			Release.Wait(cancellationToken);
			return 0;
		}
	}
}
