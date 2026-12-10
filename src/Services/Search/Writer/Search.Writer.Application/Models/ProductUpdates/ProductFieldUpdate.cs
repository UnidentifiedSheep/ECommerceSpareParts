using Search.Entities;

namespace Search.Writer.Application.Models.ProductUpdates;

public abstract record ProductFieldUpdate
{
	public required int ProductId { get; init; }

	public required DateTime UpdatedAt { get; init; }

	public abstract DateTime? GetUpdatedAt(Product product);

	public abstract Product ApplyTo(Product product);
}
