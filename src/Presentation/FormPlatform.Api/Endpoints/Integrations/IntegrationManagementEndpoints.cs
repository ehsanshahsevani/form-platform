using FormPlatform.Api.Common;
using FormPlatform.Api.Extensions;
using FormPlatform.Application.Abstractions;
using FormPlatform.Application.Abstractions.Tenancy;
using FormPlatform.Integration.Application.Integrations;
using FormPlatform.Integration.Contracts.ExternalIdentities;
using FormPlatform.Integration.Contracts.Integrations;
using Microsoft.AspNetCore.Mvc;

namespace FormPlatform.Api.Endpoints.Integrations;

internal static class IntegrationManagementEndpoints
{
	public static IEndpointRouteBuilder MapIntegrationManagementEndpoints(this IEndpointRouteBuilder endpoints)
	{
		var integrations = endpoints.MapTenantGroup("/api/v1/integrations");
		integrations.AddEndpointFilter(TenantAdminEndpointFilter.InvokeAsync);
		if (endpoints.ServiceProvider.GetRequiredService<IHostEnvironment>().IsDevelopment() == false)
		{
			integrations.RequireAuthorization("management");
		}
		integrations.MapGet("", ListAsync);
		integrations.MapPost("", CreateAsync);
		integrations.MapGet("/{integrationId:guid}", GetAsync);
		integrations.MapPut("/{integrationId:guid}", RenameAsync);
		integrations.MapPut("/{integrationId:guid}/status", SetIntegrationStatusAsync);
		integrations.MapPut("/{integrationId:guid}/permissions", ReplacePermissionsAsync);
		integrations.MapGet("/{integrationId:guid}/credentials", ReadCredentialsAsync);
		integrations.MapPost("/{integrationId:guid}/credentials", IssueCredentialAsync);
		integrations.MapPost(
			"/{integrationId:guid}/credentials/{credentialId:guid}/rotate",
			RotateCredentialAsync);
		integrations.MapDelete(
			"/{integrationId:guid}/credentials/{credentialId:guid}",
			RevokeCredentialAsync);
		integrations.MapGet("/{integrationId:guid}/trusted-issuers", ReadTrustedIssuersAsync);
		integrations.MapPost("/{integrationId:guid}/trusted-issuers", RegisterTrustedIssuerAsync);
		integrations.MapPut(
			"/{integrationId:guid}/trusted-issuers/{trustedProviderId:guid}",
			UpdateTrustedIssuerAsync);
		integrations.MapPut(
			"/{integrationId:guid}/trusted-issuers/{trustedProviderId:guid}/status",
			SetTrustedIssuerStatusAsync);
		integrations.MapPut(
			"/{integrationId:guid}/trusted-issuers/{trustedProviderId:guid}/signing-keys",
			ReplaceTrustedSigningKeysAsync);
		integrations.MapPut("/{integrationId:guid}/token-exchange", SetTokenExchangeStatusAsync);
		integrations.MapPut("/{integrationId:guid}/direct-trust", SetDirectTrustStatusAsync);
		return endpoints;
	}

	private static async Task<IResult> CreateAsync(
		[FromBody] CreateIntegrationRequest request,
		ITenantContext tenantContext,
		IIntegrationRegistrationService registration,
		IIntegrationCredentialIssuer credentials,
		CancellationToken cancellationToken)
	{
		if (tenantContext.IsResolved == false || tenantContext.TenantId == Guid.Empty)
		{
			return Results.BadRequest();
		}

		var result = await registration.RegisterAsync(
			tenantContext.TenantId,
			request,
			cancellationToken);
		if (result.IsSuccess == false)
		{
			var statusCode = result.Error?.Code switch
			{
				IntegrationErrorCodes.TenantUnavailable => StatusCodes.Status404NotFound,
				IntegrationErrorCodes.ClientIdentifierConflict => StatusCodes.Status409Conflict,
				_ => StatusCodes.Status400BadRequest
			};
			return Results.Problem(
				statusCode: statusCode,
				title: result.Error?.Code,
				detail: result.Error?.Description);
		}

		var credential = await credentials.IssueInitialSecretAsync(
			result.Value.IntegrationId,
			cancellationToken);
		var response = new IntegrationCreatedResponse(result.Value, credential);
		return Results.Created($"/api/v1/integrations/{result.Value.IntegrationId}", response);
	}

