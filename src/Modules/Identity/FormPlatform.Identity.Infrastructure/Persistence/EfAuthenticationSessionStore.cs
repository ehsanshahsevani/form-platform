using FormPlatform.Identity.Application.Authentication;
using FormPlatform.Identity.Domain.Sessions;
using Microsoft.EntityFrameworkCore;

namespace FormPlatform.Identity.Infrastructure.Persistence;

internal sealed class EfAuthenticationSessionStore(IdentityDbContext db) : IAuthenticationSessionStore
{
	public async Task AddAsync(
		AuthenticationSession session,
		CancellationToken cancellationToken)
	{
		var record = new AuthenticationSessionRecord
		{
			Id = session.Id,
			PlatformUserId = session.PlatformUserId,
			CreatedAtUtc = session.CreatedAtUtc,
			ExpiresAtUtc = session.ExpiresAtUtc,
		};

		await db.Sessions.AddAsync(record, cancellationToken);
		await db.SaveChangesAsync(cancellationToken);
	}

	public async Task<bool> SetScopeAndRefreshTokenAsync(
		Guid sessionId,
		Guid? tenantId,
		string? tenantRole,
		bool isPlatformAdminScope,
		string refreshTokenHash,
		DateTime issuedAtUtc,
		DateTime refreshTokenExpiresAtUtc,
		CancellationToken cancellationToken)
	{
		await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
		var updatedRows = await db.Sessions
			.Where(session => session.Id == sessionId)
			.Where(session => session.RevokedAtUtc == null)
			.ExecuteUpdateAsync(
				updates => updates
					.SetProperty(session => session.ActiveTenantId, tenantId)
					.SetProperty(session => session.ActiveTenantRole, tenantRole)
					.SetProperty(session => session.IsPlatformAdminScope, isPlatformAdminScope)
					.SetProperty(session => session.RefreshTokenHash, refreshTokenHash)
					.SetProperty(session => session.RefreshTokenExpiresAtUtc, refreshTokenExpiresAtUtc),
				cancellationToken);
		if (updatedRows != 1)
		{
			return false;
		}

		var refreshToken = new AuthenticationRefreshTokenRecord
		{
			Id = Guid.NewGuid(),
			SessionId = sessionId,
			TokenHash = refreshTokenHash,
			CreatedAtUtc = issuedAtUtc,
			ExpiresAtUtc = refreshTokenExpiresAtUtc
		};
		await db.Set<AuthenticationRefreshTokenRecord>().AddAsync(refreshToken, cancellationToken);
		await db.SaveChangesAsync(cancellationToken);
		await transaction.CommitAsync(cancellationToken);

		return true;
	}

	public async Task<AuthenticationSessionState?> FindByRefreshTokenHashAsync(
		string refreshTokenHash,
		DateTime nowUtc,
		CancellationToken cancellationToken)
	{
		var token = await db.Set<AuthenticationRefreshTokenRecord>()
			.Where(item => item.TokenHash == refreshTokenHash)
			.Where(item => item.ExpiresAtUtc > nowUtc)
			.SingleOrDefaultAsync(cancellationToken);

		if (token is null)
		{
			return await FindLegacyCurrentTokenAsync(
				refreshTokenHash,
				nowUtc,
				cancellationToken);
		}

		var session = await db.Sessions
			.AsNoTracking()
			.Where(item => item.Id == token.SessionId)
			.Where(item => item.ExpiresAtUtc > nowUtc)
			.Where(item => item.RevokedAtUtc == null)
			.SingleOrDefaultAsync(cancellationToken);
		if (session is null)
		{
			return null;
		}

		var isReused = token.ConsumedAtUtc is not null
			|| token.RevokedAtUtc is not null
			|| string.Equals(session.RefreshTokenHash, refreshTokenHash, StringComparison.Ordinal) == false;
		return Map(session, isReused);
	}

