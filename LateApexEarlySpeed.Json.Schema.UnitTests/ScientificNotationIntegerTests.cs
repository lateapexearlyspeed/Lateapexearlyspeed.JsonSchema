using System.Buffers;
using System.Text;
using System.Text.Json;
using LateApexEarlySpeed.Json.Schema.Common;
using LateApexEarlySpeed.Json.Schema.Fast;
using LateApexEarlySpeed.Json.Schema.JInstance;
using LateApexEarlySpeed.Json.Schema.Keywords;
using Xunit;

namespace LateApexEarlySpeed.Json.Schema.UnitTests;

public class ScientificNotationIntegerTests
{
    private static readonly JsonValidator IntegerValidator = new("""{"type": "integer"}""");
    private static readonly FastTypeKeyword FastIntegerKeyword = new(new[] { InstanceType.Integer });

    public static TheoryData<string, bool, bool, long?, ulong?> IntegerCases => new()
    {
        // Issue #108 cases
        { "1e-1", false, false, null, null },
        { "1E-2", false, false, null, null },
        { "1.0e0", true, true, 1L, 1UL },
        { "1.5e1", true, true, 15L, 15UL },

        // Trailing-zero and fractional exponent cases
        { "1.50e1", true, true, 15L, 15UL },
        { "1.5e0", false, false, null, null },
        { "1.05e1", false, false, null, null },
        { "1.05e2", true, true, 105L, 105UL },
        { "100e-2", true, true, 1L, 1UL },
        { "100e-3", false, false, null, null },
        { "-100.00e-2", true, true, -1L, null },

        // Decimal-rounding and underflow bypass controls
        { "1.00000000000000000000000000001e0", false, false, null, null },
        { "1e-40", false, false, null, null },

        // Zero-padded exponents
        { "1.05e+000000000000000000001", false, false, null, null },
        { "100e-000000000000000000002", true, true, 1L, 1UL },

        // Extreme-exponent zeros
        { "0e-5", true, true, 0L, 0UL },
        { "-0.0e-99999999999999999999", true, true, 0L, 0UL },
        { "0e9999", true, true, 0L, 0UL },

        // Overflowing exponents
        { "1e99999999999999999999", true, false, null, null },
        { "1e-99999999999999999999", false, false, null, null },

        // 64-bit boundaries
        { "18446744073709551616", true, false, null, null },
        { "-9223372036854775809", true, false, null, null },
        { "1.8446744073709551615e19", true, true, null, ulong.MaxValue },
        { "1.8446744073709551616e19", true, false, null, null },
        { "-9.223372036854775808e18", true, true, long.MinValue, null },
        { "-9.223372036854775809e18", true, false, null, null },
        { "9.223372036854775807e18", true, true, long.MaxValue, 9223372036854775807UL },
        { "9.223372036854775808e18", true, true, null, 9223372036854775808UL },

        // Regression controls (plain integers and decimals without exponent)
        { "0", true, true, 0L, 0UL },
        { "-0", true, true, 0L, 0UL },
        { "42", true, true, 42L, 42UL },
        { "-42", true, true, -42L, null },
        { "-1", true, true, -1L, null },
        { "1.0", true, true, 1L, 1UL },
        { "1.5", false, false, null, null },
        { "1.00000000000000000000000000001", false, false, null, null }
    };

    [Theory]
    [MemberData(nameof(IntegerCases))]
    public void IntegerClassificationAndExtraction_MatchesMathematicalIntegralityAnd64BitBounds(
        string jsonNumber,
        bool expectedUnboundedInteger,
        bool expectedBoundedInteger,
        long? expectedInt64,
        ulong? expectedUInt64)
    {
        using JsonDocument doc = JsonDocument.Parse(jsonNumber);
        JsonElement element = doc.RootElement;
        JsonInstanceElement instance = new(element, LinkedListBasedImmutableJsonPointer.Empty);

        Assert.Equal(expectedUnboundedInteger, JsonElementExtensions.IsIntegerOrZeroDecimalNumber(Encoding.UTF8.GetBytes(jsonNumber)));
        Assert.Equal(expectedUnboundedInteger, element.IsIntegerOrZeroDecimalNumber());
        Assert.Equal(expectedBoundedInteger, element.IsIntegerTypeForJsonSchema());
        Assert.Equal(expectedBoundedInteger, IntegerValidator.Validate(jsonNumber).IsValid);
        Assert.Equal(expectedBoundedInteger, FastIntegerKeyword.Validate(element));

        bool actualInt64Success = instance.TryGetInt64ForJsonSchema(out long actualInt64);
        Assert.Equal(expectedInt64.HasValue, actualInt64Success);
        Assert.Equal(expectedInt64 ?? default, actualInt64);

        bool actualUInt64Success = instance.TryGetUInt64ForJsonSchema(out ulong actualUInt64);
        Assert.Equal(expectedUInt64.HasValue, actualUInt64Success);
        Assert.Equal(expectedUInt64 ?? default, actualUInt64);
    }

