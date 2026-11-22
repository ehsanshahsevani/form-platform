using FormPlatform.Modules.Forms.Domain;

namespace FormPlatform.Modules.Forms.Application;

public interface IFormsRepository
{
	Task AddAsync(Form form, CancellationToken cancellationToken);
	void AddVersion(FormVersion version);
	Task<IReadOnlyList<Form>> ListAsync(Guid tenantId, CancellationToken cancellationToken);
	Task<Form?> GetAsync(Guid id, Guid tenantId, CancellationToken cancellationToken);
	Task SaveChangesAsync(CancellationToken cancellationToken);
}
