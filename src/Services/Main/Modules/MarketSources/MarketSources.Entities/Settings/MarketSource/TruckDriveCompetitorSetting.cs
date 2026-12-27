using System.Text.Json.Serialization;
using Domain.CommonEntities;
using Domain.Interfaces;

namespace Main.Entities.Suppliers.Settings.MarketSource;

public class TruckDriveCompetitorSetting
	: Setting<TruckDriveCompetitorSettingData>, ISetting<TruckDriveCompetitorSetting>
{
	public TruckDriveCompetitorSetting(string json) : base(SettingName, json)
	{
	}

	public TruckDriveCompetitorSetting(TruckDriveCompetitorSettingData data) : base(SettingName, data)
	{
	}

	public static string SettingName => "TruckDriveCompetitorSetting";

	public static TruckDriveCompetitorSetting Default => new(new TruckDriveCompetitorSettingData());
}

public record TruckDriveCompetitorSettingData
{
	[JsonPropertyName("isEnabled")]
	public bool IsEnabled { get; init; }

	[JsonPropertyName("baseUrl")]
	public string? BaseUrl { get; init; } = "https://truckdrive.ru";
}
