namespace Search.Index.Selectors;

internal delegate bool ValueGetter<in TEntity, TValue>(TEntity entity, out TValue value);
