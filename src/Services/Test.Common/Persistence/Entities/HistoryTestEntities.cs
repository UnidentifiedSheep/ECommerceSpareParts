using Domain;
using Domain.CommonEntities.History;
using Persistence.History;
using Persistence.Interfaces;

namespace Tests.Persistence.Entities;

internal enum HistoryTestStatus
{
	Draft,
	Confirmed
}

internal sealed class HistoryTestParent : Entity<HistoryTestParent, int>
{
	private readonly List<HistoryTestChild> _children = [];

	private HistoryTestParent() { }

	public HistoryTestParent(string name) => Name = name;

	public int Id { get; private set; }
	public string Name { get; set; } = null!;
	public HistoryTestStatus Status { get; private set; }
	public string? Secret { get; set; }
	public IReadOnlyList<HistoryTestChild> Children => _children;

	public HistoryTestChild AddChild(int value)
	{
		var child = new HistoryTestChild(value);
		_children.Add(child);
		return child;
	}

	public void Confirm(EntityHistoryReason reason)
	{
		Status = HistoryTestStatus.Confirmed;
		AddHistoryReason(reason);
	}

	public void Touch(EntityHistoryReason reason) => AddHistoryReason(reason);

	public override int GetId() => Id;
}

internal sealed class HistoryTestChild : Entity<HistoryTestChild, int>
{
	private HistoryTestChild() { }

	public HistoryTestChild(int value) => Value = value;

	public int Id { get; private set; }
	public int ParentId { get; private set; }
	public int Value { get; set; }

	public override int GetId() => Id;
}

internal sealed class HistoryTestParentHistoryConfiguration : IEntityHistoryConfiguration<HistoryTestParent>
{
	public void Configure(EntityHistoryTypeBuilder<HistoryTestParent> builder)
		=> builder.Ignore(x => x.Secret);
}

internal sealed class HistoryTestChildHistoryConfiguration : IEntityHistoryConfiguration<HistoryTestChild>
{
	public void Configure(EntityHistoryTypeBuilder<HistoryTestChild> builder)
		=> builder.BelongsTo<HistoryTestParent>(x => x.ParentId);
}
