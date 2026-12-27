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

public class ProducersSupplierMappingNotFoundException(int id) : LocalizedNotFoundException(
	ProducerSupplierMappingNotFoundMessage.Instance,
	new
	{
		Id = id
	});

public class ProducersSupplierMappingAlreadyExistsException(string supplierProducerName, MarketSourceKey supplier)
	: LocalizedConflictException(
		ProducerSupplierMappingAlreadyExistsMessage.Instance,
		new
		{
			SupplierProducerName = supplierProducerName, Supplier = supplier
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
