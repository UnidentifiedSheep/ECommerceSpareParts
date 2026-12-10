namespace Search.Index.Fields;

public abstract class IndexField<TEntity, TSelf> : IndexField<TEntity> where TSelf : IndexField<TEntity, TSelf>
{
	private protected IndexField(string name) : base(name)
	{
	}

	private protected virtual bool CanBeSortable => true;

	public TSelf TrackExistence()
	{
		TracksExistence = true;
		return (TSelf)this;
	}

	public TSelf Sortable()
	{
		if (!CanBeSortable)
			throw new InvalidOperationException($"Index field '{Name}' cannot be sortable.");
		IsSortable = true;
		return (TSelf)this;
	}
}
