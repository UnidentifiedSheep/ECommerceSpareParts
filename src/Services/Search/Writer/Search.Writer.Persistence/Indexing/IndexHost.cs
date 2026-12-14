using System.Globalization;
using System.Threading.Channels;
using Lucene.Net.Index;
using Lucene.Net.Replicator;
using Lucene.Net.Search;
using Lucene.Net.Store;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Search.Abstractions.Options;
using Search.Index;
using Search.Index.Analysis;
using Search.Writer.Persistence.Indexing.Operations;
using Search.Writer.Persistence.Interfaces;
using Directory = Lucene.Net.Store.Directory;

namespace Search.Writer.Persistence.Indexing;

internal sealed class IndexHost<TEntity> : IHostedService, IReplicatedIndex, IDisposable where TEntity : class
{
	private readonly IndexSchema<TEntity> _schema;
	private readonly SearchWriterOptions _options;
	private readonly TimeProvider _timeProvider;
	private readonly ILogger<IndexHost<TEntity>> _logger;
	private readonly Channel<IndexOperation<TEntity>> _operations;
	private readonly Directory _directory;
	private readonly IndexWriter _writer;
	private readonly SearcherManager _searchers;
	private readonly LocalReplicator _replicator = new();
	private readonly IIndexReindexer<TEntity> _reindexer;
	private readonly string? _previousDirectory;
	private string? _reindexedFrom;
	private readonly CancellationTokenSource _stopping = new();
	private Task? _loop;
	private bool _hasUnpublishedCommit;
	private DateTimeOffset _lastPublishedAt;

	public IndexHost(
		IndexSchema<TEntity> schema,
		IOptions<SearchWriterOptions> options,
		TimeProvider timeProvider,
		IIndexReindexer<TEntity> reindexer,
		ILogger<IndexHost<TEntity>> logger)
	{
		_schema = schema;
		_reindexer = reindexer;
		_options = options.Value;
		_timeProvider = timeProvider;
		_logger = logger;
		_operations = Channel.CreateBounded<IndexOperation<TEntity>>(
			new BoundedChannelOptions(_options.QueueCapacity) { SingleReader = true });
		_directory = FSDirectory.Open(new DirectoryInfo(
			Path.Combine(_options.IndexPath, schema.VersionedName)));
		_reindexedFrom = ReadReindexedFrom(_directory);
		var previousDirectory = _options.ReindexFromPreviousVersion
			? StaleIndexDirectories.FindPrevious(_options.IndexPath, schema)
			: null;
		_previousDirectory = previousDirectory is not null && Path.GetFileName(previousDirectory) != _reindexedFrom
			? previousDirectory
			: null;
		_writer = new IndexWriter(
			_directory,
			new IndexWriterConfig(CatalogueAnalyzers.Version, schema.Analyzer)
			{
				OpenMode = OpenMode.CREATE_OR_APPEND,
				IndexDeletionPolicy = new SnapshotDeletionPolicy(new KeepOnlyLastCommitDeletionPolicy())
			});
		Commit();
		_searchers = new SearcherManager(_writer, true, null);
		if (_previousDirectory is null)
			Publish();
	}

	public string Name => _schema.VersionedName;

	public IReplicator Replicator => _replicator;

	public bool IsRunning => _loop is { IsCompleted: false };

	public async Task<long> Enqueue(IndexOperation<TEntity> operation, CancellationToken cancellationToken)
	{
		await _operations.Writer.WriteAsync(operation, cancellationToken);
		return await operation.Completion.WaitAsync(cancellationToken);
	}

	public Task StartAsync(CancellationToken cancellationToken)
	{
		DeleteStaleDirectories();
		_loop = Task.Run(RunAsync, CancellationToken.None);
		return Task.CompletedTask;
	}

	public async Task StopAsync(CancellationToken cancellationToken)
	{
		await _stopping.CancelAsync();
		_operations.Writer.TryComplete();
		if (_loop is not null)
			await Task.WhenAny(_loop).WaitAsync(cancellationToken);
	}

	public void Dispose()
	{
		_operations.Writer.TryComplete();
		_stopping.Dispose();
		_replicator.Dispose();
		_searchers.Dispose();
		_writer.Dispose();
		_directory.Dispose();
	}

	private void DeleteStaleDirectories()
	{
		foreach (var path in StaleIndexDirectories.Find(_options.IndexPath, _schema))
			if (!string.Equals(path, _previousDirectory, StringComparison.Ordinal))
				DeleteDirectory(path);
	}

	private void DeleteDirectory(string path)
	{
		try
		{
			System.IO.Directory.Delete(path, recursive: true);
			_logger.LogInformation("Stale index directory {Path} deleted.", path);
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
			_logger.LogWarning(exception, "Failed to delete stale index directory {Path}.", path);
		}
	}

