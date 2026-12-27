using System.Text.Json.Serialization;
using MarketSources.Models;
using Main.Entities.Logistics.Enums;

namespace Main.Modules.Logistics.Application.Dtos;

public record DeliveryScheduleDto
{
	[JsonPropertyName("supplier")]
	public required MarketSourceKey Supplier { get; init; }

	[JsonPropertyName("storageCode")]
	public required string StorageCode { get; init; }

	[JsonPropertyName("days")]
	public required DeliveryDays Days { get; init; }

	[JsonPropertyName("arrivalTime")]
	public required TimeOnly ArrivalTime { get; init; }

	[JsonPropertyName("exceptions")]
	public required IReadOnlyList<DateOnly> Exceptions { get; init; }
}
