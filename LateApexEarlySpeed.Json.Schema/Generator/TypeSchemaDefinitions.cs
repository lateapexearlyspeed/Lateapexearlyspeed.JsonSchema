using LateApexEarlySpeed.Json.Schema.JSchema;

namespace LateApexEarlySpeed.Json.Schema.Generator;

internal class TypeSchemaDefinitions
{
    private readonly Dictionary<string, BodyJsonSchemaResource> _schemaResourceDefinitions = new();

    public BodyJsonSchemaResource? GetSchemaDefinition(Type type)
    {
        return _schemaResourceDefinitions.GetValueOrDefault(GetDefName(type));
    }

    public void AddSchemaDefinition(Type type, BodyJsonSchemaResource schemaResource)
    {
        _schemaResourceDefinitions.TryAdd(GetDefName(type), schemaResource);
    }

    public Dictionary<string, BodyJsonSchemaResource> GetAll()
    {
        return _schemaResourceDefinitions;
    }

    public static string GetDefName(Type type)
    {
        return type.FullName!;
    }
}