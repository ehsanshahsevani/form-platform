using System.Collections.Concurrent;
using FormPlatform.Modules.Forms.Application.Submissions;
using FormPlatform.Modules.Forms.Domain.Submissions;

namespace FormPlatform.Api.IntegrationTests;

public sealed class MemorySubmissionRepository : ISubmissionRepository
{
	private readonly ConcurrentDictionary<Guid, Submission> _submissions = [];

	public void Add(Submission submission)
	{
		_submissions[submission.Id] = submission;
	}

	public Task<Submission?> GetByIdAsync(Guid id, Guid tenantId, CancellationToken cancellationToken)
	{
		Submission? submission = null;
		if (_submissions.TryGetValue(id, out var candidate) && candidate.TenantId == tenantId)
		{
			submission = candidate;
		}

		return Task.FromResult(submission);
	}

	public Task<IReadOnlyList<Submission>> ListByFormAsync(Guid formId, Guid tenantId, CancellationToken cancellationToken)
	{
		var submissions = _submissions.Values
			.Where(item => item.TenantId == tenantId)
			.Where(item => item.FormId == formId)
			.OrderBy(item => item.CreatedAtUtc)
			.ToList();
		return Task.FromResult<IReadOnlyList<Submission>>(submissions);
	}

	public Task SaveChangesAsync(CancellationToken cancellationToken)
	{
		return Task.CompletedTask;
	}
}
