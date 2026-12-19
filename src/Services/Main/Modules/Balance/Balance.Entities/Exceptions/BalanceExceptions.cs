using Enums;
using Exceptions.Base.Localized;

namespace Main.Entities.Balance.Exceptions;

public class TransactionNotFoundException(Guid transactionId) : LocalizedNotFoundException(
	TransactionNotFoundMessage.Instance,
	new
	{
		TransactionId = transactionId
	});

public class TransactionSourceCannotBeReversedByUserException(TransactionSourceType sourceType)
	: LocalizedBadRequestException(
		new TransactionSourceCannotBeReversedByUserMessage().WithSourceType(sourceType.ToString()),
		new
		{
			SourceType = sourceType
		});

public class TransactionWithSystemOrganizationCannotBeCreatedByUserException()
	: LocalizedBadRequestException(TransactionWithSystemOrganizationCannotBeCreatedByUserMessage.Instance);
