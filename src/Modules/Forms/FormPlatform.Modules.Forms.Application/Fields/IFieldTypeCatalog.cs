using FormPlatform.Modules.Forms.Contracts;

namespace FormPlatform.Modules.Forms.Application.Fields;

public interface IFieldTypeCatalog
{
	IReadOnlyList<FieldTypeResponse> GetAll();
}
