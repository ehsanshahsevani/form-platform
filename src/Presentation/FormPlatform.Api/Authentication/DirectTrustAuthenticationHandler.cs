using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text.Encodings.Web;
using FormPlatform.Integration.Application.Integrations;
using FormPlatform.Integration.Contracts.ExternalIdentities;
using FormPlatform.Integration.Contracts.Integrations;
using FormPlatform.Integration.Contracts.TokenExchange;
using FormPlatform.Integration.Domain.Integrations;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace FormPlatform.Api.Authentication;

internal sealed class DirectTrustAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
	public const string SchemeName = "DirectTrust";
	public const string IntegrationIdHeader = "X-Integration-Id";
	public const string AudienceHeader = "X-Integration-Audience";

	public DirectTrustAuthenticationHandler(
		IOptionsMonitor<AuthenticationSchemeOptions> options,
		ILoggerFactory logger,
		UrlEncoder encoder)
		: base(options, logger, encoder)
	{
	}

	protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
	{
		if (Context.Request.Path.StartsWithSegments("/api/v1/runtime") == false)
		{
			return AuthenticateResult.NoResult();
		}

		if (TryReadRequiredPermission(Context.Request, out var requiredPermission) == false)
		{
			return AuthenticateResult.NoResult();
		}

		if (Guid.TryParse(Context.Request.Headers[IntegrationIdHeader], out var integrationId) == false
			|| integrationId == Guid.Empty)
		{
			return AuthenticateResult.NoResult();
		}

		var audience = Context.Request.Headers[AudienceHeader].ToString();
		if (string.IsNullOrWhiteSpace(audience) == true)
		{
			return AuthenticateResult.NoResult();
		}

		if (AuthenticationHeaderValue.TryParse(Context.Request.Headers.Authorization, out var authorization) == false
			|| string.Equals(authorization.Scheme, "Bearer", StringComparison.OrdinalIgnoreCase) == false
			|| string.IsNullOrWhiteSpace(authorization.Parameter) == true)
		{
			return AuthenticateResult.NoResult();
		}

		var integrations = Context.RequestServices.GetRequiredService<IIntegrationRepository>();
		var integration = await integrations.FindByIdAsync(integrationId, Context.RequestAborted);
		if (integration is null)
		{
			return AuthenticateResult.Fail("The Integration could not authenticate this request.");
		}

		var permissions = integration.Permissions
			.Select(ReadPermissionCode)
			.Where(permission => string.IsNullOrWhiteSpace(permission) == false)
			.ToHashSet(StringComparer.Ordinal);
		var client = new AuthenticatedIntegrationClient(
			integration.Id,
			integration.TenantId,
			permissions);

		var authenticator = Context.RequestServices.GetRequiredService<IDirectTrustAuthenticator>();
		var result = await authenticator.ResolveAsync(
			client,
			authorization.Parameter,
			audience,
			requiredPermission,
			Context.RequestAborted);
		if (result.Status != ExternalAssertionValidationStatus.Valid || result.Context is null)
		{
			return AuthenticateResult.Fail("The Integration could not authenticate this request.");
		}

		var identity = new ClaimsIdentity(
			[
				new Claim("sub", result.Context.ExternalSubjectId ?? string.Empty),
				new Claim("tenant_id", result.Context.TenantId?.ToString() ?? string.Empty),
				new Claim("integration_id", result.Context.IntegrationId?.ToString() ?? string.Empty),
				new Claim("external_issuer", result.Context.Issuer ?? string.Empty),
				new Claim("client_id", integration.ClientIdentifier),
				new Claim("scope", string.Join(' ', result.Context.GrantedScopes)),
				new Claim("auth_method", IntegrationAuthenticationMethod.DirectTrust.ToString()),
				new Claim("token_purpose", "external_respondent")
			],
			SchemeName);
		var principal = new ClaimsPrincipal(identity);
		var ticket = new AuthenticationTicket(principal, SchemeName);
		return AuthenticateResult.Success(ticket);
	}

	private static bool TryReadRequiredPermission(HttpRequest request, out string permission)
	{
		permission = string.Empty;
		var path = request.Path.Value ?? string.Empty;
		if (HttpMethods.IsGet(request.Method) == true
			&& path.StartsWith("/api/v1/runtime/forms/", StringComparison.Ordinal))
		{
			permission = IntegrationPermissionCodes.FormRuntimeAccess;
			return true;
		}

		if (HttpMethods.IsPost(request.Method) == true
			&& path.StartsWith("/api/v1/runtime/forms/", StringComparison.Ordinal)
			&& path.EndsWith("/submissions", StringComparison.Ordinal))
		{
			permission = IntegrationPermissionCodes.SubmissionCreate;
			return true;
		}

		if (HttpMethods.IsGet(request.Method) == true
			&& path.StartsWith("/api/v1/runtime/submissions/", StringComparison.Ordinal))
		{
			permission = IntegrationPermissionCodes.SubmissionRead;
			return true;
		}

		return false;
	}

	private static string ReadPermissionCode(IntegrationPermission permission)
	{
		return permission switch
		{
			IntegrationPermission.FormMetadataRead => IntegrationPermissionCodes.FormMetadataRead,
			IntegrationPermission.FormRuntimeAccess => IntegrationPermissionCodes.FormRuntimeAccess,
			IntegrationPermission.SubmissionCreate => IntegrationPermissionCodes.SubmissionCreate,
			IntegrationPermission.SubmissionRead => IntegrationPermissionCodes.SubmissionRead,
			_ => string.Empty
		};
	}
}
