using System.Collections.Concurrent;
using FormPlatform.Modules.Forms.Application.Forms;
using FormPlatform.Modules.Forms.Domain.Forms;

namespace FormPlatform.Api.IntegrationTests;

public sealed class MemoryFormsRepository : IFormsRepository
{
	private readonly ConcurrentDictionary<Guid, Form> _forms = [];

	public Task AddAsync(Form form, CancellationToken cancellationToken)
	{
		_forms[form.Id] = form;
		return Task.CompletedTask;
	}

	public Task AddPlatformAsync(Form form, CancellationToken cancellationToken)
	{
		_forms[form.Id] = form;
		return Task.CompletedTask;
	}

	public void AddVersion(FormVersion version)
	{
	}

	public void AddPlatformVersion(FormVersion version)
	{
	}

	public Task<Form?> GetAsync(Guid id, Guid tenantId, CancellationToken cancellationToken)
	{
		Form? form = null;
		if (_forms.TryGetValue(id, out var candidate) && candidate.TenantId == tenantId)
		{
			form = candidate;
		}

		return Task.FromResult(form);
	}

	public Task<Form?> GetPlatformAsync(Guid id, CancellationToken cancellationToken)
	{
		_forms.TryGetValue(id, out var form);
		return Task.FromResult(form?.TenantId is null ? form : null);
	}

	public Task<Form?> GetPlatformByLocationAsync(string @namespace, string locationKey, CancellationToken cancellationToken)
	{
		var form = _forms.Values
			.Where(item => item.TenantId is null)
			.Where(item => item.Namespace == @namespace)
			.Where(item => item.LocationKey == locationKey)
			.SingleOrDefault();
		return Task.FromResult(form);
	}

	public Task<Form?> GetEffectiveAsync(Guid id, Guid tenantId, CancellationToken cancellationToken)
	{
		var own = _forms.Values
			.Where(item => item.TenantId == tenantId)
			.Where(item => item.Id == id)
			.SingleOrDefault();
		if (own is not null)
		{
			return Task.FromResult<Form?>(own);
		}

		var platform = _forms.Values
			.Where(item => item.TenantId is null)
			.Where(item => item.Id == id)
			.SingleOrDefault();
		var customization = _forms.Values
			.Where(item => item.TenantId == tenantId)
			.Where(item => item.BaseFormId == id)
			.SingleOrDefault();
		return Task.FromResult(customization ?? platform);
	}

	public Task<Form?> GetEffectiveByLocationAsync(
		string @namespace,
		string locationKey,
		Guid tenantId,
		CancellationToken cancellationToken)
	{
		var customization = _forms.Values
			.Where(item => item.TenantId == tenantId)
			.Where(item => item.Namespace == @namespace)
			.Where(item => item.LocationKey == locationKey)
			.SingleOrDefault();
		var platform = _forms.Values
			.Where(item => item.TenantId is null)
			.Where(item => item.Namespace == @namespace)
			.Where(item => item.LocationKey == locationKey)
			.SingleOrDefault();
		return Task.FromResult(customization ?? platform);
	}

	public Task<FormVersion?> GetVersionByIdAsync(
		Guid formId,
		Guid versionId,
		Guid tenantId,
		CancellationToken cancellationToken)
	{
		var version = _forms.Values
			.Where(form => form.Id == formId)
			.Where(form => form.TenantId is null || form.TenantId == tenantId)
			.SelectMany(form => form.Versions)
			.Where(item => item.Id == versionId)
			.SingleOrDefault();
		return Task.FromResult(version);
	}

	public Task<IReadOnlyList<Form>> ListAsync(Guid tenantId, CancellationToken cancellationToken)
	{
		var forms = _forms.Values
			.Where(form => form.TenantId == tenantId)
			.ToList();
		return Task.FromResult<IReadOnlyList<Form>>(forms);
	}

	public Task<IReadOnlyList<Form>> ListPlatformAsync(CancellationToken cancellationToken)
	{
		IReadOnlyList<Form> forms = _forms.Values
			.Where(form => form.TenantId is null)
			.ToList();
		return Task.FromResult(forms);
	}

	public Task<FormVersion?> GetPublishedPublicVersionAsync(
		Guid formId,
		Guid versionId,
		CancellationToken cancellationToken)
	{
		var version = _forms.Values
			.Where(form => form.Id == formId)
			.Where(form => form.Status == FormStatus.Active)
			.SelectMany(form => form.Versions)
			.Where(item => item.Id == versionId)
			.Where(item => item.Status == FormVersionStatus.Published)
			.Where(item => item.AccessMode == FormAccessMode.Public)
			.SingleOrDefault();
		return Task.FromResult(version);
	}

	public Task SaveChangesAsync(CancellationToken cancellationToken)
	{
		return Task.CompletedTask;
	}
}
