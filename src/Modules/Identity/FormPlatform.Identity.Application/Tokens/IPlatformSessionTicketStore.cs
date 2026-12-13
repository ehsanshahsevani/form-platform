using FormPlatform.Identity.Contracts.Authentication;

namespace FormPlatform.Identity.Application.Tokens;

public interface IPlatformSessionTicketStore
{
	Task AddAsync(Guid platformUserId, Guid sessionId, string ticketHash, DateTime createdAtUtc, DateTime expiresAtUtc, CancellationToken cancellationToken);
	Task<PlatformSessionTicketValidation> ValidateAsync(string ticketHash, DateTime nowUtc, CancellationToken cancellationToken);
	Task<PlatformSessionTicketValidation> ConsumeAsync(string ticketHash, DateTime nowUtc, CancellationToken cancellationToken);
}
