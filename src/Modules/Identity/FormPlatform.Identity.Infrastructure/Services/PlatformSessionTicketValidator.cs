using FormPlatform.Application.Abstractions;
using FormPlatform.Identity.Application.Tokens;
using FormPlatform.Identity.Contracts.Authentication;
using FormPlatform.Identity.Contracts.Users;

namespace FormPlatform.Identity.Infrastructure.Services;

internal sealed class PlatformSessionTicketValidator(
	IPlatformSessionTicketStore store,
	ISelectionTicketTokenFactory tokenFactory,
	IClock clock) : IPlatformSessionTicketValidator
{
	public Task<PlatformSessionTicketValidation> ValidateAsync(
		string selectionTicket,
		CancellationToken cancellationToken)
	{
		if (string.IsNullOrWhiteSpace(selectionTicket) == true)
		{
			return Task.FromResult(new PlatformSessionTicketValidation(PlatformSessionTicketStatus.Invalid, null));
		}

		return store.ValidateAsync(tokenFactory.Hash(selectionTicket), clock.UtcNow, cancellationToken);
	}

	public Task<PlatformSessionTicketValidation> ConsumeAsync(
		string selectionTicket,
		CancellationToken cancellationToken)
	{
		if (string.IsNullOrWhiteSpace(selectionTicket) == true)
		{
			return Task.FromResult(new PlatformSessionTicketValidation(PlatformSessionTicketStatus.Invalid, null));
		}

		return store.ConsumeAsync(tokenFactory.Hash(selectionTicket), clock.UtcNow, cancellationToken);
	}
}
