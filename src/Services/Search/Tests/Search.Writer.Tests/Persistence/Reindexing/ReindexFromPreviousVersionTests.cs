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

	[Fact]
	public async Task Start_WhenReindexFails_StopsLoopAndKeepsPreviousVersion()
	{
		await using var index = await TestIndex<ReindexTestEntity>.Start(
			Current,
			root => Previous.WriteIndex(root, [ReindexTestSchema.Entity(1)]),
			new FailingReindexer());

		await WaitUntilStopped(index.Host);

		Directory.Exists(Path.Combine(index.Root, Previous.VersionedName)).Should().BeTrue();
		index.Host.Replicator.CheckForUpdate(null).Should().BeNull();
	}

	[Fact]
	public async Task Stop_DuringReindex_CancelsItAndKeepsPreviousVersion()
	{
		var reindexer = new CancellableReindexer();
		await using var index = await TestIndex<ReindexTestEntity>.Start(
			Current,
			root => Previous.WriteIndex(root, [ReindexTestSchema.Entity(1)]),
			reindexer);
		reindexer.Started.Wait(Token);

		await index.Host.StopAsync(Token);

		index.Host.IsRunning.Should().BeFalse();
		Directory.Exists(Path.Combine(index.Root, Previous.VersionedName)).Should().BeTrue();
		index.Host.Replicator.CheckForUpdate(null).Should().BeNull();
	}

	[Fact]
	public async Task Start_WithSeveralOlderVersions_ReindexesNewestAndDeletesAll()
	{
		var oldest = new ReindexTestSchema(1, indexTag: false);
		var previous = new ReindexTestSchema(2, indexTag: false);
		var current = new ReindexTestSchema(3, indexTag: true);
		await using var index = await TestIndex<ReindexTestEntity>.Start(
			current,
			root =>
			{
				oldest.WriteIndex(root, [ReindexTestSchema.Entity(1)]);
				previous.WriteIndex(root, [ReindexTestSchema.Entity(2), ReindexTestSchema.Entity(3)]);
			});

		await index.Host.Enqueue(Upsert(), Token);

		index.ReadCommitted().Select(entity => entity.Id).Should().BeEquivalentTo([2, 3]);
		Directory.Exists(Path.Combine(index.Root, oldest.VersionedName)).Should().BeFalse();
		Directory.Exists(Path.Combine(index.Root, previous.VersionedName)).Should().BeFalse();
	}

	[Fact]
	public async Task Start_AfterCompletedReindex_KeepsCurrentDataAndOnlyDeletesPreviousVersion()
	{
		await using var index = await TestIndex<ReindexTestEntity>.Start(
			Current,
			root => Previous.WriteIndex(root, [ReindexTestSchema.Entity(1), ReindexTestSchema.Entity(2)]));
		await index.Host.Enqueue(Upsert(ReindexTestSchema.Entity(5)), Token);
		Previous.WriteIndex(index.Root, [ReindexTestSchema.Entity(9)]);

		await index.Restart();
		await index.Host.Enqueue(Upsert(), Token);

		index.ReadCommitted().Select(entity => entity.Id).Should().BeEquivalentTo([1, 2, 5]);
		Directory.Exists(Path.Combine(index.Root, Previous.VersionedName)).Should().BeFalse();
		index.Host.Replicator.CheckForUpdate(null).Should().NotBeNull();
	}

	private static async Task WaitUntilStopped(IReplicatedIndex host)
	{
		var timeout = DateTime.UtcNow.AddSeconds(10);
		while (host.IsRunning && DateTime.UtcNow < timeout)
			await Task.Delay(20, Token);
		host.IsRunning.Should().BeFalse();
	}

	private static UpsertOperation<ReindexTestEntity> Upsert(params ReindexTestEntity[] entities) => new(entities);

	private sealed class FailingReindexer : IIndexReindexer<ReindexTestEntity>
	{
		public long Reindex(IndexWriter target, string previousDirectory, CancellationToken cancellationToken)
			=> throw new IOException("Disk failure.");
	}

	private sealed class CancellableReindexer : IIndexReindexer<ReindexTestEntity>
	{
		public ManualResetEventSlim Started { get; } = new();

		public long Reindex(IndexWriter target, string previousDirectory, CancellationToken cancellationToken)
		{
			Started.Set();
			cancellationToken.WaitHandle.WaitOne();
			cancellationToken.ThrowIfCancellationRequested();
			return 0;
		}
	}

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
