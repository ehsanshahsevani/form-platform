namespace FormPlatform.Modules.Forms.Application.Fields;

public interface IFieldTypeRegistry
{
	bool TryGet(string fieldType, out IFieldTypeDefinition? definition);
	IReadOnlyCollection<IFieldTypeDefinition> GetAll();
}
