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

internal sealed class HistoryTestParentHistory
{
	public Diff<string?>? Name { get; set; }
	public Diff<HistoryTestStatus?>? Status { get; set; }
}

internal sealed class HistoryTestChildHistory
{
	public Diff<int?>? Value { get; set; }
}

internal sealed class HistoryTestParentHistoryConfiguration
	: IEntityHistoryConfiguration<HistoryTestParent, HistoryTestParentHistory>
{
	public void Configure(EntityHistoryBuilder<HistoryTestParent, HistoryTestParentHistory> builder)
		=> builder
			.Track(h => h.Name, e => e.Name)
			.Track(h => h.Status, e => e.Status);
}

internal sealed class HistoryTestChildHistoryConfiguration
	: IEntityHistoryConfiguration<HistoryTestChild, HistoryTestChildHistory>
{
	public void Configure(EntityHistoryBuilder<HistoryTestChild, HistoryTestChildHistory> builder)
		=> builder
			.BelongsTo<HistoryTestParent>(x => x.ParentId)
			.Track(h => h.Value, e => e.Value);
}
