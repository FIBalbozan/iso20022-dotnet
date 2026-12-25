using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Xml;

namespace SepaKit;

/// <summary>A date and time whose UTC offset is optional, like <c>ISODateTime</c> in the ISO 20022 schemas.</summary>
/// <param name="LocalTime">The date and time as written in the message.</param>
/// <param name="Offset">The offset from UTC, or null if the message does not say.</param>
/// <remarks>
/// <see cref="DateTimeOffset"/> cannot represent a missing offset, and banks often leave it out.
/// Guessing one would change the message without notice.
/// </remarks>
public readonly record struct IsoDateTime(DateTime LocalTime, TimeSpan? Offset)
{
    // Length of an offset such as +01:00.
    private const int OffsetLength = 6;

    /// <summary>The date and time as written in the message.</summary>
    public DateTime LocalTime { get; } = DateTime.SpecifyKind(LocalTime, DateTimeKind.Unspecified);

    /// <summary>Converts a point in time, keeping its offset.</summary>
    public static IsoDateTime From(DateTimeOffset value) => new(value.DateTime, value.Offset);

    /// <summary>Converts an XML <c>dateTime</c>, for example <c>2026-01-31T10:00:00+01:00</c>.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="text"/> is null.</exception>
    /// <exception cref="FormatException"><paramref name="text"/> is not an XML <c>dateTime</c>.</exception>
    public static IsoDateTime Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        return TryParse(text, out var value)
            ? value
            : throw new FormatException("The text is not a date and time in ISO 8601 format.");
    }

    /// <summary>Converts an XML <c>dateTime</c> without throwing.</summary>
    /// <returns><see langword="true"/> if <paramref name="text"/> is an XML <c>dateTime</c>.</returns>
    public static bool TryParse([NotNullWhen(true)] string? text, out IsoDateTime value)
    {
        value = default;
        var trimmed = text?.Trim() ?? string.Empty;
        if (!trimmed.Contains('T', StringComparison.Ordinal))
        {
            return false;
        }

        try
        {
            // Validates the text as a whole; the result would be converted to the local time zone.
            _ = XmlConvert.ToDateTimeOffset(trimmed);

            var (local, offset) = SplitOffset(trimmed);
            value = new IsoDateTime(XmlConvert.ToDateTime(local, XmlDateTimeSerializationMode.Unspecified), offset);
            return true;
        }
        catch (Exception exception) when (exception is FormatException or ArgumentOutOfRangeException)
        {
            return false;
        }
    }

    /// <summary>Converts to a point in time.</summary>
    /// <param name="defaultOffset">The offset to use if <see cref="Offset"/> is null.</param>
    public DateTimeOffset ToDateTimeOffset(TimeSpan defaultOffset) => new(LocalTime, Offset ?? defaultOffset);

    /// <summary>Returns the XML <c>dateTime</c> format.</summary>
    public override string ToString()
    {
        var local = LocalTime.ToString("yyyy-MM-ddTHH:mm:ss.FFFFFFF", CultureInfo.InvariantCulture);
        return Offset switch
        {
            null => local,
            { Ticks: 0 } => local + "Z",
            { } offset => string.Create(
                CultureInfo.InvariantCulture,
                $"{local}{(offset < TimeSpan.Zero ? '-' : '+')}{offset:hh\\:mm}"),
        };
    }

    private static (string Local, TimeSpan? Offset) SplitOffset(string text)
    {
        if (text.EndsWith('Z'))
        {
            return (text[..^1], TimeSpan.Zero);
        }

        if (text[^OffsetLength] is not ('+' or '-'))
        {
            return (text, null);
        }

        var offset = TimeSpan.ParseExact(text[^(OffsetLength - 1)..], "hh\\:mm", CultureInfo.InvariantCulture);
        return (text[..^OffsetLength], text[^OffsetLength] == '-' ? -offset : offset);
    }
}
