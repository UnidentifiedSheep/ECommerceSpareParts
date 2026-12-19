using Application.Common.Attributes;
using Application.Common.Interfaces.Persistence;
using FluentAssertions;
using Main.Entities.Sale.Sale;
using Main.Modules.Sale.Abstractions.Interfaces;
using Main.Modules.Sale.Abstractions.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tests.TestContainers.Combined;
using Tests.TestContexts;
using Tests.TestContexts.Storage;

namespace Tests.HandlersTests.Sales;

public class SaleIssuerTests : IntegrationTest
{
	public SaleIssuerTests(CombinedContainerFixture fixture) : base(fixture)
	{
		RegisterBasicContext<StorageContentTestContext>();
		RegisterBasicContext<UsersTestContext>();
	}

	[Fact]
	public async Task Issue_CreatesCompletedSaleWithContentIdsInLineOrder()
	{
		var buyer = GetContext<UsersTestContext>().Users.First();
		var contents = GetContext<StorageContentTestContext>()
			.StorageContents
			.Where(x => x.Count > 0)
			.GroupBy(x => (x.ProductId, x.StorageCode))
			.Select(group => group.First())
			.GroupBy(x => x.StorageCode)
			.First(group => group.Count() >= 2)
			.Take(2)
			.ToArray();
		var request = new IssueSaleRequest(
			buyer.Id,
			buyer.Id,
			contents[0].CurrencyId,
			contents[0].StorageCode,
			DateTime.UtcNow,
			[
				new NewSaleContentDto { ProductId = contents[1].ProductId, Count = 1, OriginalPrice = 100m, DiscountedPrice = 90m },
				new NewSaleContentDto { ProductId = contents[0].ProductId, Count = 1, OriginalPrice = 50m, DiscountedPrice = 50m }
			],
			null,
			null,
			true);

		var issued = await IssueAsync(request);

		issued.SaleContentIds.Should().HaveCount(2);
		var sale = await Context.Set<Sale>()
			.AsNoTracking()
			.Include(x => x.Contents)
			.SingleAsync(x => x.Id == issued.SaleId, CancellationToken);
		sale.UserId.Should().Be(buyer.Id);
		sale.StorageCode.Should().Be(contents[0].StorageCode);
		var first = sale.Contents.Single(x => x.Id == issued.SaleContentIds[0]);
		first.ProductId.Should().Be(contents[1].ProductId);
		first.OriginalPrice.Should().Be(100m);
		first.DiscountedPrice.Should().Be(90m);
		sale.Contents.Single(x => x.Id == issued.SaleContentIds[1]).ProductId.Should().Be(contents[0].ProductId);
	}

	private Task<IssuedSale> IssueAsync(IssueSaleRequest request)
		=> Scope.ServiceProvider.GetRequiredService<IApplicationTransaction>()
			.WithSettings(new TransactionalAttribute())
			.ExecuteAsync(
				(context, cancellationToken) => context.GetRequiredService<ISaleIssuer>()
					.IssueAsync(request, cancellationToken),
				CancellationToken);
}