    [Theory]
    [InlineData("\"1\"")]
    [InlineData("true")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("[]")]
    public void NonNumberElements_AreRejectedByIntegerChecks(string json)
    {
        using JsonDocument doc = JsonDocument.Parse(json);
        JsonElement element = doc.RootElement;

        Assert.False(element.IsIntegerOrZeroDecimalNumber());
        Assert.False(element.IsIntegerTypeForJsonSchema());
        Assert.False(IntegerValidator.Validate(json).IsValid);
        Assert.False(FastIntegerKeyword.Validate(element));
    }

    [Fact]
    public void EmptySpan_IsRejectedByRawIntegralityPredicate()
    {
        Assert.False(JsonElementExtensions.IsIntegerOrZeroDecimalNumber(ReadOnlySpan<byte>.Empty));
    }

    [Theory]
    [InlineData("""{"const": 0}""", "1e-1", false)]
    [InlineData("""{"const": 0}""", "1E-2", false)]
    [InlineData("""{"const": 0}""", "0e-5", true)]
    [InlineData("""{"const": 0}""", "-0.0e-99999999999999999999", true)]
    [InlineData("""{"const": 0}""", "0e9999", true)]
    [InlineData("""{"const": 15}""", "1.5e1", true)]
    [InlineData("""{"const": 15}""", "1.50e1", true)]
    [InlineData("""{"const": 15}""", "1.5e0", false)]
    [InlineData("""{"const": 18446744073709551615}""", "1.8446744073709551615e19", true)]
    [InlineData("""{"const": 18446744073709551615}""", "1.8446744073709551616e19", false)]
    [InlineData("""{"const": -9223372036854775808}""", "-9.223372036854775808e18", true)]
    [InlineData("""{"const": -9223372036854775808}""", "-9.223372036854775809e18", false)]
    public void ConstEquivalence_HandlesScientificNotationIntegersAndFractions(
        string schema,
        string instance,
        bool expectedValid)
    {
        JsonValidator validator = new(schema);
        Assert.Equal(expectedValid, validator.Validate(instance).IsValid);
    }

    public static TheoryData<string, uint?> UInt32SchemaReaderCases => new()
    {
        // Scientific notation integers
        { "1e2", 100u },
        { "1.5e1", 15u },
        { "4.294967295e9", uint.MaxValue },
        { "0e-5", 0u },
        { "-0", 0u },
        { "-0.0e-5", 0u },
        { "100e-2", 1u },
        { "1.05e2", 105u },

        // Scientific notation non-integers and decimal-only bypass controls
        { "1E-1", null },
        { "1e-1", null },
        { "100e-3", null },
        { "1.05e1", null },
        { "1.00000000000000000000000000001e0", null },
        { "1e-40", null },

        // Negative and out-of-range uint bounds
        { "-1", null },
        { "-1.0e2", null },
        { "4.294967296e9", null },
        { "4294967296E0", null },
        { "4294967296", null },
        { "1e99999999999999999999", null },

        // Regression controls
        { "0", 0u },
        { "42", 42u },
        { "4294967295", uint.MaxValue },
        { "1.0", 1u },
        { "1.5", null }
    };

