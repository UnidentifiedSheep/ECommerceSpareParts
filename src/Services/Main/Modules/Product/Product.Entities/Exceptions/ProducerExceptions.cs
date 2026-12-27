using Exceptions.Base.Localized;
using MarketSources.Models;

namespace Main.Entities.Product.Exceptions;

public class CannotDeleteProducerWithArticlesException()
	: LocalizedBadRequestException(ProducerWithArticlesCannotBeDeletedMessage.Instance);

public class ProducerNotFoundException(int id) : LocalizedNotFoundException(
	ProducerNotFoundMessage.Instance,
	new
	{
		Id = id
	});

public class ProducersAliasNotFoundException(string name) : LocalizedNotFoundException(
	new ProducerAdditionalNameNotFoundMessage().WithName(name),
	new
	{
		Name = name
	});

public class ProducersSourceMappingNotFoundException(int id) : LocalizedNotFoundException(
	ProducerSourceMappingNotFoundMessage.Instance,
	new
	{
		Id = id
	});

public class ProducersSourceMappingAlreadyExistsException(string sourceProducerName, MarketSourceKey source)
	: LocalizedConflictException(
		ProducerSourceMappingAlreadyExistsMessage.Instance,
		new
		{
			SupplierProducerName = sourceProducerName, Supplier = source
		});

public class ProducerAliasAlreadyTakenException(object values) : LocalizedConflictException(
	ProducerOtherNameAlreadyTakenMessage.Instance,
	values);

public class ProducerNameNotFoundException(object values) : LocalizedNotFoundException(
	ProducerNotFoundMessage.Instance,
	values);

public class ProducerNameAlreadyTakenException(string name) : LocalizedConflictException(
	ProducerNameAlreadyTakenMessage.Instance,
	new { Name = name });
