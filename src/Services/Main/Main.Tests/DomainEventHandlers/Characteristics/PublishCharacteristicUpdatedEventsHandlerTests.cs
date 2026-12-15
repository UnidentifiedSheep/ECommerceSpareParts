using Contracts.Characteristics;
using FluentAssertions;
using Main.Modules.Product.Application.Commands.Characteristics.DeleteCharacteristic;
using Main.Modules.Product.Application.Commands.Characteristics.UpsertCharacteristic;
using Microsoft.Extensions.DependencyInjection;
using Tests.Stubs;
using Tests.TestContainers.Combined;

namespace Tests.DomainEventHandlers.Characteristics;

public class PublishCharacteristicUpdatedEventsHandlerTests(CombinedContainerFixture fixture) : IntegrationTest(fixture)
{
	private MessageBrokerStub Broker
		=> (MessageBrokerStub)Scope.ServiceProvider
			.GetRequiredService<PublishEndpointAccessor>()
			.Publisher;

	[Fact]
	public async Task CreateAndRename_PublishCurrentName()
	{
		var before = Broker.PublishedMessagesOfType<CharacteristicUpdatedEvent>().Count;

		var created = await Mediator.Send(new UpsertCharacteristicCommand(null, "Thread"), CancellationToken);
		var id = created.Characteristic.Id;
		await Mediator.Send(new UpsertCharacteristicCommand(id, "Thread size"), CancellationToken);

		var events = Broker.PublishedMessagesOfType<CharacteristicUpdatedEvent>().Skip(before).ToArray();
		events.Select(@event => (@event.Id, @event.Name, @event.NormalizedName))
			.Should()
			.Equal((id, "Thread", "thread"), (id, "Thread size", "thread-size"));
		events.Should().OnlyContain(@event => @event.UpdatedAt.Kind == DateTimeKind.Utc);
		events.Select(@event => @event.UpdatedAt).Should().BeInAscendingOrder();
	}

	[Fact]
	public async Task Delete_PublishesDeletedEvent()
	{
		var created = await Mediator.Send(new UpsertCharacteristicCommand(null, "Thread"), CancellationToken);
		var before = Broker.PublishedMessagesOfType<CharacteristicDeletedEvent>().Count;

		await Mediator.Send(new DeleteCharacteristicCommand(created.Characteristic.Id), CancellationToken);

		Broker.PublishedMessagesOfType<CharacteristicDeletedEvent>()
			.Skip(before)
			.Should()
			.ContainSingle()
			.Which.Id.Should()
			.Be(created.Characteristic.Id);
	}
}
