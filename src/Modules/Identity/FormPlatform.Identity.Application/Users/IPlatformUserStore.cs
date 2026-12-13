using FormPlatform.Identity.Domain.Users;

namespace FormPlatform.Identity.Application.Users;

public interface IPlatformUserStore
{
	Task<PlatformUser?> FindByPhoneNumberAsync(string phoneNumber, CancellationToken cancellationToken);
	Task<PlatformUser?> FindByIdAsync(Guid platformUserId, CancellationToken cancellationToken);
	Task<IReadOnlyCollection<PlatformUser>> ReadAllAsync(CancellationToken cancellationToken);
	Task AddAsync(PlatformUser platformUser, CancellationToken cancellationToken);
	Task SaveChangesAsync(CancellationToken cancellationToken);
}