    [Theory]
    [MemberData(nameof(UInt32SchemaReaderCases))]
    public void TryGetUInt32ForJsonSchema_ContiguousSpan_ExtractsExactUInt32OrReturnsDefault(
        string jsonNumber,
        uint? expectedValue)
    {
        Utf8JsonReader reader = new(Encoding.UTF8.GetBytes(jsonNumber));
        Assert.True(reader.Read());
        Assert.False(reader.HasValueSequence);

        bool actualSuccess = reader.TryGetUInt32ForJsonSchema(out uint actualValue);

        Assert.Equal(expectedValue.HasValue, actualSuccess);
        Assert.Equal(expectedValue ?? default, actualValue);
    }

    [Theory]
    [InlineData("1.5E", "+1", true, 15u)]
    [InlineData("1E", "-1", false, 0u)]
    public void TryGetUInt32ForJsonSchema_SegmentedSequence_ExtractsExactUInt32OrReturnsDefault(
        string firstSegment,
        string secondSegment,
        bool expectedSuccess,
        uint expectedValue)
    {
        ReadOnlySequence<byte> sequence = CreateTwoSegmentSequence(firstSegment, secondSegment);
        Utf8JsonReader reader = new(sequence);
        Assert.True(reader.Read());
        Assert.True(reader.HasValueSequence);

        bool actualSuccess = reader.TryGetUInt32ForJsonSchema(out uint actualValue);

        Assert.Equal(expectedSuccess, actualSuccess);
        Assert.Equal(expectedSuccess ? expectedValue : default, actualValue);
    }

    [Theory]
    [InlineData("\"abc\"")]
    [InlineData("null")]
    [InlineData("true")]
    [InlineData("{}")]
    [InlineData("[]")]
    public void TryGetUInt32ForJsonSchema_NonNumberToken_ReturnsFalseAndDefaultWithoutThrowing(string json)
    {
        Utf8JsonReader reader = new(Encoding.UTF8.GetBytes(json));
        Assert.True(reader.Read());

        bool actualSuccess = reader.TryGetUInt32ForJsonSchema(out uint actualValue);

        Assert.False(actualSuccess);
        Assert.Equal(default, actualValue);
    }

    [Theory]
    [InlineData("""{"minLength": 1e1}""", "\"123456789\"", false)]
    [InlineData("""{"minLength": 1e1}""", "\"1234567890\"", true)]
    [InlineData("""{"maxLength": 1.5e1}""", "\"123456789012345\"", true)]
    [InlineData("""{"maxLength": 1.5e1}""", "\"1234567890123456\"", false)]
    [InlineData("""{"contains": true, "minContains": 2e0}""", "[1]", false)]
    [InlineData("""{"contains": true, "minContains": 2e0}""", "[1, 2]", true)]
    public void SchemaKeywordUInt32_ValidScientificNotationIntegers_ValidateInstances(
        string schema,
        string instance,
        bool expectedValid)
    {
        JsonValidator validator = new(schema);
        Assert.Equal(expectedValid, validator.Validate(instance).IsValid);
    }

    [Theory]
    [InlineData("""{"minLength": 1E-1}""")]
    [InlineData("""{"maxLength": 1e-1}""")]
    [InlineData("""{"contains": true, "minContains": 4294967296E0}""")]
    public void SchemaKeywordUInt32_InvalidScientificNotationOrOverflow_ThrowsJsonException(string schema)
    {
        Assert.Throws<JsonException>(() => new JsonValidator(schema));
    }

    private static ReadOnlySequence<byte> CreateTwoSegmentSequence(string first, string second)
    {
        byte[] firstBytes = Encoding.UTF8.GetBytes(first);
        byte[] secondBytes = Encoding.UTF8.GetBytes(second);

        MemorySegment start = new(firstBytes);
        MemorySegment end = start.Append(secondBytes);

        return new ReadOnlySequence<byte>(start, 0, end, end.Memory.Length);
    }

    private sealed class MemorySegment : ReadOnlySequenceSegment<byte>
    {
        public MemorySegment(ReadOnlyMemory<byte> memory)
        {
            Memory = memory;
        }

        public MemorySegment Append(ReadOnlyMemory<byte> memory)
        {
            MemorySegment next = new(memory)
            {
                RunningIndex = RunningIndex + Memory.Length
            };
            Next = next;
            return next;
        }
    }
}
