using FormPlatform.Modules.Forms.Application.Submissions;
using FormPlatform.Modules.Forms.Domain.Submissions;
using Microsoft.EntityFrameworkCore;

namespace FormPlatform.Modules.Forms.Infrastructure.Persistence;

public sealed class EfSubmissionRepository(FormDbContext db) : ISubmissionRepository
{
	public void Add(Submission submission)
	{
		db.Submissions.Add(submission);
	}

	public async Task<Submission?> GetByIdAsync(Guid id, Guid tenantId, CancellationToken cancellationToken)
	{
		return await db.Submissions
			.AsNoTracking()
			.Where(submission => submission.Id == id)
			.Where(submission => submission.TenantId == tenantId)
			.SingleOrDefaultAsync(cancellationToken);
	}

	public async Task<IReadOnlyList<Submission>> ListByFormAsync(Guid formId, Guid tenantId, CancellationToken cancellationToken)
	{
		return await db.Submissions
			.AsNoTracking()
			.Where(submission => submission.FormId == formId)
			.Where(submission => submission.TenantId == tenantId)
			.OrderBy(submission => submission.CreatedAtUtc)
			.ToListAsync(cancellationToken);
	}

	public async Task SaveChangesAsync(CancellationToken cancellationToken)
	{
		await db.SaveChangesAsync(cancellationToken);
	}
}
