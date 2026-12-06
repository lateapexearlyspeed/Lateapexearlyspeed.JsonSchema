using LateApexEarlySpeed.Json.Schema.Common;
using LateApexEarlySpeed.Json.Schema.Common.interfaces;

namespace LateApexEarlySpeed.Json.Schema.JSchema.interfaces;

internal interface IJsonSchemaResource : IJsonSchema
{
    /// <summary>
    /// Base uri of current schema resource, must be absolute uri
    /// </summary>
    Uri? BaseUri { get; }
    bool RecursiveAnchorEnabled { get; }
}

internal static class JsonSchemaResourceExtensions
{
    public static JsonSchema? FindSubSchemaByJsonPointer(this IJsonSchemaResource schemaResource, string jsonPointerPath)
    {
        LinkedListBasedImmutableJsonPointer? jsonPointer = LinkedListBasedImmutableJsonPointer.Create(jsonPointerPath);
        if (jsonPointer is null)
        {
            return null;
        }

        ISchemaContainerElement? currentElement = schemaResource;

        foreach (string refToken in jsonPointer)
        {
            currentElement = currentElement.GetSubElement(refToken);
            if (currentElement is null)
            {
                return null;
            }
        }

        return currentElement.IsSchemaType ? currentElement.GetSchema() : null;
    }

    public static BodyJsonSchema? FindSubSchemaByPlainNameIdentifier(this IJsonSchemaResource schemaResource, string plainNameIdentifier)
    {
        return FindBodySubSchemaByFilter(schemaResource, bodySchema => bodySchema.PlainNameIdentifierKeyword is not null && bodySchema.PlainNameIdentifierKeyword.Identifier == plainNameIdentifier);
    }

    public static BodyJsonSchema? FindSubSchemaByDynamicAnchor(this IJsonSchemaResource schemaResource, string anchorName)
    {
        return FindBodySubSchemaByFilter(schemaResource, bodySchema => bodySchema.DynamicAnchor == anchorName);
    }

    private static BodyJsonSchema? FindBodySubSchemaByFilter(ISchemaContainerElement schemaContainer, Func<BodyJsonSchema, bool> predicate)
    {
        if (schemaContainer is BodyJsonSchema currentSchema && predicate(currentSchema))
        {
            return currentSchema;
        }

        foreach (ISchemaContainerElement childElement in schemaContainer.EnumerateElements())
        {
            // Based on json schema test suite, we should not find subschema from another sub schema resource (with $id), so skip schema resource type 'EmbeddedJsonSchemaResource'.
            if (childElement is EmbeddedJsonSchemaResource)
            {
                continue;
            }

            BodyJsonSchema? subSchema = FindBodySubSchemaByFilter(childElement, predicate);
            if (subSchema is not null)
            {
                return subSchema;
            }
        }

        return null;
    }
}