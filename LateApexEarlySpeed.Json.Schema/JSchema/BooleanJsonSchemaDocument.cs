using System.Diagnostics.CodeAnalysis;
using LateApexEarlySpeed.Json.Schema.Common;
using LateApexEarlySpeed.Json.Schema.JInstance;
using LateApexEarlySpeed.Json.Schema.JSchema.interfaces;

namespace LateApexEarlySpeed.Json.Schema.JSchema;

internal class BooleanJsonSchemaDocument : BooleanJsonSchema, IJsonSchemaResource, IJsonSchemaDocument
{
    public new static IJsonSchemaDocument True { get; } = new BooleanJsonSchemaDocument(true);
    public new static IJsonSchemaDocument False { get; } = new BooleanJsonSchemaDocument(false);

    private Uri? _baseUri;

    [DisallowNull]
    public Uri? BaseUri
    {
        get => _baseUri;
        set
        {
            string fragment = value.Fragment;
            if ((!string.IsNullOrEmpty(fragment)) && fragment != "#")
            {
                throw new BadSchemaException("Id of json schema resource should not contain non-empty fragment.");
            }

            _baseUri = value;
        }
    }

    public bool RecursiveAnchorEnabled => false;

    private BooleanJsonSchemaDocument(bool alwaysValid) : base(alwaysValid)
    {
    }

    public ValidationResult DoValidation(JsonInstanceElement instance, JsonSchemaOptions options)
    {
        return AlwaysValid ? ValidationResult.ValidResult : ValidationResult.SingleErrorFailedResult(new ValidationError(ResultCode.AlwaysFailedJsonSchema, options.GenerateErrorMessages ? ErrorMessage() : string.Empty, null, null, instance.Location));
    }

    public override ValidationResult Validate(JsonInstanceElement instance, JsonSchemaOptions options)
    {
        options.ValidationPathStack.PushSchemaResource(this);

        ValidationResult validationResult = base.Validate(instance, options);

        options.ValidationPathStack.PopSchemaResource();

        return validationResult;
    }
}