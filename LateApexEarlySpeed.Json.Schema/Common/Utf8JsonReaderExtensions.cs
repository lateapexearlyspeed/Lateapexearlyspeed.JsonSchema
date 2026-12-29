using System.Buffers;
using System.Text.Json;
using LateApexEarlySpeed.Json.Schema.JInstance;

namespace LateApexEarlySpeed.Json.Schema.Common;

internal static class Utf8JsonReaderExtensions
{
    public static bool TryGetUInt32ForJsonSchema(this Utf8JsonReader reader, out uint value)
    {
        if (reader.TokenType != JsonTokenType.Number)
        {
            value = default;
            return false;
        }

        if (reader.TryGetUInt32(out value))
        {
            return true;
        }

        ReadOnlySpan<byte> span;

        if (reader.HasValueSequence)
        {
            byte[] buffer = new byte[reader.ValueSequence.Length];
            reader.ValueSequence.CopyTo(buffer);

            span = buffer;
        }
        else
        {
            span = reader.ValueSpan;
        }

        if (!JsonElementExtensions.IsIntegerOrZeroDecimalNumber(span))
        {
            value = default;
            return false;
        }

        if (reader.TryGetDecimal(out decimal decimalValue) && decimalValue >= uint.MinValue && decimalValue <= uint.MaxValue)
        {
            value = (uint)decimalValue;
            return true;
        }

        value = default;
        return false;
    }

    /// <summary>
    /// This method will check the numeric range and convert to corresponding type. The matching order is: long -> ulong -> decimal -> double.
    /// This method will ensure one parameter will be set as <see cref="Nullable{T}.HasValue"/> unless exception thrown.
    /// </summary>
    public static void GetNumericValue(this Utf8JsonReader reader, out long? longValue, out ulong? unsignedLongValue, out decimal? decimalValue, out double? doubleValue)
    {
        if (reader.TryGetInt64(out long tmpLong))
        {
            longValue = tmpLong;
            
            unsignedLongValue = null;
            decimalValue = null;
            doubleValue = null;
            return;
        }

        if (reader.TryGetUInt64(out ulong tmpULong))
        {
            unsignedLongValue = tmpULong;

            longValue = null;
            decimalValue = null;
            doubleValue = null;
            return;
        }

        if (reader.TryGetDecimal(out decimal tmpDecimal))
        {
            decimalValue = tmpDecimal;

            longValue = null;
            unsignedLongValue = null;
            doubleValue = null;
            return;
        }

        doubleValue = reader.GetDouble();
        
        longValue = null;
        unsignedLongValue = null;
        decimalValue = null;
    }

    /// <summary>
    /// Skips the current JSON value using <see cref="Utf8JsonReader.TrySkip"/> so converter code can tolerate
    /// readers whose <see cref="Utf8JsonReader.IsFinalBlock"/> is <see langword="false"/>.
    /// see: https://stackoverflow.com/questions/63038334/how-do-i-handle-partial-json-in-a-jsonconverter-while-using-deserializeasync-on
    /// </summary>
    /// <param name="reader">The reader positioned on the JSON value to skip.</param>
    /// <exception cref="JsonException">
    /// Thrown when the current value cannot be skipped because the reader does not contain enough data.
    /// </exception>
    public static void HandleFinalBlockAndSkip(this ref Utf8JsonReader reader)
    {
        if (!reader.TrySkip())
        {
            throw new JsonException("there was not enough data for the children to be skipped.");
        }
    }
}