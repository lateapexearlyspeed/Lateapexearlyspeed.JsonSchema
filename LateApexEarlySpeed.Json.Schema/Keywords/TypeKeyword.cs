using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;
using LateApexEarlySpeed.Json.Schema.Common;
using LateApexEarlySpeed.Json.Schema.JInstance;
using LateApexEarlySpeed.Json.Schema.Keywords.JsonConverters;

namespace LateApexEarlySpeed.Json.Schema.Keywords;

[Keyword("type")]
[JsonConverter(typeof(TypeKeywordJsonConverter))]
internal class TypeKeyword : ValidationKeywordBase
{
    private readonly AllowedInstanceTypes _allowedInstanceTypes;

    public InstanceType[] InstanceTypes { get; }

    public TypeKeyword(params InstanceType[] instanceTypes)
    {
        _allowedInstanceTypes = new AllowedInstanceTypes(instanceTypes);

        InstanceTypes = instanceTypes;
    }

    protected override ValidationResult ValidateCore(JsonInstanceElement instance, JsonSchemaOptions options)
    {
        return _allowedInstanceTypes.IsValidType(instance.InternalJsonElement) 
            ? ValidationResult.ValidResult 
            : ValidationResult.SingleErrorFailedResult(new ValidationError(ResultCode.InvalidTokenKind, options.GenerateErrorMessages ? GetErrorMessage(instance.ValueKind) : string.Empty, options.ValidationPathStack, Name, instance.Location));
    }

    private string GetErrorMessage(JsonValueKind actualKind)
    {
        return $"Expected type(s): '{string.Join('|', InstanceTypes.Select(EnumHelper<InstanceType>.GetCachedStringName))}' but actual is '{EnumHelper<JsonValueKind>.GetCachedStringName(actualKind)}'";
    }
}

internal readonly struct AllowedInstanceTypes
{
    private readonly byte _instanceTypesBitMap;
    private readonly bool _allowIntegerType;

    public AllowedInstanceTypes(InstanceType[] instanceTypes)
    {
        foreach (InstanceType instanceType in instanceTypes)
        {
            switch (instanceType)
            {
                case InstanceType.Object:
                    _instanceTypesBitMap |= 0x1 << (int)JsonValueKind.Object;
                    break;
                case InstanceType.Array:
                    _instanceTypesBitMap |= 0x1 << (int)JsonValueKind.Array;
                    break;    
                case InstanceType.String:
                    _instanceTypesBitMap |= 0x1 << (int)JsonValueKind.String;
                    break;
                case InstanceType.Boolean:
                    _instanceTypesBitMap |= 0x1 << (int)JsonValueKind.True;
                    _instanceTypesBitMap |= 0x1 << (int)JsonValueKind.False;
                    break;
                case InstanceType.Number:
                    _instanceTypesBitMap |= 0x1 << (int)JsonValueKind.Number;
                    break;
                case InstanceType.Integer:
                    _allowIntegerType = true;
                    break;
                default:
                    Debug.Assert(instanceType == InstanceType.Null);
                    _instanceTypesBitMap |= 0x1 << (int)JsonValueKind.Null;
                    break;
            }
        }
    }

    public bool IsValidType(JsonElement instance)
    {
        if ((_instanceTypesBitMap & (0x1 << (int)instance.ValueKind)) != 0)
        {
            return true;
        }

        return _allowIntegerType && instance.IsIntegerTypeForJsonSchema();
    }
}

internal enum InstanceType
{
    Null,
    Boolean,
    Object,
    Array,
    Number,
    String,
    Integer
}