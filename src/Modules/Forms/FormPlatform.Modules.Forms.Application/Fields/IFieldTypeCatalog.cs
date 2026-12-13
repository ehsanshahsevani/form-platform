using FormPlatform.Modules.Forms.Contracts.Forms;

namespace FormPlatform.Modules.Forms.Application.Fields;

public interface IFieldTypeCatalog
{
	IReadOnlyList<FieldTypeResponse> GetAll();
}
