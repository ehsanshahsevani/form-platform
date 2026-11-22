using FormPlatform.Modules.Forms.Domain;

namespace FormPlatform.Modules.Forms.Application;

public interface ISubmissionRepository
{
	void Add(Submission submission);
	Task<Submission?> GetByIdAsync(Guid id, Guid tenantId, CancellationToken cancellationToken);
	Task<IReadOnlyList<Submission>> ListByFormAsync(Guid formId, Guid tenantId, CancellationToken cancellationToken);
	Task SaveChangesAsync(CancellationToken cancellationToken);
}