	private static async Task<IResult> ReadTrustedIssuersAsync(
		Guid integrationId,
		ITenantContext tenantContext,
		IIntegrationManagementService management,
		CancellationToken cancellationToken)
	{
		var result = await management.ReadTrustedIssuersAsync(
			tenantContext.TenantId,
			integrationId,
			cancellationToken);
		return Map(result);
	}

	private static async Task<IResult> ReadCredentialsAsync(
		Guid integrationId,
		ITenantContext tenantContext,
		IIntegrationCredentialManagementService credentials,
		CancellationToken cancellationToken)
	{
		var result = await credentials.ReadAsync(
			tenantContext.TenantId,
			integrationId,
			cancellationToken);
		return Map(result);
	}

	private static async Task<IResult> ListAsync(
		ITenantContext tenantContext,
		IIntegrationManagementService management,
		CancellationToken cancellationToken)
	{
		var result = await management.ListAsync(tenantContext.TenantId, cancellationToken);
		return Map(result);
	}

	private static async Task<IResult> GetAsync(
		Guid integrationId,
		ITenantContext tenantContext,
		IIntegrationManagementService management,
		CancellationToken cancellationToken)
	{
		var result = await management.GetAsync(tenantContext.TenantId, integrationId, cancellationToken);
		return Map(result);
	}

	private static async Task<IResult> RenameAsync(
		Guid integrationId,
		[FromBody] UpdateIntegrationRequest request,
		ITenantContext tenantContext,
		IIntegrationManagementService management,
		CancellationToken cancellationToken)
	{
		var result = await management.RenameAsync(
			tenantContext.TenantId,
			integrationId,
			request.Name,
			cancellationToken);
		return Map(result);
	}

	private static async Task<IResult> SetIntegrationStatusAsync(
		Guid integrationId,
		[FromBody] IntegrationStatusRequest request,
		ITenantContext tenantContext,
		IIntegrationManagementService management,
		CancellationToken cancellationToken)
	{
		var result = await management.SetStatusAsync(
			tenantContext.TenantId,
			integrationId,
			request.Status,
			cancellationToken);
		return Map(result);
	}

	private static async Task<IResult> ReplacePermissionsAsync(
		Guid integrationId,
		[FromBody] ReplaceIntegrationPermissionsRequest request,
		ITenantContext tenantContext,
		IIntegrationManagementService management,
		CancellationToken cancellationToken)
	{
		var result = await management.ReplacePermissionsAsync(
			tenantContext.TenantId,
			integrationId,
			request.Permissions,
			cancellationToken);
		return Map(result);
	}

	private static async Task<IResult> IssueCredentialAsync(
		Guid integrationId,
		[FromBody] IntegrationCredentialRequest request,
		ITenantContext tenantContext,
		IIntegrationCredentialManagementService credentials,
		CancellationToken cancellationToken)
	{
		var result = await credentials.IssueAsync(
			tenantContext.TenantId,
			integrationId,
			request.ExpiresAtUtc,
			cancellationToken);
		return Map(result);
	}

	private static async Task<IResult> RotateCredentialAsync(
		Guid integrationId,
		Guid credentialId,
		[FromBody] IntegrationCredentialRequest request,
		ITenantContext tenantContext,
		IIntegrationCredentialManagementService credentials,
		CancellationToken cancellationToken)
	{
		var result = await credentials.RotateAsync(
			tenantContext.TenantId,
			integrationId,
			credentialId,
			request.ExpiresAtUtc,
			cancellationToken);
		return Map(result);
	}

	private static async Task<IResult> RevokeCredentialAsync(
		Guid integrationId,
		Guid credentialId,
		ITenantContext tenantContext,
		IIntegrationCredentialManagementService credentials,
		CancellationToken cancellationToken)
	{
		var result = await credentials.RevokeAsync(
			tenantContext.TenantId,
			integrationId,
			credentialId,
			cancellationToken);
		return Map(result);
	}

