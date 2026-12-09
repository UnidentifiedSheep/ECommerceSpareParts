using FluentAssertions;
using Main.Modules.Cart.Persistence.ProductMerging;
using Tests.TestContainers.Combined;
using Tests.TestContexts;
using CartEntity = Main.Entities.Cart.Cart.Cart;

namespace Tests.ProductMergeTests.Participants;

public sealed class CartProductMergeParticipantTests : ProductMergeParticipantTestsBase<CartProductMergeParticipant>
{
	public CartProductMergeParticipantTests(CombinedContainerFixture fixture) : base(fixture)
		=> RegisterBasicContext<UsersTestContext>();

	[Fact]
	public async Task SumsCountsForSameUser_AndMovesOthers()
	{
		var users = GetContext<UsersTestContext>();
		var (both, sourceOnly) = (users.User.Id, users.OtherUser.Id);
		await AddAsync(
			CartEntity.Create(both, SourceId, 2),
			CartEntity.Create(both, TargetId, 1),
			CartEntity.Create(sourceOnly, SourceId, 4));

		(await CountAsync()).Should().Be(2);
		await MergeAsync();

		(await LoadAsync<CartEntity>())
			.Where(x => x.ProductId == SourceId || x.ProductId == TargetId)
			.Select(x => (x.UserId, x.ProductId, x.Count))
			.Should()
			.BeEquivalentTo([(both, TargetId, 3), (sourceOnly, TargetId, 4)]);
	}
}
