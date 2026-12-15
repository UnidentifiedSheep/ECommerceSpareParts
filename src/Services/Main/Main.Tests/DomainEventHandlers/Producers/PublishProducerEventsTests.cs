using Contracts.Producer;
using FluentAssertions;
using Main.Modules.Product.Application.Commands.ProducerAliases;
using Main.Modules.Product.Application.Commands.ProducerAliases.AddAlias;
using Main.Modules.Product.Application.Commands.Producers;
using Main.Modules.Product.Application.Commands.Producers.CreateProducer;
using Main.Modules.Product.Application.Dtos.Producer;
using Microsoft.Extensions.DependencyInjection;
using Tests.Stubs;
using Tests.TestContainers.Combined;

namespace Tests.DomainEventHandlers.Producers;

public class PublishProducerEventsTests(CombinedContainerFixture fixture) : IntegrationTest(fixture)
{
	private MessageBrokerStub Broker
		=> (MessageBrokerStub)Scope.ServiceProvider
			.GetRequiredService<PublishEndpointAccessor>()
			.Publisher;

	[Fact]
	public async Task CreateAndAliasChanges_PublishFullSnapshot()
	{
		var before = Broker.PublishedMessagesOfType<ProducerUpdatedEvent>().Count;

		var id = (await Mediator.Send(
				new CreateProducerCommand(new NewProducerDto { Name = "Bosch", Description = "Germany" }),
				CancellationToken))
			.ProducerId;
		await Mediator.Send(new AddAliasCommand(id, "BOSCH AG"), CancellationToken);
		await Mediator.Send(new AddAliasCommand(id, "Бош"), CancellationToken);
		await Mediator.Send(new DeleteAliasCommand(id, "BOSCH AG"), CancellationToken);

		var events = Broker.PublishedMessagesOfType<ProducerUpdatedEvent>().Skip(before).ToArray();
		events.Should().OnlyContain(@event => @event.Id == id && @event.Description == "Germany");
		events.Select(@event => @event.Aliases.ToArray())
			.Should()
			.BeEquivalentTo(
				new[] { Array.Empty<string>(), ["BOSCH AG"], ["BOSCH AG", "БОШ"], ["БОШ"] },
				options => options.WithStrictOrdering());
		events.Should().OnlyContain(@event => @event.UpdatedAt.Kind == DateTimeKind.Utc);
	}

	[Fact]
	public async Task Delete_PublishesDeletedEvent()
	{
		var id = (await Mediator.Send(
				new CreateProducerCommand(new NewProducerDto { Name = "Mann", Description = null }),
				CancellationToken))
			.ProducerId;
		var before = Broker.PublishedMessagesOfType<ProducerDeletedEvent>().Count;

		await Mediator.Send(new DeleteProducerCommand(id), CancellationToken);

		Broker.PublishedMessagesOfType<ProducerDeletedEvent>()
			.Skip(before)
			.Should()
			.ContainSingle()
			.Which.Id.Should()
			.Be(id);
	}
}
