using FormPlatform.Application.Abstractions;
using FormPlatform.Application.Abstractions.Tenancy;
using FormPlatform.Modules.Forms.Application.Fields;
using FormPlatform.Modules.Forms.Application.Forms;
using FormPlatform.Modules.Forms.Application.Schema;
using FormPlatform.Modules.Forms.Contracts.Forms;
using FormPlatform.Modules.Forms.Domain.Forms;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace FormPlatform.Modules.Forms.UnitTests;

public sealed class ApplicationTests
{
    [Fact]
    public async Task Application_rejects_unresolved_tenant_before_repository_access()
    {
        var repository = new InMemoryRepository();
        var service = new FormsService(
            repository,
            new TestTenantContext(),
            new SystemClock(),
            CreateSchemaValidator(),
            NullLogger<FormsService>.Instance);

        var result = await service.CreateAsync(new("code", "name", null), CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("Tenant.Required", result.Error?.Code);
        Assert.Empty(repository.Forms);
    }

    [Fact]
    public async Task Platform_form_is_shared_until_each_tenant_publishes_its_own_customization()
    {
        const string schema = "{\"schemaVersion\":2,\"metadata\":{},\"pages\":[{\"id\":\"page-1\",\"title\":\"General\",\"sections\":[{\"id\":\"section-1\",\"title\":\"Details\",\"fields\":[{\"id\":\"field\",\"type\":\"standard.text\",\"name\":\"fullName\",\"label\":\"Full Name\",\"configVersion\":1,\"config\":{\"required\":true}}]}]}]}";
        var repository = new InMemoryRepository();
        var tenantAId = Guid.NewGuid();
        var tenantBId = Guid.NewGuid();
        var platformService = new FormsService(
            repository,
            new ResolvedTenantContext(tenantAId),
            new SystemClock(),
            CreateSchemaValidator(),
            NullLogger<FormsService>.Instance);

        var platformFormResult = await platformService.CreatePlatformAsync(
            new CreatePlatformFormRequest("service-a", "Service A", null, "labrator", "service-123"),
            CancellationToken.None);
        Assert.True(platformFormResult.IsSuccess);
        Assert.Null(platformFormResult.Value.TenantId);

        var platformVersionResult = await platformService.CreatePlatformVersionAsync(
            platformFormResult.Value.Id,
            schema,
            CancellationToken.None);
        Assert.True(platformVersionResult.IsSuccess);
        var publishBaseResult = await platformService.PublishPlatformVersionAsync(
            platformFormResult.Value.Id,
            platformVersionResult.Value.Id,
            CancellationToken.None);
        Assert.True(publishBaseResult.IsSuccess);

        var tenantAService = new FormsService(
            repository,
            new ResolvedTenantContext(tenantAId),
            new SystemClock(),
            CreateSchemaValidator(),
            NullLogger<FormsService>.Instance);
        var customizationResult = await tenantAService.CreateCustomizationAsync(
            platformFormResult.Value.Id,
            CancellationToken.None);
        Assert.True(customizationResult.IsSuccess);
        Assert.Equal(tenantAId, customizationResult.Value.TenantId);
        Assert.Equal(platformFormResult.Value.Id, customizationResult.Value.BaseFormId);

        var tenantBService = new FormsService(
            repository,
            new ResolvedTenantContext(tenantBId),
            new SystemClock(),
            CreateSchemaValidator(),
            NullLogger<FormsService>.Instance);
        var tenantBVersion = await tenantBService.GetRuntimeVersionByLocationAsync(
            "labrator",
            "service-123",
            CancellationToken.None);
        Assert.True(tenantBVersion.IsSuccess);
        Assert.Equal(platformFormResult.Value.Id, tenantBVersion.Value.FormId);

        var draftCustomizationVersion = repository.Forms
            .Single(form => form.Id == customizationResult.Value.Id)
            .Versions
            .Single();
        var publishCustomizationResult = await tenantAService.PublishAsync(
            customizationResult.Value.Id,
            draftCustomizationVersion.Id,
            CancellationToken.None);
        Assert.True(publishCustomizationResult.IsSuccess);

        var tenantAVersion = await tenantAService.GetRuntimeVersionByLocationAsync(
            "labrator",
            "service-123",
            CancellationToken.None);
        Assert.True(tenantAVersion.IsSuccess);
        Assert.Equal(customizationResult.Value.Id, tenantAVersion.Value.FormId);
        Assert.NotEqual(tenantBVersion.Value.FormId, tenantAVersion.Value.FormId);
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

    private sealed class ResolvedTenantContext(Guid tenantId) : ITenantContext
    {
        public Guid TenantId
        {
            get
            {
                return tenantId;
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
                return true;
            }
        }

        public TenantResolutionSource Source
        {
            get
            {
                return TenantResolutionSource.AuthenticatedIntegration;
            }
        }
    }

    private sealed class InMemoryRepository : IFormsRepository
    {
        public List<Form> Forms { get; } = [];
        public void AddVersion(FormVersion version) { }
        public void AddPlatformVersion(FormVersion version) { }
        public Task AddAsync(Form form, CancellationToken cancellationToken)
        {
            Forms.Add(form);
            return Task.CompletedTask;
        }
        public Task AddPlatformAsync(Form form, CancellationToken cancellationToken)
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

        public Task<IReadOnlyList<Form>> ListPlatformAsync(CancellationToken cancellationToken)
        {
            IReadOnlyList<Form> forms = Forms
                .Where(form => form.TenantId is null)
                .ToList();
            return Task.FromResult(forms);
        }

        public Task<Form?> GetPlatformAsync(Guid id, CancellationToken cancellationToken)
        {
            var form = Forms
                .Where(item => item.Id == id)
                .Where(item => item.TenantId is null)
                .SingleOrDefault();
            return Task.FromResult(form);
        }

        public Task<Form?> GetPlatformByLocationAsync(string @namespace, string locationKey, CancellationToken cancellationToken)
        {
            var form = Forms
                .Where(item => item.TenantId is null)
                .Where(item => item.Namespace == @namespace)
                .Where(item => item.LocationKey == locationKey)
                .SingleOrDefault();
            return Task.FromResult(form);
        }

        public Task<Form?> GetEffectiveAsync(Guid id, Guid tenantId, CancellationToken cancellationToken)
        {
            var own = Forms
                .Where(item => item.TenantId == tenantId)
                .Where(item => item.Id == id)
                .SingleOrDefault();
            if (own is not null)
            {
                return Task.FromResult<Form?>(own);
            }

            var platform = Forms
                .Where(item => item.TenantId is null)
                .Where(item => item.Id == id)
                .SingleOrDefault();
            var customization = Forms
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
            var customization = Forms
                .Where(item => item.TenantId == tenantId)
                .Where(item => item.Namespace == @namespace)
                .Where(item => item.LocationKey == locationKey)
                .SingleOrDefault();
            var platform = Forms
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
            var version = Forms
                .Where(form => form.Id == formId)
                .Where(form => form.TenantId is null || form.TenantId == tenantId)
                .SelectMany(form => form.Versions)
                .Where(item => item.Id == versionId)
                .SingleOrDefault();
            return Task.FromResult(version);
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
