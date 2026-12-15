using Contracts.Producer;
using MassTransit;
using Search.Entities;
using Search.Writer.Application.Interfaces;

namespace Search.Writer.Application.Consumers.Producer;

public sealed class ProducerUpdatedConsumer(IProducerIndexWriter writer) : IConsumer<Batch<ProducerUpdatedEvent>>
{
	public Task Consume(ConsumeContext<Batch<ProducerUpdatedEvent>> context)
		=> writer.Apply(
			context.Message
				.Select(message => new Entities.Producer
				{
					Id = message.Message.Id,
					Name = message.Message.Name,
					Description = message.Message.Description,
					Aliases = message.Message.Aliases.Select(alias => new ProducerAlias { Alias = alias }).ToList(),
					UpdatedAt = message.Message.UpdatedAt
				})
				.ToArray(),
			context.CancellationToken);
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
