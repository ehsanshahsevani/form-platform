using FormPlatform.Application.Abstractions;
using FormPlatform.Modules.Forms.Contracts.Forms;

namespace FormPlatform.Modules.Forms.Application.Submissions;

public interface ISubmissionManager
{
	Task<Result<SubmissionResponse>> CreateAsync(
		Guid formId,
		Guid versionId,
		string dataJson,
		CancellationToken cancellationToken);
	Task<Result<SubmissionResponse>> CreatePublicAsync(
		Guid formId,
		Guid versionId,
		string dataJson,
		CancellationToken cancellationToken);

	Task<Result<SubmissionResponse>> GetAsync(Guid submissionId, CancellationToken cancellationToken);
	Task<Result<IReadOnlyList<SubmissionResponse>>> ListByFormAsync(Guid formId, CancellationToken cancellationToken);
}
