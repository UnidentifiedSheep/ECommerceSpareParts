# Search Service

Search provides product, catalogue candidate and producer discovery on top of embedded Lucene.NET indexes. Main remains
the source of truth for catalog data; Search only keeps a projection that can always be rebuilt.

## What It Does

- searches products and catalogue candidates by SKU and name (exact, prefix, substring and fuzzy modes);
- applies name matching to the whole value for exact, prefix and substring modes; fuzzy name matching requires every
  query token to match;
- filters products by producer, product group, weight, dimensions and characteristics;
- filters catalogue candidates by producer and mapping status;
- supports pagination, configured sorting and optional match highlights;
- searches producers by primary name and aliases;
- applies Main integration events (products, characteristics, dimensions, weight, stocks, producers, candidates).

## Architecture

```mermaid
flowchart LR
    Main[Main] -->|integration events| RabbitMQ
    RabbitMQ --> Writer[search-writer<br/>1 instance]
    Writer --> WriterIndex[(writer volume<br/>Lucene indexes)]
    Reader1[search-api<br/>reader] -->|poll + download revisions| Writer
    ReaderN[search-api<br/>reader N] -->|poll + download revisions| Writer
    Reader1 --> ReaderIndex1[(reader volume)]
    ReaderN --> ReaderIndexN[(reader volume)]
    Gateway --> Reader1
    Gateway --> ReaderN
```

| Part | Projects | Responsibility |
| --- | --- | --- |
| Shared | `Search.Entities`, `Search.Enums`, `Search.Abstractions`, `Search.Index` | Entities, options, index schemas and analyzers shared by both sides. |
| Writer | `Search.Writer.Application`, `Search.Writer.Persistence`, `Search.Writer.Host` | Consumes events, merges updates, owns the only `IndexWriter`, publishes revisions. |
| Reader | `Search.Reader.Application`, `Search.Reader.Persistence`, `Search.Reader.Api` | Replicates indexes from the writer and serves the GraphQL API. Stateless apart from its local copy. |

### Writer

- Exactly one instance. Lucene allows a single `IndexWriter` per index directory, so the service must be updated with
  `stop-first`.
- All writes for an index go through one queue. A background loop takes everything queued, applies the operations in
  order, commits once per batch and only then completes the consumers. RabbitMQ messages are acknowledged after the
  data is on disk.
- Partial updates are merged in C# (`ProductMerger`): every product section keeps its own timestamp, so events that
  arrive out of order cannot overwrite newer data; stocks keep per-storage versions on top of snapshots.
- After a commit the revision is published to a `LocalReplicator`, at most once per `PublishInterval`.
- `/replicate/{index}/{action}` exposes revisions to readers. It is protected by the internal `X-Internal-Token`
  header and must never be routed through the gateway.

### Reader

- Every reader keeps its own copy of the indexes in its volume and pulls new revisions from the writer every
  `PollInterval`. Only files the reader does not have yet are downloaded; `segments_N` is written last, so a reader
  never sees a half-copied index.
- After a restart a reader serves its local copy immediately and catches up in the background.
- `/health` reports `Unhealthy` until every index has been replicated at least once.
- If the writer is unavailable, readers keep answering from the last revision they have.

### Indexes

| Index | Schema | Contents |
| --- | --- | --- |
| `products-v{N}` | `ProductIndexSchema` | Products, characteristics, dimensions, weight, stocks per storage. Only `Ready` products are searchable. |
| `catalogue-candidates-v{N}` | `CatalogueCandidateIndexSchema` | Supplier catalogue candidates. |
| `producers-v{N}` | `ProducerIndexSchema` | Producers with aliases (n-gram name search, sortable name for the empty query), updated by `ProducerUpdatedEvent` snapshots and removed by `ProducerDeletedEvent`. |
| `characteristics-v{N}` | `CharacteristicIndexSchema` | Characteristic names for catalogue facets (`characteristicId` → `name`), updated by `CharacteristicUpdatedEvent` and removed by `CharacteristicDeletedEvent`. |

Field names, analyzers and Lucene field types live only in `Search.Index`; both writer and reader use the same schema
classes. Each document also stores its full entity as JSON in `_source`.

## Configuration

```json
{
  "SearchWriter": {
    "IndexPath": "/app/data/indexes",
    "QueueCapacity": 10000,
    "MaxBatchSize": 500,
    "PublishInterval": "00:00:01",
    "ReindexFromPreviousVersion": true
  },
  "SearchReader": {
    "IndexPath": "/app/data/indexes",
    "WriterUrl": "http://search-writer:8080",
    "PollInterval": "00:00:02"
  },
  "DeletedProductsCleanup": {
    "RetentionDays": 7
  }
}
```

## Operations

### Full resynchronisation

Search never triggers a resync on its own. To rebuild the indexes (first deployment, lost writer volume, schema version
change) run the synchronisation LRTs in Main for products, producers, characteristics and catalogue candidates. Updates are idempotent,
so a resync can be repeated at any time.

### Changing an index schema

Bump `Version` of the schema in `Search.Index` when a field, analyzer or mapping changes. The writer then creates a new
`{name}-v{N+1}` index.

If the previous version `{name}-v{N}` is still on the writer volume and `SearchWriter:ReindexFromPreviousVersion` is
`true` (default), the writer rebuilds the new index from the `_source` of every live document of the previous version
before it processes any queued update. No resync from Main is needed. Updates that arrive meanwhile wait in the queue and
are applied afterwards. The first revision is published only when the rebuild is done, so readers switch to the new
version with a full index. The previous version is deleted after a successful rebuild; if the writer stops or fails
midway, the next start rebuilds again from scratch. Documents whose `_source` cannot be read are skipped with a warning.

Disable the option when the new schema needs data that is not in `_source`; the writer then starts with an empty index
and the resync above is required. Without a previous version (first deployment, lost volume) the resync is required too.

On start the writer and every reader delete older `{name}-v{M}` directories of the same index from their volume (except
the one the writer rebuilds from), readers also delete the matching `.sessions` directories. Rolling back to a lower
schema version therefore starts from an empty index and needs a resync.

### Deleted products

`RemoveDeletedProductsLrt` (writer) removes documents marked as deleted longer than `RetentionDays` ago.

## API

The public API is GraphQL only (`search` for the catalogue and `search` for producers), composed into the gateway
schema. Catalogue search accepts `includeHighlights` (default: `false`). When enabled for a non-empty text query, items
include highlights for `sku` and `name`/`names`. Matched text is delimited with `[[[` and `]]]` markers so clients can
render it without treating search data as HTML.

## Current Scope

Dedicated suggestions, transliteration, and supplier-producer names awaiting confirmation are not yet included. See
[TODO.md](TODO.md).
