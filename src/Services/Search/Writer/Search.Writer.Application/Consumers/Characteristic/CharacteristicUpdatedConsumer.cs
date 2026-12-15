using Contracts.Characteristics;
using MassTransit;
using Search.Writer.Application.Interfaces;

namespace Search.Writer.Application.Consumers.Characteristic;

public sealed class CharacteristicUpdatedConsumer(ICharacteristicIndexWriter writer)
	: IConsumer<Batch<CharacteristicUpdatedEvent>>
{
	public Task Consume(ConsumeContext<Batch<CharacteristicUpdatedEvent>> context)
		=> writer.Apply(
			context.Message
				.Select(message => new Entities.Characteristic
				{
					Id = message.Message.Id,
					Name = message.Message.Name,
					NormalizedName = message.Message.NormalizedName,
					UpdatedAt = message.Message.UpdatedAt
				})
				.ToArray(),
			context.CancellationToken);
}

public sealed class CharacteristicUpdatedConsumerDefinition : ConsumerDefinition<CharacteristicUpdatedConsumer>
{
	protected override void ConfigureConsumer(
		IReceiveEndpointConfigurator endpointConfigurator,
		IConsumerConfigurator<CharacteristicUpdatedConsumer> consumerConfigurator,
		IRegistrationContext context)
		=> consumerConfigurator.Options<BatchOptions>(options => options
			.SetMessageLimit(200)
			.SetTimeLimit(TimeSpan.FromSeconds(1))
			.SetConcurrencyLimit(1));
}
