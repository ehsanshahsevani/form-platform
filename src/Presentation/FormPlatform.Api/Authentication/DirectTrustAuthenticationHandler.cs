using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text.Encodings.Web;
using FormPlatform.Integration.Application.Integrations;
using FormPlatform.Integration.Contracts.ExternalIdentities;
using FormPlatform.Integration.Contracts.Integrations;
using FormPlatform.Integration.Contracts.TokenExchange;
using FormPlatform.Integration.Domain.Integrations;
using FormPlatform.Identity.Contracts.Users;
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

		var externalSubject = result.Context.ExternalSubjectId ?? string.Empty;
		var platformSubject = externalSubject;
		if (IsManagementPath(Context.Request.Path) == true
			&& IsProvisioningPath(Context.Request.Path) == false)
		{
			var identityProvisioner = Context.RequestServices
				.GetRequiredService<IExternalPlatformIdentityProvisioner>();
			var platformUserId = await identityProvisioner.FindPlatformUserIdAsync(
				result.Context.Issuer ?? string.Empty,
				externalSubject,
				Context.RequestAborted);
			if (platformUserId is null)
			{
				return AuthenticateResult.Fail("The external identity has not been provisioned.");
			}

			platformSubject = platformUserId.Value.ToString();
		}

		var claims = new List<Claim>
		{
			new("sub", platformSubject),
			new("external_sub", externalSubject),
			new("tenant_id", result.Context.TenantId?.ToString() ?? string.Empty),
			new("integration_id", result.Context.IntegrationId?.ToString() ?? string.Empty),
			new("external_issuer", result.Context.Issuer ?? string.Empty),
			new("client_id", integration.ClientIdentifier),
			new("scope", string.Join(' ', result.Evidence?.Scopes ?? result.Context.GrantedScopes)),
			new("auth_method", IntegrationAuthenticationMethod.DirectTrust.ToString()),
			new("token_purpose", "external_respondent")
		};
		if (result.Evidence?.ExternalTenantId is not null)
		{
			claims.Add(new Claim("lab_id", result.Evidence.ExternalTenantId.Value.ToString()));
		}

		if (string.IsNullOrWhiteSpace(result.Evidence?.PhoneNumber) == false)
		{
			claims.Add(new Claim("phone_number", result.Evidence.PhoneNumber));
		}

		if (string.IsNullOrWhiteSpace(result.Evidence?.Email) == false)
		{
			claims.Add(new Claim("email", result.Evidence.Email));
		}

		var identity = new ClaimsIdentity(
			claims,
			SchemeName);
		var principal = new ClaimsPrincipal(identity);
		var ticket = new AuthenticationTicket(principal, SchemeName);
		return AuthenticateResult.Success(ticket);
	}

	private static bool TryReadRequiredPermission(HttpRequest request, out string permission)
	{
		permission = string.Empty;
		var path = request.Path;
		if (HttpMethods.IsPost(request.Method) == true
			&& string.Equals(
				path.Value,
				"/api/v1/provisioning/platform-admin",
				StringComparison.OrdinalIgnoreCase) == true)
		{
			permission = IntegrationPermissionCodes.PlatformAdminProvisioning;
			return true;
		}

		if (HttpMethods.IsPost(request.Method) == true
			&& string.Equals(
				path.Value,
				"/api/v1/provisioning/tenant-admin",
				StringComparison.OrdinalIgnoreCase) == true)
		{
			permission = IntegrationPermissionCodes.TenantAdminProvisioning;
			return true;
		}

		if (path.StartsWithSegments("/api/v1/platform/forms") == true)
		{
			permission = IntegrationPermissionCodes.PlatformFormManagement;
			return true;
		}

		if (path.StartsWithSegments("/api/v1/forms") == true)
		{
			permission = IntegrationPermissionCodes.TenantFormManagement;
			return true;
		}

		var pathValue = path.Value ?? string.Empty;
		if (HttpMethods.IsGet(request.Method) == true
			&& pathValue.StartsWith("/api/v1/runtime/forms/", StringComparison.Ordinal))
		{
			permission = IntegrationPermissionCodes.FormRuntimeAccess;
			return true;
		}

		if (HttpMethods.IsPost(request.Method) == true
			&& pathValue.StartsWith("/api/v1/runtime/forms/", StringComparison.Ordinal)
			&& pathValue.EndsWith("/submissions", StringComparison.Ordinal))
		{
			permission = IntegrationPermissionCodes.SubmissionCreate;
			return true;
		}

		if (HttpMethods.IsGet(request.Method) == true
			&& pathValue.StartsWith("/api/v1/runtime/submissions/", StringComparison.Ordinal))
		{
			permission = IntegrationPermissionCodes.SubmissionRead;
			return true;
		}

		return false;
	}

	private static bool IsManagementPath(PathString path)
	{
		return path.StartsWithSegments("/api/v1/forms")
			|| path.StartsWithSegments("/api/v1/platform/forms");
	}

	private static bool IsProvisioningPath(PathString path)
	{
		return path.StartsWithSegments("/api/v1/provisioning");
	}

	private static string ReadPermissionCode(IntegrationPermission permission)
	{
		return permission switch
		{
			IntegrationPermission.FormMetadataRead => IntegrationPermissionCodes.FormMetadataRead,
			IntegrationPermission.FormRuntimeAccess => IntegrationPermissionCodes.FormRuntimeAccess,
			IntegrationPermission.SubmissionCreate => IntegrationPermissionCodes.SubmissionCreate,
			IntegrationPermission.SubmissionRead => IntegrationPermissionCodes.SubmissionRead,
			IntegrationPermission.TenantFormManagement => IntegrationPermissionCodes.TenantFormManagement,
			IntegrationPermission.PlatformFormManagement => IntegrationPermissionCodes.PlatformFormManagement,
			IntegrationPermission.PlatformAdminProvisioning => IntegrationPermissionCodes.PlatformAdminProvisioning,
			IntegrationPermission.TenantAdminProvisioning => IntegrationPermissionCodes.TenantAdminProvisioning,
			_ => string.Empty
		};
	}
}
