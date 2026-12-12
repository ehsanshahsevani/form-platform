namespace FormPlatform.Application.Abstractions;

public interface IExternalRespondentContext
{
	bool IsAuthenticated { get; }
	Guid? TenantId { get; }
	Guid? IntegrationId { get; }
	string? ExternalSubjectId { get; }
	string? Issuer { get; }
	IReadOnlySet<string> Scopes { get; }
	bool CanAccessFormRuntime { get; }
	bool CanCreateSubmission { get; }
	bool CanReadSubmissions { get; }
}
