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
    private static readonly Dictionary<InstanceType, JsonValueKind> InstanceTypeJsonKindMap = new()
    {
        { InstanceType.Object, JsonValueKind.Object },
        { InstanceType.Array, JsonValueKind.Array },
        { InstanceType.Null, JsonValueKind.Null },
        { InstanceType.Number, JsonValueKind.Number },
        { InstanceType.String, JsonValueKind.String }
    };

    private readonly byte _instanceTypesBitMap;
    private readonly bool _allowIntegerType;

    public InstanceType[] InstanceTypes { get; }

    public TypeKeyword(params InstanceType[] instanceTypes)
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
                case InstanceType.Number:
                    _instanceTypesBitMap |= 0x1 << (int)JsonValueKind.Number;
                    break;
                case InstanceType.Boolean:
                    _instanceTypesBitMap |= 0x1 << (int)JsonValueKind.True;
                    _instanceTypesBitMap |= 0x1 << (int)JsonValueKind.False;
                    break;
                case InstanceType.Null:
                    _instanceTypesBitMap |= 0x1 << (int)JsonValueKind.Null;
                    break;
            }
        }

        InstanceTypes = instanceTypes;
    }

    protected override ValidationResult ValidateCore(JsonInstanceElement instance, JsonSchemaOptions options)
    {
        Debug.Assert(InstanceTypes.Length != 0);

        foreach (InstanceType instanceType in InstanceTypes)
        {
            if (IsValidAgainstType(instance.InternalJsonElement, instanceType))
            {
                return ValidationResult.ValidResult;
            }
        }

        return ValidationResult.SingleErrorFailedResult(new ValidationError(ResultCode.InvalidTokenKind, options.GenerateErrorMessages ? GetErrorMessage(instance.ValueKind) : string.Empty, options.ValidationPathStack, Name, instance.Location));
    }

    private string GetErrorMessage(JsonValueKind actualKind)
    {
        return $"Expected type(s): '{string.Join('|', InstanceTypes.Select(EnumHelper<InstanceType>.GetCachedStringName))}' but actual is '{EnumHelper<JsonValueKind>.GetCachedStringName(actualKind)}'";
    }

    public static bool IsValidAgainstType(JsonElement instance, InstanceType expectedInstanceType)
    {
        switch (expectedInstanceType)
        {
            case InstanceType.Integer:
                return instance.IsIntegerTypeForJsonSchema();

            case InstanceType.Boolean:
                return instance.ValueKind == JsonValueKind.True || instance.ValueKind == JsonValueKind.False;

            default:
                return IsValidJsonKind(instance, expectedInstanceType);
        }
    }

    private static bool IsValidJsonKind(JsonElement instance, InstanceType expectedInstanceType)
    {
        return instance.ValueKind == InstanceTypeJsonKindMap[expectedInstanceType];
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