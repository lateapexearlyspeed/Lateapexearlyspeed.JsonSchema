using LateApexEarlySpeed.Json.Schema.Common;
using LateApexEarlySpeed.Json.Schema.Common.interfaces;
using LateApexEarlySpeed.Json.Schema.JInstance;
using LateApexEarlySpeed.Json.Schema.JSchema;
using LateApexEarlySpeed.Json.Schema.Keywords.interfaces;
using LateApexEarlySpeed.Json.Schema.Keywords.JsonConverters;
using System.Diagnostics;
using System.Text.Json.Serialization;
using LateApexEarlySpeed.Json.Schema.JSchema.interfaces;

namespace LateApexEarlySpeed.Json.Schema.Keywords;

[Keyword(Keyword)]
[JsonConverter(typeof(SchemaDynamicReferenceKeywordJsonConverter))]
internal class SchemaDynamicReferenceKeyword : ValidationKeywordBase, IReferenceKeyword
{
    public const string Keyword = "$dynamicRef";

    private Uri? _fullUriRef;
    private readonly SchemaReferenceKeyword _staticSchemaReferenceKeyword;

    public SchemaDynamicReferenceKeyword(Uri rawRefValue)
    {
        RawRefValue = rawRefValue;
        _staticSchemaReferenceKeyword = new SchemaReferenceKeyword(rawRefValue);
    }

    public Uri RawRefValue { get; }

    public Uri ParentResourceBaseUri
    {
        set
        {
            _fullUriRef = new Uri(value, RawRefValue);
            _staticSchemaReferenceKeyword.ParentResourceBaseUri = value;
        }
    }

    protected override ValidationResult ValidateCore(JsonInstanceElement instance, JsonSchemaOptions options)
    {
        options.ThrowIfValidationTimeout();

        (IJsonSchema subSchema, Uri subSchemaFullUriRef)? referencedSchemaInfo = GetReferencedSchema(options);
        if (!referencedSchemaInfo.HasValue)
        {
            throw new InvalidOperationException($"Cannot find schema for {Keyword}: {RawRefValue}");
        }

        IJsonSchema referencedSubSchema = referencedSchemaInfo.Value.subSchema;
        Uri subSchemaFullUriRef = referencedSchemaInfo.Value.subSchemaFullUriRef;

        if (!options.SchemaRecursionRecorder.TryPushRecord(referencedSubSchema, instance.Location))
        {
            throw new InvalidOperationException($"Infinite recursion loop detected. Instance path: {instance.Location}");
        }

        IJsonSchemaResource? referencedSchemaResource = GetReferencedSchemaResource(options);

        Debug.Assert(referencedSchemaResource is not null);
        options.ValidationPathStack.PushSchemaResource(referencedSchemaResource);
        options.ValidationPathStack.PushReferencedSchema(referencedSchemaResource, subSchemaFullUriRef);

        ValidationResult validationResult = referencedSubSchema.ValidateCore(instance, options);

        options.ValidationPathStack.PopReferencedSchema();
        options.ValidationPathStack.PopSchemaResource();
        options.SchemaRecursionRecorder.PopRecord();

        return validationResult;
    }

    private (IJsonSchema subSchema, Uri subSchemaFullUriRef)? GetReferencedSchema(JsonSchemaOptions options)
    {
        IJsonSchemaResource? staticReferencedSchemaResource = _staticSchemaReferenceKeyword.GetReferencedSchemaResource(options);
        if (staticReferencedSchemaResource is null)
        {
            return null;
        }

        Debug.Assert(_fullUriRef is not null);

        string dynamicAnchor = _fullUriRef.UnescapedFragmentWithoutNumberSign();
        BodyJsonSchema? innerMostSubSchema = staticReferencedSchemaResource.FindSubSchemaByDynamicAnchor(dynamicAnchor);
        if (innerMostSubSchema is null)
        {
            Debug.Assert(_staticSchemaReferenceKeyword.FullUriRef is not null);

            // Fall back to apply static reference way
            return _staticSchemaReferenceKeyword.TryGetReferencedSchema(options, out IJsonSchema? staticReferencedSchema, out _)
                ? (staticReferencedSchema, _staticSchemaReferenceKeyword.FullUriRef)
                : null;
        }

        foreach (IJsonSchemaResource resource in options.ValidationPathStack.SchemaResourceStack.Reverse())
        {
            BodyJsonSchema? subSchema = resource.FindSubSchemaByDynamicAnchor(dynamicAnchor);

            if (subSchema is not null)
            {
                Debug.Assert(resource.BaseUri is not null);

                return (subSchema, new UriBuilder(resource.BaseUri) { Fragment = _fullUriRef.Fragment }.Uri);
            }
        }

        // Cannot find specified dynamic anchor in dynamic schema resources path, so use the innermost subschema which contains specified dynamic anchor.
        Debug.Assert(staticReferencedSchemaResource.BaseUri is not null);
        return (innerMostSubSchema, new UriBuilder(staticReferencedSchemaResource.BaseUri) { Fragment = _fullUriRef.Fragment }.Uri);
    }

