using FluentAssertions;
using Locan.Core.Interfaces;
using Main.Entities;
using Main.Entities.History;

namespace Tests.History;

public sealed class EntityChangeDataTests
{
	[Fact]
	public void Create_SerializesFieldsByDeclaredHistoryType()
	{
		var data = EntityChangeData.Create(new Sample { Status = SampleStatus.Confirmed, Count = 3 }, []);

		data.Fields.GetProperty("status").GetString().Should().Be(nameof(SampleStatus.Confirmed));
		data.Fields.GetProperty("count").GetInt32().Should().Be(3);
		data.Fields.TryGetProperty("comment", out _).Should().BeFalse();
		data.Reasons.Should().BeEmpty();
	}

	[Fact]
	public void Restore_ReturnsSameFieldsAndReasons()
	{
		ILocalizableMessage reason = SettingFieldMaxLengthMessage.Create("name", 4);
		var data = EntityChangeData.Create(new Sample { Count = 1 }, [reason]);

		var restored = EntityChangeData.Restore(data.Json);

		restored.Fields.GetProperty("count").GetInt32().Should().Be(1);
		restored.Reasons.Should().ContainSingle()
			.Which.Values.Should().BeEquivalentTo(reason.Values);
		restored.Reasons[0].MessageKey.Should().Be(reason.MessageKey);
	}

	private enum SampleStatus
	{
		Pending,
		Confirmed
	}

	private sealed class Sample
	{
		public SampleStatus? Status { get; init; }
		public int? Count { get; init; }
		public string? Comment { get; init; }
	}
}
