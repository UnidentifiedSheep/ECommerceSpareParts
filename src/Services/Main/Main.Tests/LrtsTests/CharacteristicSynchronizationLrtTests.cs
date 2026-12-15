using Application.Common;
using Application.Common.LRT;
using Contracts.Characteristics;
using FluentAssertions;
using Main.Modules.Product.Application.Lrts;
using Microsoft.Extensions.DependencyInjection;
using Tests.DataBuilders;
using Tests.Extensions;
using Tests.Stubs;
using Tests.TestContainers.Combined;

namespace Tests.LrtsTests;

public sealed class CharacteristicSynchronizationLrtTests(CombinedContainerFixture fixture)
	: LrtIntegrationTest<CharacteristicSynchronizationLrt, NoneInputState, SynchronizationState<int>>(fixture)
{
	private MessageBrokerStub Broker
		=> (MessageBrokerStub)Scope.ServiceProvider
			.GetRequiredService<PublishEndpointAccessor>()
			.Publisher;

	[Fact]
	public async Task PublishesOneEventPerCharacteristic()
	{
		var first = await new CharacteristicBuilder(Faker).WithName("Thread").BuildAndAddToDb(Context, CancellationToken);
		var second = await new CharacteristicBuilder(Faker).WithName("Material").BuildAndAddToDb(Context, CancellationToken);
		var before = Broker.PublishedMessagesOfType<CharacteristicUpdatedEvent>().Count;

		var execution = await ExecuteLrt(new NoneInputState());

		execution.ShouldSucceed();
		execution.State.ProcessedCount.Should().Be(2);
		Broker.PublishedMessagesOfType<CharacteristicUpdatedEvent>()
			.Skip(before)
			.Select(@event => (@event.Id, @event.Name, @event.NormalizedName))
			.Should()
			.BeEquivalentTo([(first.Id, "Thread", "thread"), (second.Id, "Material", "material")]);
	}
}
