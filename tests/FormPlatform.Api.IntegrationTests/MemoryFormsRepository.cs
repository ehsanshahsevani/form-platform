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

	public void AddVersion(FormVersion version)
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

	public Task<IReadOnlyList<Form>> ListAsync(Guid tenantId, CancellationToken cancellationToken)
	{
		var forms = _forms.Values
			.Where(form => form.TenantId == tenantId)
			.ToList();
		return Task.FromResult<IReadOnlyList<Form>>(forms);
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
