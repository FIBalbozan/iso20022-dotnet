using System.Globalization;
using System.Xml;

namespace SepaKit.Shared;

internal static class XmlDate
{
    private const string Format = "yyyy-MM-dd";

    /// <summary>Converts an XML <c>date</c>. A time zone at the end is ignored: it has no meaning for a booking day.</summary>
    /// <exception cref="FormatException">The text is not an XML <c>date</c>.</exception>
    public static DateOnly Parse(string text)
    {
        var trimmed = text.Trim();
        try
        {
            _ = XmlConvert.ToDateTimeOffset(trimmed);
        }
        catch (ArgumentOutOfRangeException exception)
        {
            // For example 0001-01-01+14:00, which is before the year 1 in UTC.
            throw new FormatException("The date is out of range.", exception);
        }

        return DateOnly.ParseExact(trimmed[..Math.Min(Format.Length, trimmed.Length)], Format, CultureInfo.InvariantCulture);
    }
}
