using System.Buffers;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Dracarys.Api.Requests;

/// <summary>
/// JSON canonicalization (RFC 8785, JCS) and the SHA-256 of the canonical text (F02-T05).
/// Two bodies with the same content have the same hash, whatever the order of the properties,
/// the spacing, the escapes of the strings or the notation of the numbers.
/// </summary>
internal static class JsonCanonicalizer
{
    /// <summary>The canonical text of the value: properties sorted by UTF-16 code units, no spaces.</summary>
    public static string Canonicalize(JsonElement value)
    {
        var text = new StringBuilder();
        Write(text, value);

        return text.ToString();
    }

    /// <summary>SHA-256, in lowercase hexadecimal, of the UTF-8 of the canonical text.</summary>
    public static string Hash(JsonElement value) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(Canonicalize(value))));

    /// <summary>The hash of the JSON value that <paramref name="write"/> produces.</summary>
    public static string Hash(Action<Utf8JsonWriter> write)
    {
        var buffer = new ArrayBufferWriter<byte>();

        using (var writer = new Utf8JsonWriter(buffer))
        {
            write(writer);
        }

        using var document = JsonDocument.Parse(buffer.WrittenMemory);

        return Hash(document.RootElement);
    }

    static void Write(StringBuilder text, JsonElement value)
    {
        switch (value.ValueKind)
        {
            case JsonValueKind.Object:
                text.Append('{');
                var first = true;

                foreach (var property in value.EnumerateObject().OrderBy(property => property.Name, StringComparer.Ordinal))
                {
                    if (!first)
                    {
                        text.Append(',');
                    }

                    first = false;
                    WriteString(text, property.Name);
                    text.Append(':');
                    Write(text, property.Value);
                }

                text.Append('}');
                break;

            case JsonValueKind.Array:
                text.Append('[');
                var index = 0;

                foreach (var item in value.EnumerateArray())
                {
                    if (index++ > 0)
                    {
                        text.Append(',');
                    }

                    Write(text, item);
                }

                text.Append(']');
                break;

            case JsonValueKind.String:
                WriteString(text, value.GetString()!);
                break;

            case JsonValueKind.Number:
                // A number beyond the double range has no canonical form; its text is kept.
                text.Append(value.TryGetDouble(out var number) && double.IsFinite(number) ? FormatNumber(number) : value.GetRawText());
                break;

            case JsonValueKind.True:
                text.Append("true");
                break;

            case JsonValueKind.False:
                text.Append("false");
                break;

            default:
                text.Append("null");
                break;
        }
    }

    // Strings as ECMAScript's JSON.stringify writes them: only the quote, the backslash and the
    // control characters are escaped; a lone surrogate is escaped too.
    static void WriteString(StringBuilder text, string value)
    {
        text.Append('"');

        for (var i = 0; i < value.Length; i++)
        {
            var character = value[i];

            switch (character)
            {
                case '"': text.Append("\\\""); break;
                case '\\': text.Append("\\\\"); break;
                case '\b': text.Append("\\b"); break;
                case '\f': text.Append("\\f"); break;
                case '\n': text.Append("\\n"); break;
                case '\r': text.Append("\\r"); break;
                case '\t': text.Append("\\t"); break;
                default:
                    if (character < 0x20 || IsLoneSurrogate(value, i))
                    {
                        text.Append("\\u").Append(((int)character).ToString("x4", CultureInfo.InvariantCulture));
                    }
                    else
                    {
                        text.Append(character);
                    }

                    break;
            }
        }

        text.Append('"');
    }

    static bool IsLoneSurrogate(string value, int i)
    {
        var character = value[i];

        if (char.IsHighSurrogate(character))
        {
            return i + 1 >= value.Length || !char.IsLowSurrogate(value[i + 1]);
        }

        return char.IsLowSurrogate(character) && (i == 0 || !char.IsHighSurrogate(value[i - 1]));
    }

    /// <summary>A double as ECMAScript's Number.prototype.toString writes it (RFC 8785, section 3.2.2.3).</summary>
    internal static string FormatNumber(double number)
    {
        if (number == 0)
        {
            return "0";
        }

        // The shortest text that reads back as the same double, split into digits and exponent.
        var shortest = number.ToString("R", CultureInfo.InvariantCulture);
        var negative = shortest.StartsWith('-');

        if (negative)
        {
            shortest = shortest[1..];
        }

        var exponentAt = shortest.IndexOfAny(['E', 'e']);
        var exponent = 0;
        var mantissa = shortest;

        if (exponentAt >= 0)
        {
            exponent = int.Parse(shortest[(exponentAt + 1)..], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
            mantissa = shortest[..exponentAt];
        }

        var point = mantissa.IndexOf('.');
        var digits = point >= 0 ? mantissa.Remove(point, 1) : mantissa;
        var pointPosition = point >= 0 ? point : mantissa.Length;
        var leadingZeros = digits.Length - digits.TrimStart('0').Length;

        digits = digits[leadingZeros..].TrimEnd('0');

        // The value is 0.<digits> × 10^n, with k significant digits.
        var n = pointPosition - leadingZeros + exponent;
        var k = digits.Length;

        string text;

        if (k <= n && n <= 21)
        {
            text = digits + new string('0', n - k);
        }
        else if (0 < n && n <= 21)
        {
            text = digits[..n] + "." + digits[n..];
        }
        else if (-6 < n && n <= 0)
        {
            text = "0." + new string('0', -n) + digits;
        }
        else
        {
            var power = n - 1;
            var sign = power < 0 ? "-" : "+";
            var significand = k == 1 ? digits : digits[..1] + "." + digits[1..];
            text = significand + "e" + sign + Math.Abs(power).ToString(CultureInfo.InvariantCulture);
        }

        return negative ? "-" + text : text;
    }
}
