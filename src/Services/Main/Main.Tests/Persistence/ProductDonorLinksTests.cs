using FluentAssertions;
using Main.Entities.Product.Product;
using Main.Modules.Product.Application.Interfaces.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Tests.TestContainers.Combined;
using Tests.TestContexts;

namespace Tests.Persistence;

public sealed class ProductDonorLinksTests : IntegrationTest
{
	public ProductDonorLinksTests(CombinedContainerFixture fixture) : base(fixture)
		=> RegisterBasicContext<ProductTestContext>();

	private IReadOnlyList<Product> Products => GetContext<ProductTestContext>().Products;
	private IProductRepository Repository => Scope.ServiceProvider.GetRequiredService<IProductRepository>();

	[Fact]
	public async Task NoParents_ReturnsEmpty()
	{
		var (a, b) = (Products[0].Id, Products[1].Id);
		await AddContents((a, b, 1));

		var links = await Repository.GetDonorLinksAsync(a, CancellationToken);

		links.Should().BeEmpty();
	}

	[Fact]
	public async Task Chain_ReturnsAllAncestorLinks()
	{
		var (a, b, c, d) = (Products[0].Id, Products[1].Id, Products[2].Id, Products[3].Id);
		await AddContents((b, a, 2), (c, b, 3), (d, c, 4));

		var links = await GetLinks(a);

		links.Should().BeEquivalentTo([(a, b, 2), (b, c, 3), (c, d, 4)]);
	}

	[Fact]
	public async Task Diamond_ReturnsBothLinksToCommonAncestor()
	{
		var (a, b, c, d) = (Products[0].Id, Products[1].Id, Products[2].Id, Products[3].Id);
		await AddContents((b, a, 2), (c, a, 1), (d, b, 1), (d, c, 2));

		var links = await GetLinks(a);

		links.Should().BeEquivalentTo([(a, b, 2), (a, c, 1), (b, d, 1), (c, d, 2)]);
	}

	[Fact]
	public async Task CycleThroughStart_TerminatesAndReturnsEachLinkOnce()
	{
		var (a, b, c) = (Products[0].Id, Products[1].Id, Products[2].Id);
		await AddContents((b, a, 1), (c, b, 1), (a, c, 1));

		var links = await GetLinks(a);

		links.Should().BeEquivalentTo([(a, b, 1), (b, c, 1), (c, a, 1)]);
	}

	[Fact]
	public async Task CycleAboveStart_TerminatesAndReturnsEachLinkOnce()
	{
		var (a, b, c, d) = (Products[0].Id, Products[1].Id, Products[2].Id, Products[3].Id);
		await AddContents((b, a, 1), (c, b, 2), (b, c, 3), (d, c, 4));

		var links = await GetLinks(a);

		links.Should().BeEquivalentTo([(a, b, 1), (b, c, 2), (c, b, 3), (c, d, 4)]);
	}

	[Fact]
	public async Task IgnoresChildrenAndSiblingContents()
	{
		var (a, b, child, sibling, unrelated) =
			(Products[0].Id, Products[1].Id, Products[2].Id, Products[3].Id, Products[4].Id);
		await AddContents((b, a, 1), (a, child, 1), (b, sibling, 1), (unrelated, sibling, 1));

		var links = await GetLinks(a);

		links.Should().BeEquivalentTo([(a, b, 1)]);
	}

	[Fact]
	public async Task ZeroQuantityLink_IsReturned()
	{
		var (a, b, c) = (Products[0].Id, Products[1].Id, Products[2].Id);
		await AddContents((b, a, 0), (c, b, 1));

		var links = await GetLinks(a);

		links.Should().BeEquivalentTo([(a, b, 0), (b, c, 1)]);
	}

	private async Task<List<(int Child, int Parent, int Quantity)>> GetLinks(int productId)
		=> (await Repository.GetDonorLinksAsync(productId, CancellationToken))
			.Select(x => (x.ChildProductId, x.ParentProductId, x.Quantity))
			.ToList();

	private async Task AddContents(params (int Parent, int Child, int Quantity)[] contents)
	{
		await Context.Set<ProductContent>()
			.AddRangeAsync(
				contents.Select(x => ProductContent.Create(x.Parent, x.Child, x.Quantity)),
				CancellationToken);
		await Context.SaveChangesAsync(CancellationToken);
	}
}
