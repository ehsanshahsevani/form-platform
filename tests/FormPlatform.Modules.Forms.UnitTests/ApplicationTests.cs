using FormPlatform.Application.Abstractions;
using FormPlatform.Application.Abstractions.Tenancy;
using FormPlatform.Modules.Forms.Application.Fields;
using FormPlatform.Modules.Forms.Application.Forms;
using FormPlatform.Modules.Forms.Application.Schema;
using FormPlatform.Modules.Forms.Domain.Forms;
using Xunit;

namespace FormPlatform.Modules.Forms.UnitTests;

public sealed class ApplicationTests
{
    [Fact]
    public async Task Application_rejects_unresolved_tenant_before_repository_access()
    {
        var repository = new InMemoryRepository();
        var service = new FormsService(repository, new TestTenantContext(), new SystemClock(), CreateSchemaValidator());

        var result = await service.CreateAsync(new("code", "name", null), CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("Tenant.Required", result.Error?.Code);
        Assert.Empty(repository.Forms);
    }

    [Fact]
    public void Generic_result_rejects_null_success_values()
    {
        string? noValue = null;
        Assert.Throws<ArgumentNullException>(() => Result<string?>.Success(noValue));
    }

    [Fact]
    public void Failed_generic_result_cannot_be_read_as_a_success_value()
    {
        var result = Result<int>.Failure(new Error("Expected", "Expected failure."));
        Assert.Throws<InvalidOperationException>(() => _ = result.Value);
    }

    [Fact]
    public void Result_rejects_empty_errors()
    {
        Assert.Throws<ArgumentException>(() => Result.Failure(new Error(string.Empty, "Missing code.")));
        Assert.Throws<ArgumentException>(() => Result<string>.Failure(new Error("MissingDescription", " ")));
    }

    private sealed class TestTenantContext : ITenantContext
    {
        public Guid TenantId
        {
            get
            {
                return Guid.Empty;
            }
        }

        public Guid? UserId
        {
            get
            {
                return null;
            }
        }

        public bool IsResolved
        {
            get
            {
                return false;
            }
        }

        public TenantResolutionSource Source
        {
            get
            {
                return TenantResolutionSource.None;
            }
        }
    }

    private sealed class InMemoryRepository : IFormsRepository
    {
        public List<Form> Forms { get; } = [];
        public void AddVersion(FormVersion version) { }
        public Task AddAsync(Form form, CancellationToken cancellationToken)
        {
            Forms.Add(form);
            return Task.CompletedTask;
        }
        public Task<Form?> GetAsync(Guid id, Guid tenantId, CancellationToken cancellationToken)
        {
            var form = Forms
                .Where(item => item.Id == id)
                .Where(item => item.TenantId == tenantId)
                .SingleOrDefault();
            return Task.FromResult(form);
        }

        public Task<IReadOnlyList<Form>> ListAsync(Guid tenantId, CancellationToken cancellationToken)
        {
            var forms = Forms
                .Where(form => form.TenantId == tenantId)
                .ToList();
            return Task.FromResult<IReadOnlyList<Form>>(forms);
        }

        public Task<FormVersion?> GetPublishedPublicVersionAsync(
            Guid formId,
            Guid versionId,
            CancellationToken cancellationToken)
        {
            var version = Forms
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

    private static IFormSchemaValidator CreateSchemaValidator()
    {
        var definitions = new IFieldTypeDefinition[] { new TextFieldTypeDefinition(), new NumberFieldTypeDefinition() };
        return new FormSchemaValidator(new FieldTypeRegistry(definitions), new FormSchemaSerializer(), new LegacySchemaMigrator());
    }
}
