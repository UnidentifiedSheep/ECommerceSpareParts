using System.Text.Json.Serialization;

namespace Integrations.TruckDrive.Models;

public record TruckDriveStoreDescription
{
	[JsonPropertyName("id")]
	public string? Id { get; init; }

	[JsonPropertyName("description")]
	public string? Description { get; init; }

	[JsonPropertyName("deliveryProbability")]
	public int? DeliveryProbability { get; init; }

	[JsonPropertyName("hasReturn")]
	public bool? HasReturn { get; init; }

	[JsonPropertyName("returnDaysCount")]
	public int? ReturnDaysCount { get; init; }

	[JsonPropertyName("hideDeliveryDates")]
	public bool? HideDeliveryDates { get; init; }
}
