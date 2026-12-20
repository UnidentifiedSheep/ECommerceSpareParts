using Exceptions.Base.Localized;

namespace Main.Entities.Documents.Exceptions;

public class DocumentGenerationRequestNotFoundException(Guid requestId) : LocalizedNotFoundException(
	DocumentGenerationRequestNotFoundMessage.Instance,
	new { RequestId = requestId });

public sealed class DocumentSourceAccessDeniedException()
	: LocalizedForbiddenException(DocumentSourceAccessDeniedMessage.Instance);
