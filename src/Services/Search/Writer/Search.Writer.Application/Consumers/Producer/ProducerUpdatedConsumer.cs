using Contracts.Producer;
using MassTransit;
using Search.Writer.Application.Interfaces;

namespace Search.Writer.Application.Consumers.Producer;

public sealed class ProducerUpdatedConsumer(IIndexSynchronizer<Entities.Producer, int> synchronizer)
	: IConsumer<Batch<ProducerUpdatedEvent>>
{
	public Task Consume(ConsumeContext<Batch<ProducerUpdatedEvent>> context)
		=> synchronizer.Reindex(context.Message.Select(x => x.Message.Id), context.CancellationToken);
}

public sealed class ProducerUpdatedConsumerDefinition : ConsumerDefinition<ProducerUpdatedConsumer>
{
	protected override void ConfigureConsumer(
		IReceiveEndpointConfigurator endpointConfigurator,
		IConsumerConfigurator<ProducerUpdatedConsumer> consumerConfigurator,
		IRegistrationContext context)
		=> consumerConfigurator.Options<BatchOptions>(options => options
			.SetMessageLimit(100)
			.SetTimeLimit(TimeSpan.FromSeconds(1))
			.SetConcurrencyLimit(2));
}
