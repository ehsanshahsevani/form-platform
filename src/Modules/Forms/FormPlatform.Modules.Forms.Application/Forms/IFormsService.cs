using FormPlatform.Application.Abstractions;
using FormPlatform.Modules.Forms.Contracts.Forms;

namespace FormPlatform.Modules.Forms.Application.Forms;

public interface IFormsService
{
	Task<Result<FormResponse>> CreateAsync(CreateFormRequest request, CancellationToken cancellationToken);
	Task<Result<FormResponse>> CreatePlatformAsync(CreatePlatformFormRequest request, CancellationToken cancellationToken);
	Task<Result<FormResponse>> CreateCustomizationAsync(Guid platformFormId, CancellationToken cancellationToken);
	Task<Result<FormResponse>> GetAsync(Guid id, CancellationToken cancellationToken);
	Task<Result<FormResponse>> GetPlatformAsync(Guid id, CancellationToken cancellationToken);
	Task<Result<IReadOnlyList<FormResponse>>> ListAsync(CancellationToken cancellationToken);
	Task<Result<IReadOnlyList<FormResponse>>> ListPlatformAsync(CancellationToken cancellationToken);
	Task<Result<IReadOnlyList<VersionResponse>>> ListPlatformVersionsAsync(
		Guid formId,
		CancellationToken cancellationToken);
	Task<Result<VersionResponse>> GetVersionAsync(
		Guid formId,
		Guid versionId,
		CancellationToken cancellationToken);
	Task<Result<VersionResponse>> GetPublicVersionAsync(
		Guid formId,
		Guid versionId,
		CancellationToken cancellationToken);
	Task<Result<VersionResponse>> GetAuthenticatedIntegrationVersionAsync(
		Guid formId,
		Guid versionId,
		CancellationToken cancellationToken);
	Task<Result<VersionResponse>> GetRuntimeVersionAsync(Guid formId, CancellationToken cancellationToken);
	Task<Result<VersionResponse>> GetRuntimeVersionByLocationAsync(
		string @namespace,
		string locationKey,
		CancellationToken cancellationToken);

	Task<Result<VersionResponse>> CreateVersionAsync(
		Guid formId,
		string? schema,
		string accessMode,
		CancellationToken cancellationToken);

	Task<Result<VersionResponse>> UpdateVersionAsync(
		Guid formId,
		Guid versionId,
		string? schema,
		CancellationToken cancellationToken);

	Task<Result<VersionResponse>> PublishAsync(
		Guid formId,
		Guid versionId,
		CancellationToken cancellationToken);
	Task<Result<VersionResponse>> CreatePlatformVersionAsync(
		Guid formId,
		string? schema,
		CancellationToken cancellationToken);
	Task<Result<VersionResponse>> UpdatePlatformVersionAsync(
		Guid formId,
		Guid versionId,
		string? schema,
		CancellationToken cancellationToken);
	Task<Result<VersionResponse>> PublishPlatformVersionAsync(
		Guid formId,
		Guid versionId,
		CancellationToken cancellationToken);
}
