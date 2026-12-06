using LateApexEarlySpeed.Json.Schema.Common;
using LateApexEarlySpeed.Json.Schema.JInstance;
using LateApexEarlySpeed.Json.Schema.JSchema.interfaces;

namespace LateApexEarlySpeed.Json.Schema.JSchema;

internal sealed class BooleanJsonSchemaDocument : BooleanJsonSchema, IJsonSchemaResource, IJsonSchemaDocument
{
    public new static BooleanJsonSchemaDocument True { get; } = new(JsonSchemaDocument.DefaultBaseUri, true);
    public new static BooleanJsonSchemaDocument False { get; } = new(JsonSchemaDocument.DefaultBaseUri, false);

    /// <summary>
    /// <inheritdoc cref="IJsonSchemaResource.BaseUri"/>
    /// </summary>
    public Uri BaseUri { get; }

    public bool RecursiveAnchorEnabled => false;

    public static BooleanJsonSchemaDocument Get(Uri baseUri, bool alwaysValid)
    {
        if (baseUri != JsonSchemaDocument.DefaultBaseUri)
        {
            return new BooleanJsonSchemaDocument(baseUri, alwaysValid);
        }

        return alwaysValid ? True : False;
    }

    private BooleanJsonSchemaDocument(Uri baseUri, bool alwaysValid) : base(alwaysValid)
    {
        string fragment = baseUri.Fragment;
        if ((!string.IsNullOrEmpty(fragment)) && fragment != "#")
        {
            throw new BadSchemaException("Retrieval/base URI of json schema document should not contain non-empty fragment.");
        }

        BaseUri = baseUri;
    }

    public override string? Name
    {
        get => base.Name;
        set => throw new NotSupportedException($"Setting the {nameof(Name)} property is not supported because of shared global cache properties '{nameof(True)}' and '{nameof(False)}' and also should not happen in current library implementation.");
    }

    public ValidationResult DoValidation(JsonInstanceElement instance, JsonSchemaOptions options)
    {
        // We need to push current json schema document into path stack here ONLY when this document is 'main' document.
        // For referenced documents, SchemaReferenceKeyword (or SchemaDynamicReferenceKeyword) will take action to push them into path stack.
        options.ValidationPathStack.PushReferencedSchema(this, BaseUri);
        ValidationResult validationResult = Validate(instance, options);
        options.ValidationPathStack.PopReferencedSchema();

        return validationResult;
    }

    public override ValidationResult Validate(JsonInstanceElement instance, JsonSchemaOptions options)
    {
        options.ValidationPathStack.PushSchemaResource(this);

        ValidationResult validationResult = base.Validate(instance, options);

        options.ValidationPathStack.PopSchemaResource();

        return validationResult;
    }
}