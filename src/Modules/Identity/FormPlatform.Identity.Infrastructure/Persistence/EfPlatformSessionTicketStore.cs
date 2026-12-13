using FormPlatform.Identity.Application.Tokens;
using FormPlatform.Identity.Contracts.Authentication;
using FormPlatform.Identity.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace FormPlatform.Identity.Infrastructure.Persistence;

internal sealed class EfPlatformSessionTicketStore(IdentityDbContext db) : IPlatformSessionTicketStore
{
	public async Task AddAsync(
		Guid platformUserId,
		Guid sessionId,
		string ticketHash,
		DateTime createdAtUtc,
		DateTime expiresAtUtc,
		CancellationToken cancellationToken)
	{
		var ticket = new SelectionTicketRecord
		{
			Id = Guid.NewGuid(),
			PlatformUserId = platformUserId,
			SessionId = sessionId,
			TicketHash = ticketHash,
			CreatedAtUtc = createdAtUtc,
			ExpiresAtUtc = expiresAtUtc
		};

		await db.SelectionTickets.AddAsync(ticket, cancellationToken);
		await db.SaveChangesAsync(cancellationToken);
	}

	public async Task<PlatformSessionTicketValidation> ValidateAsync(
		string ticketHash,
		DateTime nowUtc,
		CancellationToken cancellationToken)
	{
		var ticket = await db.SelectionTickets
			.Where(item => item.TicketHash == ticketHash)
			.SingleOrDefaultAsync(cancellationToken);

		return await ResolveValidationAsync(ticket, nowUtc, cancellationToken);
	}

	public async Task<PlatformSessionTicketValidation> ConsumeAsync(
		string ticketHash,
		DateTime nowUtc,
		CancellationToken cancellationToken)
	{
		var ticket = await db.SelectionTickets
			.Where(item => item.TicketHash == ticketHash)
			.SingleOrDefaultAsync(cancellationToken);

		var validation = await ResolveValidationAsync(ticket, nowUtc, cancellationToken);
		if (validation.Status != PlatformSessionTicketStatus.Valid || ticket is null)
		{
			return validation;
		}

		var updatedRows = await db.SelectionTickets
			.Where(item => item.Id == ticket.Id)
			.Where(item => item.ConsumedAtUtc == null)
			.Where(item => item.ExpiresAtUtc > nowUtc)
			.ExecuteUpdateAsync(
				updates => updates.SetProperty(item => item.ConsumedAtUtc, nowUtc),
				cancellationToken);

		if (updatedRows == 1)
		{
			return validation;
		}

		return new PlatformSessionTicketValidation(PlatformSessionTicketStatus.Consumed, null);
	}

	private async Task<PlatformSessionTicketValidation> ResolveValidationAsync(
		SelectionTicketRecord? ticket,
		DateTime nowUtc,
		CancellationToken cancellationToken)
	{
		if (ticket is null)
		{
			return new PlatformSessionTicketValidation(PlatformSessionTicketStatus.Invalid, null);
		}

		if (ticket.ConsumedAtUtc is not null)
		{
			return new PlatformSessionTicketValidation(PlatformSessionTicketStatus.Consumed, null);
		}

		if (ticket.ExpiresAtUtc <= nowUtc)
		{
			return new PlatformSessionTicketValidation(PlatformSessionTicketStatus.Expired, null);
		}

		var session = await db.Sessions
			.Where(item => item.Id == ticket.SessionId)
			.Where(item => item.RevokedAtUtc == null)
			.Where(item => item.ExpiresAtUtc > nowUtc)
			.SingleOrDefaultAsync(cancellationToken);
		if (session is null)
		{
			return new PlatformSessionTicketValidation(PlatformSessionTicketStatus.Invalid, null);
		}

		var platformUser = await db.PlatformUsers
			.Where(user => user.Id == ticket.PlatformUserId)
			.Where(user => user.Status == FormPlatform.Identity.Domain.Common.PlatformUserStatus.Active)
			.SingleOrDefaultAsync(cancellationToken);
		if (platformUser is null)
		{
			return new PlatformSessionTicketValidation(PlatformSessionTicketStatus.Invalid, null);
		}

		return new PlatformSessionTicketValidation(
			PlatformSessionTicketStatus.Valid,
			new AuthenticatedPlatformSession(platformUser.Id, session.Id));
	}
}
