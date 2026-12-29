using System.Buffers.Text;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace LateApexEarlySpeed.Json.Schema.JInstance;

internal static class JsonElementExtensions
{
    /// <summary>
    /// Check if can convert to long or ulong range (consider zero decimal)
    /// </summary>
    public static bool IsIntegerTypeForJsonSchema(this JsonElement instance)
    {
        if (instance.ValueKind != JsonValueKind.Number)
        {
            return false;
        }

        if (instance.TryGetInt64(out _))
        {
            return true;
        }

        if (!IsIntegerOrZeroDecimalNumber(JsonMarshal.GetRawUtf8Value(instance)))
        {
            return false;
        }

        return instance.TryGetDecimal(out decimal value) && value >= long.MinValue && value <= ulong.MaxValue;
    }

    /// <summary>
    /// Check if value is integer (consider zero decimal), without checking actual numeric range.
    /// </summary>
    public static bool IsIntegerOrZeroDecimalNumber(this JsonElement instance)
    {
        if (instance.ValueKind != JsonValueKind.Number)
        {
            return false;
        }

        if (instance.TryGetInt64(out _))
        {
            return true;
        }

        return IsIntegerOrZeroDecimalNumber(JsonMarshal.GetRawUtf8Value(instance));
    }

    internal static bool IsIntegerOrZeroDecimalNumber(ReadOnlySpan<byte> rawBytes)
    {
        if (rawBytes.IsEmpty)
        {
            return false;
        }

        if (rawBytes[0] == (byte)'-')
        {
            rawBytes = rawBytes.Slice(1);
        }

        int expIdx = rawBytes.IndexOfAny((byte)'e', (byte)'E');
        ReadOnlySpan<byte> significand = expIdx == -1 ? rawBytes : rawBytes.Slice(0, expIdx);
        ReadOnlySpan<byte> expSpan = expIdx == -1 ? ReadOnlySpan<byte>.Empty : rawBytes.Slice(expIdx + 1);

        int dotIdx = significand.IndexOf((byte)'.');
        ReadOnlySpan<byte> intSpan = dotIdx == -1 ? significand : significand.Slice(0, dotIdx);
        ReadOnlySpan<byte> fracSpan = dotIdx == -1 ? ReadOnlySpan<byte>.Empty : significand.Slice(dotIdx + 1);

        int lastNonZeroFracIdx = -1;
        for (int i = fracSpan.Length - 1; i >= 0; i--)
        {
            if (fracSpan[i] != (byte)'0')
            {
                lastNonZeroFracIdx = i;
                break;
            }
        }

        if (expSpan.IsEmpty)
        {
            return lastNonZeroFracIdx == -1;
        }

        int requiredExp;
        if (lastNonZeroFracIdx != -1)
        {
            requiredExp = lastNonZeroFracIdx + 1;
        }
        else
        {
            int lastNonZeroIntIdx = -1;
            for (int i = intSpan.Length - 1; i >= 0; i--)
            {
                if (intSpan[i] != (byte)'0')
                {
                    lastNonZeroIntIdx = i;
                    break;
                }
            }

            if (lastNonZeroIntIdx == -1)
            {
                return true;
            }

            int trailingZerosInInt = intSpan.Length - 1 - lastNonZeroIntIdx;
            requiredExp = -trailingZerosInInt;
        }

        if (Utf8Parser.TryParse(expSpan, out int exp, out _))
        {
            return exp >= requiredExp;
        }

        // Valid RFC 8259 exponent overflowed int32: positive overflow satisfies any requiredExp, negative underflow fails.
        return expSpan[0] != (byte)'-';
    }
}