	private static async Task<IResult> RegisterTrustedIssuerAsync(
		Guid integrationId,
		[FromBody] RegisterTrustedIssuerRequest request,
		ITenantContext tenantContext,
		IIntegrationManagementService management,
		CancellationToken cancellationToken)
	{
		var result = await management.RegisterTrustedIssuerAsync(
			tenantContext.TenantId,
			integrationId,
			request,
			cancellationToken);
		if (result.IsSuccess == false)
		{
			return Map(result);
		}

		return Results.Created(
			$"/api/v1/integrations/{integrationId}/trusted-issuers/{result.Value.TrustedProviderId}",
			result.Value);
	}

	private static async Task<IResult> SetTrustedIssuerStatusAsync(
		Guid integrationId,
		Guid trustedProviderId,
		[FromBody] TrustedIssuerStatusRequest request,
		ITenantContext tenantContext,
		IIntegrationManagementService management,
		CancellationToken cancellationToken)
	{
		var result = await management.SetTrustedIssuerStatusAsync(
			tenantContext.TenantId,
			integrationId,
			trustedProviderId,
			request.IsActive,
			cancellationToken);
		return Map(result);
	}

	private static async Task<IResult> UpdateTrustedIssuerAsync(
		Guid integrationId,
		Guid trustedProviderId,
		[FromBody] RegisterTrustedIssuerRequest request,
		ITenantContext tenantContext,
		IIntegrationManagementService management,
		CancellationToken cancellationToken)
	{
		var result = await management.UpdateTrustedIssuerAsync(
			tenantContext.TenantId,
			integrationId,
			trustedProviderId,
			request,
			cancellationToken);
		return Map(result);
	}

	private static async Task<IResult> ReplaceTrustedSigningKeysAsync(
		Guid integrationId,
		Guid trustedProviderId,
		[FromBody] IReadOnlyList<TrustedSigningKeyDto> request,
		ITenantContext tenantContext,
		IIntegrationManagementService management,
		CancellationToken cancellationToken)
	{
		var result = await management.ReplaceTrustedSigningKeysAsync(
			tenantContext.TenantId,
			integrationId,
			trustedProviderId,
			request,
			cancellationToken);
		return Map(result);
	}

	private static async Task<IResult> SetTokenExchangeStatusAsync(
		Guid integrationId,
		[FromBody] IntegrationFlowStatusRequest request,
		ITenantContext tenantContext,
		IIntegrationManagementService management,
		CancellationToken cancellationToken)
	{
		var result = await management.SetTokenExchangeStatusAsync(
			tenantContext.TenantId,
			integrationId,
			request.IsEnabled,
			cancellationToken);
		return Map(result);
	}

	private static async Task<IResult> SetDirectTrustStatusAsync(
		Guid integrationId,
		[FromBody] IntegrationFlowStatusRequest request,
		ITenantContext tenantContext,
		IIntegrationManagementService management,
		CancellationToken cancellationToken)
	{
		var result = await management.SetDirectTrustStatusAsync(
			tenantContext.TenantId,
			integrationId,
			request.IsEnabled,
			cancellationToken);
		return Map(result);
	}

	private static IResult Map<TValue>(FormPlatform.Application.Abstractions.Result<TValue> result)
	{
		if (result.IsSuccess == true)
		{
			return Results.Ok(result.Value);
		}

		var statusCode = result.Error?.Code switch
		{
			IntegrationErrorCodes.NotFound => StatusCodes.Status404NotFound,
			_ => StatusCodes.Status400BadRequest
		};
		return Results.Problem(
			statusCode: statusCode,
			title: result.Error?.Code,
			detail: result.Error?.Description);
	}

	private static IResult Map(FormPlatform.Application.Abstractions.Result result)
	{
		if (result.IsSuccess == true)
		{
			return Results.NoContent();
		}

		var statusCode = result.Error?.Code switch
		{
			IntegrationErrorCodes.NotFound => StatusCodes.Status404NotFound,
			_ => StatusCodes.Status400BadRequest
		};
		return Results.Problem(
			statusCode: statusCode,
			title: result.Error?.Code,
			detail: result.Error?.Description);
	}
}