	private bool ReindexFromPrevious(string previousDirectory)
	{
		try
		{
			_writer.DeleteAll();
			_reindexer.Reindex(_writer, previousDirectory, _stopping.Token);
			_reindexedFrom = Path.GetFileName(previousDirectory);
			Commit();
			_searchers.MaybeRefreshBlocking();
			Publish();
		}
		catch (OperationCanceledException) when (_stopping.IsCancellationRequested)
		{
			_logger.LogInformation("Reindexing {IndexName} was cancelled.", Name);
			return false;
		}
		catch (Exception exception)
		{
			_logger.LogError(exception, "Failed to reindex {IndexName} from {PreviousDirectory}.", Name, previousDirectory);
			throw;
		}

		DeleteDirectory(previousDirectory);
		return true;
	}

	private async Task RunAsync()
	{
		if (_previousDirectory is not null && !ReindexFromPrevious(_previousDirectory))
			return;

		var reader = _operations.Reader;
		var batch = new List<IndexOperation<TEntity>>(_options.MaxBatchSize);
		while (true)
		{
			while (batch.Count < _options.MaxBatchSize && reader.TryRead(out var operation))
				batch.Add(operation);

			if (batch.Count > 0)
			{
				ProcessBatch(batch);
				batch.Clear();
				continue;
			}

			if (!await WaitForOperations(reader)) break;
		}

		if (_hasUnpublishedCommit) Publish();
	}

	private async Task<bool> WaitForOperations(ChannelReader<IndexOperation<TEntity>> reader)
	{
		if (!_hasUnpublishedCommit) return await reader.WaitToReadAsync();

		var delay = _lastPublishedAt + _options.PublishInterval - _timeProvider.GetUtcNow();
		if (delay <= TimeSpan.Zero)
		{
			Publish();
			return await reader.WaitToReadAsync();
		}

		using var timeout = new CancellationTokenSource(delay, _timeProvider);
		try
		{
			return await reader.WaitToReadAsync(timeout.Token);
		}
		catch (OperationCanceledException) when (timeout.IsCancellationRequested)
		{
			Publish();
			return true;
		}
	}

	private void ProcessBatch(IReadOnlyList<IndexOperation<TEntity>> operations)
	{
		var batch = new IndexBatch<TEntity>(_schema, _writer, _searchers);
		var results = new (long Affected, Exception? Error)[operations.Count];
		for (var i = 0; i < operations.Count; i++)
		{
			try
			{
				results[i] = (operations[i].Apply(batch), null);
			}
			catch (Exception exception)
			{
				results[i] = (0, exception);
			}
		}

		if (batch.HasChanges)
		{
			try
			{
				Commit();
				_searchers.MaybeRefreshBlocking();
				_hasUnpublishedCommit = true;
				PublishIfDue();
			}
			catch (Exception exception)
			{
				_logger.LogError(exception, "Failed to commit index {IndexName}.", Name);
				foreach (var operation in operations)
					operation.Fail(exception);
				return;
			}
		}

		for (var i = 0; i < operations.Count; i++)
		{
			if (results[i].Error is { } error)
				operations[i].Fail(error);
			else
				operations[i].Complete(results[i].Affected);
		}
	}

	private void Commit()
	{
		var data = new Dictionary<string, string>
		{
			[IndexCommitData.SchemaVersion] = _schema.Version.ToString(CultureInfo.InvariantCulture),
			[IndexCommitData.CommittedAt] = _timeProvider.GetUtcNow().ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture)
		};
		if (_reindexedFrom is not null)
			data[IndexCommitData.ReindexedFrom] = _reindexedFrom;
		_writer.SetCommitData(data);
		_writer.Commit();
	}

	private static string? ReadReindexedFrom(Directory directory)
	{
		if (!DirectoryReader.IndexExists(directory))
			return null;

		using var reader = DirectoryReader.Open(directory);
		return reader.IndexCommit.UserData.TryGetValue(IndexCommitData.ReindexedFrom, out var value) ? value : null;
	}

	private void PublishIfDue()
	{
		if (_hasUnpublishedCommit && _timeProvider.GetUtcNow() - _lastPublishedAt >= _options.PublishInterval)
			Publish();
	}

	private void Publish()
	{
		try
		{
			_replicator.Publish(new IndexRevision(_writer));
			_hasUnpublishedCommit = false;
			_lastPublishedAt = _timeProvider.GetUtcNow();
		}
		catch (Exception exception)
		{
			_logger.LogError(exception, "Failed to publish a revision of index {IndexName}.", Name);
		}
	}
}
