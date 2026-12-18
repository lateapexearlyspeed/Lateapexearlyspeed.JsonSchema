using LateApexEarlySpeed.Json.Schema.Common;
using LateApexEarlySpeed.Json.Schema.Common.interfaces;
using LateApexEarlySpeed.Json.Schema.JInstance;
using LateApexEarlySpeed.Json.Schema.JSchema;
using LateApexEarlySpeed.Json.Schema.Keywords.interfaces;
using System.Diagnostics;
using System.Text.Json.Serialization;
using LateApexEarlySpeed.Json.Schema.JSchema.interfaces;
using LateApexEarlySpeed.Json.Schema.Keywords.JsonConverters;

namespace LateApexEarlySpeed.Json.Schema.Keywords;

[Keyword(Keyword)]
[JsonConverter(typeof(SchemaRecursiveReferenceKeywordJsonConverter))]
internal class SchemaRecursiveReferenceKeyword : ValidationKeywordBase, IReferenceKeyword
{
    public const string Keyword = "$recursiveRef";

    public const string Value = "#";

    private readonly SchemaReferenceKeyword _staticSchemaReferenceKeyword = new(new Uri(Value, UriKind.Relative));

    public Uri ParentResourceBaseUri
    {
        set => _staticSchemaReferenceKeyword.ParentResourceBaseUri = value;
    }

    protected override ValidationResult ValidateCore(JsonInstanceElement instance, JsonSchemaOptions options)
    {
        options.ThrowIfValidationTimeout();

        IJsonSchemaResource referencedSchemaResource = GetReferencedSchemaResource(options);

        if (!options.SchemaRecursionRecorder.TryPushRecord(referencedSchemaResource, instance.Location))
        {
            throw new InvalidOperationException($"Infinite recursion loop detected. Instance path: {instance.Location}");
        }

        options.ValidationPathStack.PushSchemaResource(referencedSchemaResource);
        
        Debug.Assert(referencedSchemaResource.BaseUri is not null);
        options.ValidationPathStack.PushReferencedSchema(referencedSchemaResource, referencedSchemaResource.BaseUri);

        ValidationResult validationResult = referencedSchemaResource.ValidateCore(instance, options);

        options.ValidationPathStack.PopReferencedSchema();
        options.ValidationPathStack.PopSchemaResource();
        options.SchemaRecursionRecorder.PopRecord();

        return validationResult;
    }

    private IJsonSchemaResource GetReferencedSchemaResource(JsonSchemaOptions options)
    {
        IJsonSchemaResource? staticReferencedSchemaResource = _staticSchemaReferenceKeyword.GetReferencedSchemaResource(options);
        
        Debug.Assert(staticReferencedSchemaResource is not null);

        if (!staticReferencedSchemaResource.RecursiveAnchorEnabled)
        {
            // Fall back to apply static reference way
            return staticReferencedSchemaResource;
        }

        // firstly, try to find specified recursive anchor in recursive schema resources path.
        // If cannot find out, then use the innermost subschema resource which enables specified recursive anchor.
        return options.ValidationPathStack.SchemaResourceStack.LastOrDefault(resource => resource.RecursiveAnchorEnabled) 
               ?? staticReferencedSchemaResource;
    }

    IReadOnlyCollection<string> IInfoEvaluator<string>.GetEvaluatedInfos(JsonInstanceElement instance, JsonSchemaOptions options)
    {
        return GetEvaluatedInfoInternal<string>(instance, options);
    }

    IReadOnlyCollection<int> IInfoEvaluator<int>.GetEvaluatedInfos(JsonInstanceElement instance, JsonSchemaOptions options)
    {
        return GetEvaluatedInfoInternal<int>(instance, options);
    }

    private IReadOnlyCollection<TValue> GetEvaluatedInfoInternal<TValue>(JsonInstanceElement instance, JsonSchemaOptions options)
    {
        IJsonSchemaResource referencedSchemaResource = GetReferencedSchemaResource(options);

        if (referencedSchemaResource is not BodyJsonSchemaResource bodySchemaResource)
        {
            Debug.Assert(referencedSchemaResource is BooleanJsonSchemaDocument);
            Debug.Assert(referencedSchemaResource is not IInfoEvaluator<TValue>);
            return Array.Empty<TValue>();
        }

        if (!options.SchemaRecursionRecorder.TryPushRecord(bodySchemaResource, instance.Location))
        {
            throw new InvalidOperationException($"Infinite recursion loop detected. Instance path: {instance.Location}");
        }

        options.ValidationPathStack.PushSchemaResource(bodySchemaResource);

        Debug.Assert(bodySchemaResource.BaseUri is not null);
        options.ValidationPathStack.PushReferencedSchema(bodySchemaResource, bodySchemaResource.BaseUri);

        IReadOnlyCollection<TValue> result;

        if (typeof(TValue) == typeof(string))
        {
            result = (IReadOnlyCollection<TValue>)bodySchemaResource.GetEvaluatedPropertiesInternal(instance, options);
        }
        else
        {
            Debug.Assert(typeof(TValue) == typeof(int));
            result = (IReadOnlyCollection<TValue>)bodySchemaResource.GetEvaluatedItemsInternal(instance, options);
        }

        options.ValidationPathStack.PopReferencedSchema();
        options.ValidationPathStack.PopSchemaResource();
        options.SchemaRecursionRecorder.PopRecord();

        return result;
    }

}