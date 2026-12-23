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

        if (!CheckIsIntegerOrZeroDecimalNumberByRawText(instance))
        {
            return false;
        }

        double value = instance.GetDouble();
        return value <= ulong.MaxValue && value >= long.MinValue;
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

        return CheckIsIntegerOrZeroDecimalNumberByRawText(instance);
    }

    private static bool CheckIsIntegerOrZeroDecimalNumberByRawText(JsonElement instance)
    {
        string rawText = instance.GetRawText();
        int dotIdx = rawText.IndexOf('.');
        if (dotIdx != -1)
        {
            ReadOnlySpan<char> fraction = rawText.AsSpan(dotIdx + 1);
            foreach (char c in fraction)
            {
                if (c != '0')
                {
                    return false;
                }
            }
        }

        return true;
    }
}