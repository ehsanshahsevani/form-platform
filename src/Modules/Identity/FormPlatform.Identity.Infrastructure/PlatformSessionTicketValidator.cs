using FormPlatform.Identity.Application;
using FormPlatform.Identity.Contracts;
using FormPlatform.Application.Abstractions;

namespace FormPlatform.Identity.Infrastructure;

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
