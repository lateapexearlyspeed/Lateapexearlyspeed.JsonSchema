using System.Diagnostics;
using System.Text.Json;
using LateApexEarlySpeed.Json.Schema.Common;
using LateApexEarlySpeed.Json.Schema.JSchema.interfaces;

namespace LateApexEarlySpeed.Json.Schema.JSchema;

internal static class JsonSchemaDocument
{
    public static Uri DefaultBaseUri { get; } = new("http://lateapexearlyspeed");

    public static IJsonSchemaDocument CreateDocAndUpdateGlobalResourceRegistry(ReadOnlySpan<char> schema, SchemaResourceRegistry globalSchemaResourceRegistry, JsonValidatorOptions options, Uri? retrievalUri)
    {
        JsonSerializerOptions jsonSerializerOptions = new JsonSchemaDeserializerContext(options, options.DefaultDialect).ToJsonSerializerOptions();

        IJsonSchemaDocument doc = JsonSerializer.Deserialize<IJsonSchemaDocument>(schema, jsonSerializerOptions)!;

        UpdateDocWithGlobalResourceRegistry(ref doc, globalSchemaResourceRegistry, retrievalUri, options);

        return doc;
    }

    public static IJsonSchemaDocument CreateDocAndUpdateGlobalResourceRegistry(Stream utf8Schema, SchemaResourceRegistry globalSchemaResourceRegistry, JsonValidatorOptions options, Uri? retrievalUri)
    {
        JsonSerializerOptions jsonSerializerOptions = new JsonSchemaDeserializerContext(options, options.DefaultDialect).ToJsonSerializerOptions();

        IJsonSchemaDocument doc = JsonSerializer.Deserialize<IJsonSchemaDocument>(utf8Schema, jsonSerializerOptions)!;

        UpdateDocWithGlobalResourceRegistry(ref doc, globalSchemaResourceRegistry, retrievalUri, options);

        return doc;
    }

    public static IJsonSchemaDocument CreateDocAndUpdateGlobalResourceRegistry(JsonElement schema, SchemaResourceRegistry globalSchemaResourceRegistry, JsonValidatorOptions options, Uri? retrievalUri)
    {
        JsonSerializerOptions jsonSerializerOptions = new JsonSchemaDeserializerContext(options, options.DefaultDialect).ToJsonSerializerOptions();

        IJsonSchemaDocument doc = schema.Deserialize<IJsonSchemaDocument>(jsonSerializerOptions)!;

        UpdateDocWithGlobalResourceRegistry(ref doc, globalSchemaResourceRegistry, retrievalUri, options);

        return doc;
    }

    private static void UpdateDocWithGlobalResourceRegistry(ref IJsonSchemaDocument doc, SchemaResourceRegistry globalSchemaResourceRegistry, Uri? retrievalUri, JsonValidatorOptions options)
    {
        if (doc is BodyJsonSchemaDocument bodyDoc)
        {
            UpdateBodyDocWithGlobalResourceRegistry(bodyDoc, globalSchemaResourceRegistry, retrievalUri, options);
        }
        else
        {
            Debug.Assert(doc is BooleanJsonSchemaDocument);

            if (retrievalUri is not null)
            {
                BooleanJsonSchemaDocument origBooleanDoc = (BooleanJsonSchemaDocument)doc;
                BooleanJsonSchemaDocument newBooleanDoc = BooleanJsonSchemaDocument.Get(retrievalUri, origBooleanDoc.AlwaysValid);
                globalSchemaResourceRegistry.AddSchemaResource(retrievalUri, newBooleanDoc);
                
                doc = newBooleanDoc;
            }
        }
    }

    public static void UpdateBodyDocWithGlobalResourceRegistry(BodyJsonSchemaDocument schemaDoc, SchemaResourceRegistry globalSchemaResourceRegistry, Uri? retrievalUri, JsonValidatorOptions options)
    {
        if (options.IgnoreResourceIdInUnknownKeyword)
        {
            schemaDoc.RemoveIdFromAllInvalidKeywordPropertiesRecursively();
        }

        schemaDoc.MakeAllIdentifierAndReferenceBeFullUri(retrievalUri ?? DefaultBaseUri);

        if (retrievalUri is not null && retrievalUri != schemaDoc.BaseUri)
        {
            schemaDoc.LocalSchemaResourceRegistry.AddSchemaResource(retrievalUri, schemaDoc);
        }

        globalSchemaResourceRegistry.AddSchemaResourcesFromRegistry(schemaDoc.LocalSchemaResourceRegistry);

        schemaDoc.GlobalSchemaResourceRegistry = globalSchemaResourceRegistry;
    }
}