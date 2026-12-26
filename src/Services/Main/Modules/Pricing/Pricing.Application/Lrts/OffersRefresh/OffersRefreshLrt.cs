using Application.Common.Interfaces.Persistence;
using Application.Common.LRT;
using Locan.Core.Interfaces;
using MediatR;
using Microsoft.Extensions.Logging;
using Pricing.Application.Commands.Pricing;
using Pricing.Entities;

namespace Pricing.Application.Lrts.OffersRefresh;

public class OffersRefreshLrt(
	IApplicationTransactionFactory transactionService,
	ILogger<OffersRefreshLrt> logger)
	: LrtBase<OffersRefreshState, OffersRefreshState>(
		transactionService,
		logger)
{
	public const string QuotaName = "offers-refresh";

	public static string LrtName => nameof(OffersRefreshLrt);

	public override string SystemName => LrtName;

	public override string? QuotaSystemName => QuotaName;

	public override ILocalizableMessage NameLocalizationMessage => LrtOffersRefreshNameMessage.Instance;

	public override ILocalizableMessage DescriptionLocalizationMessage
		=> LrtOffersRefreshDescriptionMessage.Instance;

	public override bool IsUserLaunchable => false;

	protected override async Task DoWork(OffersRefreshState inputState)
		=> await ExecuteInScopeAsync(
			(context, ct) => context.GetRequiredService<ISender>()
				.Send(
					new RefreshOffersCommand(inputState.ProductId, inputState.StorageCode),
					ct),
			CancellationToken);
}
