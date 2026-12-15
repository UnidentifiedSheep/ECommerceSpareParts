using Application.Common;
using Application.Common.LRT;
using Contracts.Producer;
using FluentAssertions;
using Main.Modules.Product.Application.Commands.ProducerAliases.AddAlias;
using Main.Modules.Product.Application.Commands.Producers.CreateProducer;
using Main.Modules.Product.Application.Dtos.Producer;
using Main.Modules.Product.Application.Lrts;
using Microsoft.Extensions.DependencyInjection;
using Tests.Extensions;
using Tests.Stubs;
using Tests.TestContainers.Combined;

namespace Tests.LrtsTests;

public sealed class ProducerSynchronizationLrtTests(CombinedContainerFixture fixture)
	: LrtIntegrationTest<ProducerSynchronizationLrt, NoneInputState, SynchronizationState<int>>(fixture)
{
	private MessageBrokerStub Broker
		=> (MessageBrokerStub)Scope.ServiceProvider
			.GetRequiredService<PublishEndpointAccessor>()
			.Publisher;

	[Fact]
	public async Task PublishesSnapshotPerProducer()
	{
		var bosch = (await Mediator.Send(
				new CreateProducerCommand(new NewProducerDto { Name = "Bosch", Description = "Germany" }),
				CancellationToken))
			.ProducerId;
		await Mediator.Send(new AddAliasCommand(bosch, "BOSCH AG"), CancellationToken);
		var mann = (await Mediator.Send(
				new CreateProducerCommand(new NewProducerDto { Name = "Mann", Description = null }),
				CancellationToken))
			.ProducerId;
		var before = Broker.PublishedMessagesOfType<ProducerUpdatedEvent>().Count;

		var execution = await ExecuteLrt(new NoneInputState());

		execution.ShouldSucceed();
		Broker.PublishedMessagesOfType<ProducerUpdatedEvent>()
			.Skip(before)
			.Select(@event => (@event.Id, @event.Name, @event.Description, string.Join(",", @event.Aliases)))
			.Should()
			.BeEquivalentTo([(bosch, "BOSCH", "Germany", "BOSCH AG"), (mann, "MANN", (string?)null, "")]);
	}
}
