using Application.Common.Interfaces.Settings;
using Application.Common.NamedObject;
using FluentValidation;
using Locan.Core.Interfaces;
using Main.Entities;
using Main.Entities.MarketSources.Settings.MarketSource;
using Main.Entities.Suppliers.Settings.MarketSource;

namespace Main.Modules.MarketSources.Application.NamedObjects.MarketSource.TruckDrive;

public class TruckDriveCompetitorSettingDefinition(
	ISettingsService settingsService,
	IValidator<TruckDriveCompetitorSettingInputData> inputValidator,
	IValidator<TruckDriveCompetitorSettingData> dataValidator)
	: SettingDefinitionBase<
		TruckDriveCompetitorSetting,
		TruckDriveCompetitorSettingData,
		TruckDriveCompetitorSettingInputData,
		TruckDriveCompetitorSettingOutputData>(
		settingsService,
		inputValidator,
		dataValidator)
{
	public override string SystemName => TruckDriveCompetitorSetting.SettingName;

	public override ILocalizableMessage NameLocalizationMessage
		=> CompetitorTruckDriveSettingNameMessage.Instance;

	public override ILocalizableMessage DescriptionLocalizationMessage
		=> CompetitorTruckDriveSettingDescriptionMessage.Instance;

	protected override TruckDriveCompetitorSettingData Map(
		TruckDriveCompetitorSettingInputData input,
		TruckDriveCompetitorSettingData current)
		=> new()
		{
			IsEnabled = input.IsEnabled,
			BaseUrl = SettingValues.Patch(input.BaseUrl, current.BaseUrl, SettingValues.Url)
		};

	protected override TruckDriveCompetitorSettingOutputData ToOutput(TruckDriveCompetitorSettingData data)
		=> new()
		{
			IsEnabled = data.IsEnabled,
			BaseUrl = data.BaseUrl
		};

	protected override TruckDriveCompetitorSetting CreateSetting(TruckDriveCompetitorSettingData data) => new(data);
}
