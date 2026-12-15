using FormPlatform.Modules.Forms.Domain.Forms;

namespace FormPlatform.Modules.Forms.Application.Forms;

public interface IFormsRepository
{
	Task AddAsync(Form form, CancellationToken cancellationToken);
	Task AddPlatformAsync(Form form, CancellationToken cancellationToken);
	void AddVersion(FormVersion version);
	void AddPlatformVersion(FormVersion version);
	Task<IReadOnlyList<Form>> ListAsync(Guid tenantId, CancellationToken cancellationToken);
	Task<IReadOnlyList<Form>> ListPlatformAsync(CancellationToken cancellationToken);
	Task<Form?> GetAsync(Guid id, Guid tenantId, CancellationToken cancellationToken);
	Task<Form?> GetPlatformAsync(Guid id, CancellationToken cancellationToken);
	Task<Form?> GetPlatformByLocationAsync(string @namespace, string locationKey, CancellationToken cancellationToken);
	Task<Form?> GetEffectiveAsync(Guid id, Guid tenantId, CancellationToken cancellationToken);
	Task<Form?> GetEffectiveByLocationAsync(
		string @namespace,
		string locationKey,
		Guid tenantId,
		CancellationToken cancellationToken);
	Task<FormVersion?> GetVersionByIdAsync(
		Guid formId,
		Guid versionId,
		Guid tenantId,
		CancellationToken cancellationToken);
	Task<FormVersion?> GetPublishedPublicVersionAsync(
		Guid formId,
		Guid versionId,
		CancellationToken cancellationToken);
	Task SaveChangesAsync(CancellationToken cancellationToken);
}
