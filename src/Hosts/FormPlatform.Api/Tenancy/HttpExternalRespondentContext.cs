using System.Security.Claims;
using FormPlatform.Application.Abstractions;
using FormPlatform.Integration.Contracts.Integrations;

namespace FormPlatform.Api.Tenancy;

internal sealed class HttpExternalRespondentContext(IHttpContextAccessor accessor) : IExternalRespondentContext
{
	public bool IsAuthenticated
	{
		get
		{
			var principal = accessor.HttpContext?.User;
			return principal?.Identity?.IsAuthenticated == true
				&& principal.FindFirst("token_purpose")?.Value == "external_respondent";
		}
	}

	public Guid? TenantId
	{
		get
		{
			return ReadGuidClaim("tenant_id");
		}
	}

	public Guid? IntegrationId
	{
		get
		{
			return ReadGuidClaim("integration_id");
		}
	}

	public string? ExternalSubjectId
	{
		get
		{
			return ReadClaim("sub");
		}
	}

	public string? Issuer
	{
		get
		{
			return ReadClaim("external_issuer");
		}
	}

	public IReadOnlySet<string> Scopes
	{
		get
		{
			var scopes = (ReadClaim("scope") ?? string.Empty)
				.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
				.ToHashSet(StringComparer.Ordinal);
			return scopes;
		}
	}

	public bool CanAccessFormRuntime
	{
		get
		{
			return Scopes.Contains(IntegrationPermissionCodes.FormRuntimeAccess);
		}
	}

	public bool CanCreateSubmission
	{
		get
		{
			return Scopes.Contains(IntegrationPermissionCodes.SubmissionCreate);
		}
	}

	public bool CanReadSubmissions
	{
		get
		{
			return Scopes.Contains(IntegrationPermissionCodes.SubmissionRead);
		}
	}

	private string? ReadClaim(string claimType)
	{
		return accessor.HttpContext?.User.FindFirst(claimType)?.Value;
	}

	private Guid? ReadGuidClaim(string claimType)
	{
		var claimValue = ReadClaim(claimType);
		if (Guid.TryParse(claimValue, out var value) == false || value == Guid.Empty)
		{
			return null;
		}

		return value;
	}
}
