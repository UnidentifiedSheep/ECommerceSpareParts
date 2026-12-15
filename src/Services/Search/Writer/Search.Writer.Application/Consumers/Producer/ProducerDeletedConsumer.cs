using Contracts.Producer;
using MassTransit;
using Search.Writer.Application.Interfaces;

namespace Search.Writer.Application.Consumers.Producer;

public sealed class ProducerDeletedConsumer(IProducerIndexWriter writer) : IConsumer<Batch<ProducerDeletedEvent>>
{
	public Task Consume(ConsumeContext<Batch<ProducerDeletedEvent>> context)
		=> writer.Delete(context.Message.Select(message => message.Message.Id).ToArray(), context.CancellationToken);
}

public sealed class ProducerDeletedConsumerDefinition : ConsumerDefinition<ProducerDeletedConsumer>
{
	protected override void ConfigureConsumer(
		IReceiveEndpointConfigurator endpointConfigurator,
		IConsumerConfigurator<ProducerDeletedConsumer> consumerConfigurator,
		IRegistrationContext context)
		=> consumerConfigurator.Options<BatchOptions>(options => options
			.SetMessageLimit(100)
			.SetTimeLimit(TimeSpan.FromSeconds(1))
			.SetConcurrencyLimit(2));
}
