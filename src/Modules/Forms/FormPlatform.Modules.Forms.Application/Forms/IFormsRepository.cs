using FormPlatform.Modules.Forms.Domain.Forms;

namespace FormPlatform.Modules.Forms.Application.Forms;

public interface IFormsRepository
{
	Task AddAsync(Form form, CancellationToken cancellationToken);
	void AddVersion(FormVersion version);
	Task<IReadOnlyList<Form>> ListAsync(Guid tenantId, CancellationToken cancellationToken);
	Task<Form?> GetAsync(Guid id, Guid tenantId, CancellationToken cancellationToken);
	Task<FormVersion?> GetPublishedPublicVersionAsync(
		Guid formId,
		Guid versionId,
		CancellationToken cancellationToken);
	Task SaveChangesAsync(CancellationToken cancellationToken);
}
