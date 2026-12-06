using LateApexEarlySpeed.Json.Schema.Common;
using LateApexEarlySpeed.Json.Schema.Common.interfaces;
using LateApexEarlySpeed.Json.Schema.JInstance;
using LateApexEarlySpeed.Json.Schema.JSchema.interfaces;
using LateApexEarlySpeed.Json.Schema.Keywords;
using LateApexEarlySpeed.Json.Schema.Keywords.interfaces;

namespace LateApexEarlySpeed.Json.Schema.JSchema;

/// <summary>
/// Object form of <see cref="IJsonSchemaResource"/>: base class of <see cref="BodyJsonSchemaDocument"/> and <see cref="EmbeddedJsonSchemaResource"/>. It has common features of body typed json schema resource.
/// The boolean form of <see cref="IJsonSchemaResource"/> is <see cref="BooleanJsonSchemaDocument"/>.
/// </summary>
/// <remarks>It does not have to have an $id because <see cref="BodyJsonSchemaDocument"/> does not have to have it</remarks>
internal abstract class BodyJsonSchemaResource : BodyJsonSchema, IJsonSchemaResource, IInfoEvaluator<string>, IInfoEvaluator<int>
{
    protected BodyJsonSchemaResource(SchemaKeyword? schemaKeyword, IEnumerable<ValidationKeywordBase> keywords, IEnumerable<IAnnotationKeyword>? annotationKeywords, IEnumerable<ISchemaContainerValidationNode>? schemaContainerValidators, IEnumerable<IReferenceKeyword>? referenceKeywords, IPlainNameIdentifierKeyword? plainNameIdentifierKeyword, string? dynamicAnchor, bool recursiveAnchor, IEnumerable<(string name, DefsKeyword keyword)>? defsKeywords, IReadOnlyDictionary<string, ISchemaContainerElement>? potentialSchemaContainerElements, UnevaluatedKeywords unevaluatedKeywords)
        : base(keywords, annotationKeywords, schemaContainerValidators, referenceKeywords, plainNameIdentifierKeyword, dynamicAnchor, defsKeywords, potentialSchemaContainerElements, unevaluatedKeywords)
    {
        SchemaKeyword = schemaKeyword;
        RecursiveAnchor = recursiveAnchor;
    }

    public override SchemaKeyword? SchemaKeyword { get; }
    public bool RecursiveAnchor { get; }

    /// <summary>
    /// <inheritdoc cref="IJsonSchemaResource.BaseUri"/>
    /// </summary>
    public Uri? BaseUri { get; protected set; }
    
    public bool RecursiveAnchorEnabled => RecursiveAnchor;

    public override ValidationResult Validate(JsonInstanceElement instance, JsonSchemaOptions options)
    {
        options.ValidationPathStack.PushSchemaResource(this);

        ValidationResult validationResult = base.Validate(instance, options);

        options.ValidationPathStack.PopSchemaResource();

        return validationResult;
    }

    IReadOnlyCollection<string> IInfoEvaluator<string>.GetEvaluatedInfos(JsonInstanceElement instance, JsonSchemaOptions options)
    {
        options.ValidationPathStack.PushSchemaResource(this);

        IReadOnlyCollection<string> result = GetEvaluatedPropertiesInternal(instance, options);

        options.ValidationPathStack.PopSchemaResource();

        return result;
    }

    IReadOnlyCollection<int> IInfoEvaluator<int>.GetEvaluatedInfos(JsonInstanceElement instance, JsonSchemaOptions options)
    {
        options.ValidationPathStack.PushSchemaResource(this);

        IReadOnlyCollection<int> result = GetEvaluatedItemsInternal(instance, options);

        options.ValidationPathStack.PopSchemaResource();

        return result;
    }
}