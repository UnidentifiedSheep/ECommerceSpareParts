using Contracts.Characteristics;
using MassTransit;
using Search.Writer.Application.Interfaces;

namespace Search.Writer.Application.Consumers.Characteristic;

public sealed class CharacteristicDeletedConsumer(ICharacteristicIndexWriter writer)
	: IConsumer<Batch<CharacteristicDeletedEvent>>
{
	public Task Consume(ConsumeContext<Batch<CharacteristicDeletedEvent>> context)
		=> writer.Delete(context.Message.Select(message => message.Message.Id).ToArray(), context.CancellationToken);
}

public sealed class CharacteristicDeletedConsumerDefinition : ConsumerDefinition<CharacteristicDeletedConsumer>
{
	protected override void ConfigureConsumer(
		IReceiveEndpointConfigurator endpointConfigurator,
		IConsumerConfigurator<CharacteristicDeletedConsumer> consumerConfigurator,
		IRegistrationContext context)
		=> consumerConfigurator.Options<BatchOptions>(options => options
			.SetMessageLimit(200)
			.SetTimeLimit(TimeSpan.FromSeconds(1))
			.SetConcurrencyLimit(1));
}
