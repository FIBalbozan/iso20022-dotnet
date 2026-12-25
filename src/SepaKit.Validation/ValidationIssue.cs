using System.Globalization;
using System.Text;

namespace SepaKit.Validation;

/// <summary>One problem found in a message.</summary>
/// <param name="Severity">How serious the problem is.</param>
/// <param name="Code">The code of the rule that found the problem. It is stable, so programs can rely on it.</param>
/// <param name="Message">A description for people. It can change between versions.</param>
public sealed record ValidationIssue(ValidationSeverity Severity, string Code, string Message)
{
    /// <summary>
    /// The location in the message, for example <c>/Document/CstmrCdtTrfInitn/PmtInf[2]/CtrlSum</c>,
    /// or null if it is not known.
    /// </summary>
    /// <remarks>
    /// Names have no namespace prefix. An element without a position is the first one with that name.
    /// </remarks>
    public string? XPath { get; init; }

    /// <summary>The line in the XML, starting at 1, or null if the message was not read from XML.</summary>
    public int? LineNumber { get; init; }

    /// <summary>Returns the issue on one line, for example <c>Error AMT-001 (line 12, /Document): The amount is zero.</c>.</summary>
    public override string ToString()
    {
        var builder = new StringBuilder();
        builder.Append(CultureInfo.InvariantCulture, $"{Severity} {Code}");

        var line = LineNumber is { } number ? string.Create(CultureInfo.InvariantCulture, $"line {number}") : null;
        var location = string.Join(", ", new[] { line, XPath }.Where(part => part is not null));
        if (location.Length > 0)
        {
            builder.Append(CultureInfo.InvariantCulture, $" ({location})");
        }

        return builder.Append(CultureInfo.InvariantCulture, $": {Message}").ToString();
    }
}
