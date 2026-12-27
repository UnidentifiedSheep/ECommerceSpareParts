using Application.Common.Extensions;
using FluentValidation;
using Main.Entities.MarketSources.Settings.MarketSource;
using Main.Entities.Suppliers.Settings.MarketSource;

namespace Main.Modules.MarketSources.Application.NamedObjects.MarketSource.TruckDrive;

public class TruckDriveCompetitorSettingInputValidator : AbstractValidator<TruckDriveCompetitorSettingInputData>
{
	public TruckDriveCompetitorSettingInputValidator()
	{
		RuleLevelCascadeMode = CascadeMode.Stop;

		RuleFor(x => x.BaseUrl).HttpUrl();
	}
}

public class TruckDriveCompetitorSettingDataValidator : AbstractValidator<TruckDriveCompetitorSettingData>
{
	public TruckDriveCompetitorSettingDataValidator()
		=> When(x => x.IsEnabled, () => RuleFor(x => x.BaseUrl).Required());
}
