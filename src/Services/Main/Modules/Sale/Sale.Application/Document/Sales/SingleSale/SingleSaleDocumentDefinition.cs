using Application.Common.Extensions;
using Application.Common.Interfaces;
using Application.Common.Interfaces.Repositories;
using Enums;
using Locan.Core.Interfaces;
using Locan.Core.Interfaces.Localizers;
using Main.Application.Document.Document;
using Main.Application.Document.Interfaces.Document;
using Main.Entities.Sale;
using Main.Entities.Sale.Enums;
using Main.Entities.Sale.Exceptions;
using Main.Modules.Currency.Abstractions.Models;
using Main.Modules.Identity.Abstractions.Models;
using Main.Modules.Organization.Abstractions;
using Main.Modules.Organization.Abstractions.Models;
using Main.Modules.Product.Abstractions;
using Main.Modules.Product.Abstractions.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using S3.Core.Interfaces;
using S3.Core.Options;

namespace Main.Modules.Sale.Application.Document.Sales.SingleSale;

public class SingleSaleDocumentDefinition(
	IDocumentTemplateResolver templateResolver,
	IS3Service s3Service,
	IReadRepository<Entities.Sale.Sale.Sale, Guid> repository,
	IDisplay<Guid, UserDisplayInfo> userDisplay,
	IDisplay<int, CurrencyDisplayInfo> currencyDisplay,
	IDisplay<Guid, OrganizationDisplayInfo> organizationDisplay,
	IDisplay<int, ProductDisplayInfo> productDisplay,
	ILocalizer localizer,
	IOptions<S3BucketsOptions> options
) : DocumentDefinitionBase<
	SingleSaleDocumentRequest,
	SingleSaleDocumentSchema>(
	templateResolver,
	s3Service,
	options)
{
	private static readonly DocumentTypePair[] SupportedTypes =
	[
		new(DocumentType.Excel, DocumentType.Excel)
	];

	public override string SystemName => "SingleSale";
	public override string DocumentGroup => "Sales";
	public override IReadOnlyCollection<PermissionCodes> RequiredPermissions => [PermissionCodes.SALES_GET];
	public override ILocalizableMessage NameLocalizationMessage => SaleDocumentSingleNameMessage.Instance;
	public override ILocalizableMessage DescriptionLocalizationMessage => SaleDocumentSingleDescriptionMessage.Instance;
	protected override DocumentTypePair[] SupportedTypePairs => SupportedTypes;

	protected override async Task<SingleSaleDocumentSchema> GetSchemaDataAsync(
		SingleSaleDocumentRequest request,
		CancellationToken token)
	{
		var saleId = request.SaleId;
		var culture = DocumentCulture.GetRequired(request.Culture);
		var draft = localizer.Get(SaleStateDraftMessage.Instance, culture);
		var completed = localizer.Get(SaleStateCompletedMessage.Instance, culture);
		var deleted = localizer.Get(SaleStateDeletedMessage.Instance, culture);
		var unknown = localizer.Get(SaleStateUnknownMessage.Instance, culture);

		var sale = await repository
				.Query
				.AsNoTracking()
				.Include(x => x.Contents)
				.AsSplitQuery()
				.FirstOrDefaultAsync(x => x.Id == saleId, token)
			?? throw new SaleNotFoundException(saleId);

		var buyer = await userDisplay.GetAsync(sale.UserId, token);
		var currency = await currencyDisplay.GetAsync(sale.CurrencyId, token);
		var organization = await organizationDisplay.GetAsync(sale.OrganizationId, token);
		var products = await productDisplay.GetAsync(
			sale.Contents.Select(content => content.ProductId).Distinct().ToArray(),
			token);

		return new SingleSaleDocumentSchema
		{
			Id = sale.Id,
			BuyerName = buyer?.FullName ?? "—",
			Comment = sale.Comment,
			CurrencyCode = currency?.Code!,
			CurrencySign = currency?.Sign!,
			OrganizationName = organization?.Name!,
			SaleDatetime = sale.SaleDatetime,
			State = sale.State == SaleState.Draft ? draft :
				sale.State == SaleState.Completed ? completed :
				sale.State == SaleState.Deleted ? deleted : unknown,
			StorageCode = sale.StorageCode,
			Items = sale.Contents
				.Select(content => new SingleSaleDocumentItemSchema
				{
					Comment = content.Comment,
					Count = content.Count,
					OriginalPrice = content.OriginalPrice,
					DiscountedPrice = content.DiscountedPrice,
					ProductId = content.ProductId,
					ProductName = products.GetValueOrDefault(content.ProductId)?.Name!,
					Sku = products.GetValueOrDefault(content.ProductId)?.Sku!,
					TotalSum = content.TotalSum
				})
				.ToList(),
			TransactionId = sale.TransactionId,
			TotalSum = sale.Contents.Sum(content => content.TotalSum)
		};
	}
}
