using SepaKit.Camt053.Rules;
using SepaKit.Camt053.Xml;
using SepaKit.Shared;
using SepaKit.Validation;

namespace SepaKit.Camt053;

/// <summary>
/// Checks statements against the official schema and against rules, for example that the balances match the
/// entries. It is safe to share between threads.
/// </summary>
public sealed class Camt053Validator
{
    private readonly IReadOnlyList<IStatementRule> _rules;
    private readonly TimeProvider _timeProvider;

    private Camt053Validator(IReadOnlyList<IStatementRule> rules, TimeProvider timeProvider)
    {
        _rules = rules;
        _timeProvider = timeProvider;
    }

    /// <summary>Creates a validator.</summary>
    /// <param name="configure">Adds your own rules or disables built-in ones. See <see cref="Camt053RuleCodes"/>.</param>
    /// <param name="timeProvider">The clock for rules that need one, or null for the system clock.</param>
    public static Camt053Validator Create(
        Action<RuleSet<IStatementRule>>? configure = null,
        TimeProvider? timeProvider = null)
    {
        var rules = new RuleSet<IStatementRule>()
            .Add(new BalanceRule())
            .Add(new BalanceNotCheckableRule())
            .Add(new IbanRule());
        configure?.Invoke(rules);
        return new Camt053Validator([.. rules.Rules], timeProvider ?? TimeProvider.System);
    }

    /// <summary>Checks an XML document against the schema and, if it follows the schema, against the rules.</summary>
    /// <param name="xml">
    /// The document. It is read twice, so the stream must support seeking. It is left open.
    /// </param>
    /// <remarks>
    /// The version is detected from the XML namespace. Only one entry is in memory at a time. Problems in the document never cause an exception.
    /// </remarks>
    /// <exception cref="ArgumentException">
    /// The stream does not support seeking. Copy it to a file or a <see cref="MemoryStream"/> first.
    /// </exception>
    public ValidationResult Validate(Stream xml)
    {
        ArgumentNullException.ThrowIfNull(xml);
        if (!xml.CanSeek)
        {
            throw new ArgumentException("The stream must support seeking, because it is read twice.", nameof(xml));
        }

        var start = xml.Position;
        var schemaResult = Schemas.Validator.Validate(xml);
        if (!schemaResult.IsValid)
        {
            return schemaResult;
        }

        xml.Position = start;
        return new ValidationResult(CheckRules(xml));
    }

    private List<ValidationIssue> CheckRules(Stream xml)
    {
        var issues = new List<ValidationIssue>();
        using var reader = new StatementXmlReader(xml);
        try
        {
            while (Synchronous.GetResult(reader.ReadStatementAsync(async: false, CancellationToken.None)) is { } statement)
            {
                CheckStatement(reader, statement, issues);
            }
        }
        catch (MessageFormatException exception)
        {
            issues.Add(new ValidationIssue(ValidationSeverity.Error, Camt053RuleCodes.UnsupportedContent, exception.Message)
            {
                XPath = exception.XPath,
                LineNumber = exception.LineNumber,
            });
        }

        return issues;
    }

    private void CheckStatement(StatementXmlReader reader, StatementXml statement, List<ValidationIssue> issues)
    {
        var header = statement.ReadHeader();
        var headerLines = new LineNumberIndex(statement.Element, statement.Path);
        Func<string, int?> findInHeader = xpath => headerLines.Find(xpath) ?? statement.LineNumber;
        var context = new ValidationContext { TimeProvider = _timeProvider, FindLineNumber = findInHeader };
        var checks = _rules.Select(rule => rule.Start(header, statement.Path, context)).ToList();

        while (Synchronous.GetResult(reader.ReadEntryAsync(async: false, CancellationToken.None)) is { } entryXml)
        {
            var entry = entryXml.Read(header.Account);
            var entryLines = new LineNumberIndex(entryXml.Element, entryXml.Path);
            issues.AddRange(checks
                .SelectMany(check => check.CheckEntry(entry, entryXml.Path))
                .Select(issue => AddLineNumber(issue, xpath => entryLines.Find(xpath) ?? findInHeader(xpath))));
        }

        issues.AddRange(checks
            .SelectMany(check => check.Complete())
            .Select(issue => AddLineNumber(issue, findInHeader)));
    }

    private static ValidationIssue AddLineNumber(ValidationIssue issue, Func<string, int?> findLineNumber) =>
        issue is { LineNumber: null, XPath: { } xpath }
            ? issue with { LineNumber = findLineNumber(xpath) }
            : issue;
}
