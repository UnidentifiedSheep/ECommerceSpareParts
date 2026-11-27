using System.Linq.Expressions;
using Domain;
using Domain.Interfaces;
using Main.Entities.Product.Product.ValueObjects;

namespace Main.Entities.Product.Product;

public class ProductMerge : Entity<ProductMerge, int>, ILinqEntity<ProductMerge, int>
{
	private ProductMerge()
	{
	}

	public int Id { get; private set; }

	public int SourceId { get; private set; }

	public string SourceNormalizedSku { get; private set; } = null!;

	public int SourceProducerId { get; private set; }

	public int TargetId { get; private set; }

	public Guid JobId { get; private set; }

	public Guid? CreatedBy { get; private set; }

	public DateTime CreatedAt { get; private set; }

	public Product Target { get; private set; } = null!;

	public static Expression<Func<ProductMerge, int>> GetKeySelector() => x => x.Id;

	public static Expression<Func<ProductMerge, bool>> GetEqualityExpression(int key) => x => x.Id == key;

	public static ProductMerge Create(
		int sourceId,
		Sku sourceSku,
		int sourceProducerId,
		int targetId,
		Guid jobId,
		Guid? createdBy)
	{
		ArgumentNullException.ThrowIfNull(sourceSku);
		if (sourceId == targetId)
			throw new ArgumentException("Product cannot be merged into itself.", nameof(targetId));
		if (jobId == Guid.Empty)
			throw new ArgumentException("Job id cannot be empty.", nameof(jobId));
		if (createdBy == Guid.Empty)
			throw new ArgumentException("Created by cannot be empty.", nameof(createdBy));

		return new ProductMerge
		{
			SourceId = sourceId,
			SourceNormalizedSku = sourceSku.NormalizedValue,
			SourceProducerId = sourceProducerId,
			TargetId = targetId,
			JobId = jobId,
			CreatedBy = createdBy,
			CreatedAt = DateTime.UtcNow
		};
	}

	public override int GetId() => Id;
}