	public async Task<bool> RotateRefreshTokenAsync(
		Guid sessionId,
		string expectedRefreshTokenHash,
		string replacementRefreshTokenHash,
		DateTime replacementExpiresAtUtc,
		DateTime nowUtc,
		CancellationToken cancellationToken)
	{
		await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
		var previousTokenExpiresAtUtc = await db.Sessions
			.Where(session => session.Id == sessionId)
			.Where(session => session.RefreshTokenHash == expectedRefreshTokenHash)
			.Where(session => session.RefreshTokenExpiresAtUtc > nowUtc)
			.Where(session => session.RevokedAtUtc == null)
			.Select(session => session.RefreshTokenExpiresAtUtc)
			.SingleOrDefaultAsync(cancellationToken);
		if (previousTokenExpiresAtUtc is null)
		{
			return false;
		}

		var updatedRows = await db.Sessions
			.Where(session => session.Id == sessionId)
			.Where(session => session.RefreshTokenHash == expectedRefreshTokenHash)
			.Where(session => session.RefreshTokenExpiresAtUtc > nowUtc)
			.Where(session => session.RevokedAtUtc == null)
			.ExecuteUpdateAsync(
				updates => updates
					.SetProperty(session => session.RefreshTokenHash, replacementRefreshTokenHash)
					.SetProperty(session => session.RefreshTokenExpiresAtUtc, replacementExpiresAtUtc)
					.SetProperty(session => session.RefreshTokenGeneration, session => session.RefreshTokenGeneration + 1),
				cancellationToken);
		if (updatedRows != 1)
		{
			return false;
		}

		var previousToken = await db.Set<AuthenticationRefreshTokenRecord>()
			.Where(token => token.SessionId == sessionId)
			.Where(token => token.TokenHash == expectedRefreshTokenHash)
			.SingleOrDefaultAsync(cancellationToken);
		if (previousToken is not null
			&& (previousToken.ConsumedAtUtc is not null || previousToken.RevokedAtUtc is not null))
		{
			await transaction.RollbackAsync(cancellationToken);
			return false;
		}

		if (previousToken is null)
		{
			var session = await db.Sessions
				.Where(item => item.Id == sessionId)
				.SingleAsync(cancellationToken);
			previousToken = new AuthenticationRefreshTokenRecord
			{
				Id = Guid.NewGuid(),
				SessionId = sessionId,
				TokenHash = expectedRefreshTokenHash,
				CreatedAtUtc = session.CreatedAtUtc,
				ExpiresAtUtc = previousTokenExpiresAtUtc.Value
			};
			await db.Set<AuthenticationRefreshTokenRecord>().AddAsync(previousToken, cancellationToken);
		}

		previousToken.ConsumedAtUtc = nowUtc;
		var replacementToken = new AuthenticationRefreshTokenRecord
		{
			Id = Guid.NewGuid(),
			SessionId = sessionId,
			TokenHash = replacementRefreshTokenHash,
			CreatedAtUtc = nowUtc,
			ExpiresAtUtc = replacementExpiresAtUtc
		};
		await db.Set<AuthenticationRefreshTokenRecord>().AddAsync(replacementToken, cancellationToken);
		await db.SaveChangesAsync(cancellationToken);
		await transaction.CommitAsync(cancellationToken);

		return true;
	}

	public async Task RevokeAsync(
		Guid sessionId,
		DateTime revokedAtUtc,
		CancellationToken cancellationToken)
	{
		await db.Sessions
			.Where(session => session.Id == sessionId)
			.Where(session => session.RevokedAtUtc == null)
			.ExecuteUpdateAsync(
				updates => updates
					.SetProperty(session => session.RevokedAtUtc, revokedAtUtc)
					.SetProperty(session => session.RefreshTokenHash, (string?)null),
				cancellationToken);
		await db.Set<AuthenticationRefreshTokenRecord>()
			.Where(token => token.SessionId == sessionId)
			.Where(token => token.RevokedAtUtc == null)
			.ExecuteUpdateAsync(
				updates => updates.SetProperty(token => token.RevokedAtUtc, revokedAtUtc),
				cancellationToken);
	}

	public async Task RevokeAllAsync(
		Guid platformUserId,
		DateTime revokedAtUtc,
		CancellationToken cancellationToken)
	{
		await db.Sessions
			.Where(session => session.PlatformUserId == platformUserId)
			.Where(session => session.RevokedAtUtc == null)
			.ExecuteUpdateAsync(
				updates => updates
					.SetProperty(session => session.RevokedAtUtc, revokedAtUtc)
					.SetProperty(session => session.RefreshTokenHash, (string?)null),
				cancellationToken);
		await db.Set<AuthenticationRefreshTokenRecord>()
			.Where(token => db.Sessions
				.Where(session => session.PlatformUserId == platformUserId)
				.Select(session => session.Id)
				.Contains(token.SessionId))
			.Where(token => token.RevokedAtUtc == null)
			.ExecuteUpdateAsync(
				updates => updates.SetProperty(token => token.RevokedAtUtc, revokedAtUtc),
				cancellationToken);
	}

	private async Task<AuthenticationSessionState?> FindLegacyCurrentTokenAsync(
		string refreshTokenHash,
		DateTime nowUtc,
		CancellationToken cancellationToken)
	{
		var session = await db.Sessions
			.AsNoTracking()
			.Where(item => item.RefreshTokenHash == refreshTokenHash)
			.Where(item => item.RefreshTokenExpiresAtUtc > nowUtc)
			.Where(item => item.RevokedAtUtc == null)
			.SingleOrDefaultAsync(cancellationToken);
		if (session is null)
		{
			return null;
		}

		return Map(session);
	}

	private static AuthenticationSessionState Map(
		AuthenticationSessionRecord session,
		bool isRefreshTokenReused = false)
	{
		return new AuthenticationSessionState(
			session.Id,
			session.PlatformUserId,
			session.CreatedAtUtc,
			session.ExpiresAtUtc,
			session.RevokedAtUtc,
			session.RefreshTokenGeneration,
			session.ActiveTenantId,
			session.ActiveTenantRole,
			session.IsPlatformAdminScope,
			isRefreshTokenReused);
	}
}