    private IJsonSchemaResource? GetReferencedSchemaResource(JsonSchemaOptions options)
    {
        IJsonSchemaResource? staticReferencedSchemaResource = _staticSchemaReferenceKeyword.GetReferencedSchemaResource(options);
        if (staticReferencedSchemaResource is null)
        {
            return null;
        }

        Debug.Assert(_fullUriRef is not null);

        string dynamicAnchor = _fullUriRef.UnescapedFragmentWithoutNumberSign();
        BodyJsonSchema? schema = staticReferencedSchemaResource.FindSubSchemaByDynamicAnchor(dynamicAnchor);
        if (schema is null)
        {
            return staticReferencedSchemaResource;
        }

        IJsonSchemaResource? schemaResource = options.ValidationPathStack.SchemaResourceStack
            .LastOrDefault(resource => resource.FindSubSchemaByDynamicAnchor(dynamicAnchor) is not null);
        return schemaResource ?? staticReferencedSchemaResource;
    }

    IReadOnlyCollection<string> IInfoEvaluator<string>.GetEvaluatedInfos(JsonInstanceElement instance, JsonSchemaOptions options)
    {
        return GetEvaluatedInfoInternal<IPropertyEvaluator, string>(instance, options);
    }

    IReadOnlyCollection<int> IInfoEvaluator<int>.GetEvaluatedInfos(JsonInstanceElement instance, JsonSchemaOptions options)
    {
        return GetEvaluatedInfoInternal<IItemEvaluator, int>(instance, options);
    }

    private IReadOnlyCollection<TValue> GetEvaluatedInfoInternal<TEvaluator, TValue>(JsonInstanceElement instance, JsonSchemaOptions options) where TEvaluator : IInfoEvaluator<TValue>
    {
        (IJsonSchema subSchema, Uri subSchemaFullUriRef)? referencedSchemaInfo = GetReferencedSchema(options);

        Debug.Assert(referencedSchemaInfo.HasValue);

        IJsonSchema referencedSubSchema = referencedSchemaInfo.Value.subSchema;
        Uri subSchemaFullUriRef = referencedSchemaInfo.Value.subSchemaFullUriRef;

        if (!options.SchemaRecursionRecorder.TryPushRecord(referencedSubSchema, instance.Location))
        {
            throw new InvalidOperationException($"Infinite recursion loop detected. Instance path: {instance.Location}");
        }

        IJsonSchemaResource? referencedSchemaResource = GetReferencedSchemaResource(options);

        Debug.Assert(referencedSchemaResource is not null);
        options.ValidationPathStack.PushSchemaResource(referencedSchemaResource);
        options.ValidationPathStack.PushReferencedSchema(referencedSchemaResource, subSchemaFullUriRef);

        IReadOnlyCollection<TValue> result;
        if (referencedSubSchema is TEvaluator evaluator)
        {
            if (referencedSubSchema is BodyJsonSchemaResource jsonSchemaResource)
            {
                if (typeof(TValue) == typeof(string))
                {
                    result = (IReadOnlyCollection<TValue>)jsonSchemaResource.GetEvaluatedPropertiesInternal(instance, options);
                }
                else
                {
                    Debug.Assert(typeof(TValue) == typeof(int));
                    result = (IReadOnlyCollection<TValue>)jsonSchemaResource.GetEvaluatedItemsInternal(instance, options);
                }
            }
            else
            {
                Debug.Assert(evaluator.GetType() == typeof(BooleanJsonSchema) || evaluator.GetType() == typeof(BodyJsonSchema));

                result = evaluator.GetEvaluatedInfos(instance, options);    
            }
        }
        else
        {
            result = Array.Empty<TValue>();
        }

        options.ValidationPathStack.PopReferencedSchema();
        options.ValidationPathStack.PopSchemaResource();
        options.SchemaRecursionRecorder.PopRecord();

        return result;
    }

}