using Application.Common;
using Application.Common.Interfaces.Lrt;
using Application.Common.Interfaces.Persistence;
using Application.Common.LRT;
using Locan.Core.Interfaces;
using Main.Entities.Product;
using Main.Modules.Product.Application.Lrts.ProductImageStorageSync;
using Microsoft.Extensions.Logging;

namespace Main.Modules.Product.Application.Lrts.ProductImageImport;

public class ProductImageImportWorkflowLrt(
	IApplicationTransactionFactory transactionService,
	ILogger<ProductImageImportWorkflowLrt> logger)
	: MultiStepLrtBase<ProductImageImportInputState, NoneInputState>(transactionService, logger)
{
	public const string Name = nameof(ProductImageImportWorkflowLrt);

	public override string SystemName => Name;

	public override ILocalizableMessage NameLocalizationMessage => LrtProductImageImportWorkflowNameMessage.Instance;

	public override ILocalizableMessage DescriptionLocalizationMessage
		=> LrtProductImageImportWorkflowDescriptionMessage.Instance;

	protected override void ConfigureSteps(IMultiStepJobBuilder builder)
	{
		var importStep = builder.AddStep(
			ProductImageImportLrt.Name,
			context => context.GetParentInput<ProductImageImportInputState>());

		var syncStep = builder.AddStep(
			ProductImageStorageSyncLrt.Name,
			new ProductImageStorageSyncInputState
			{
				OverwriteExisting = false,
				DeleteMissing = false
			});

		builder.AddDependency(syncStep, importStep);
	}
}
