using FormPlatform.Modules.Forms.Contracts;

namespace FormPlatform.Modules.Forms.Application.Fields;

public sealed class FieldTypeCatalog(IFieldTypeRegistry registry) : IFieldTypeCatalog
{
    public IReadOnlyList<FieldTypeResponse> GetAll()
    {
        var fieldTypes = registry.GetAll()
            .Select(definition => new FieldTypeResponse(
                definition.Code,
                definition.DataType.ToString().ToLowerInvariant(),
                definition.ConfigVersion,
                definition.ConfigurationProperties.Select(property => new FieldConfigurationPropertyResponse(
                    property.Name,
                    property.DataType,
                    property.Required,
                    property.DefaultValue)).ToArray(),
                definition.DefaultConfiguration))
            .ToArray();

        return fieldTypes;
    }
}
