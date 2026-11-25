using LateApexEarlySpeed.Json.Schema.Common.interfaces;
using LateApexEarlySpeed.Json.Schema.JInstance;
using System.Diagnostics.CodeAnalysis;

namespace LateApexEarlySpeed.Json.Schema.Common;

public abstract class NamedValidationNode : INamedValidationNode, IValidationNode
{
    [DisallowNull]
    public virtual string? Name { get; set; }

    public virtual ValidationResult Validate(JsonInstanceElement instance, JsonSchemaOptions options)
    {
        if (Name is not null)
        {
            options.ValidationPathStack.PushRelativeLocation(Name);
        }

        ValidationResult validationResult = ValidateCore(instance, options);

        if (Name is not null)
        {
            options.ValidationPathStack.PopRelativeLocation();
        }

        return validationResult;
    }

    ValidationResult INamedValidationNode.ValidateCoreInternal(JsonInstanceElement instance, JsonSchemaOptions options) => ValidateCore(instance, options);

    protected abstract ValidationResult ValidateCore(JsonInstanceElement instance, JsonSchemaOptions options);
}

internal interface INamedValidationNode
{
    [DisallowNull]
    string? Name { get; set; }
    ValidationResult ValidateCoreInternal(JsonInstanceElement instance, JsonSchemaOptions options);
}