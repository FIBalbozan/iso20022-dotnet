namespace SepaKit.Validation;

/// <summary>Checks messages against a fixed list of rules. It is safe to share between threads.</summary>
/// <typeparam name="T">The type of the message.</typeparam>
public sealed class RuleValidator<T>
{
    private readonly IValidationRule<T>[] _rules;

    /// <summary>Creates a validator. Later changes to <paramref name="rules"/> have no effect on it.</summary>
    public RuleValidator(RuleSet<T> rules)
    {
        ArgumentNullException.ThrowIfNull(rules);

        _rules = [.. rules.Rules];
    }

    /// <summary>Runs all rules. A rule that finds problems does not stop the rules after it.</summary>
    /// <param name="message">The message to check.</param>
    /// <param name="context">The clock and line numbers, or null for the system clock and no line numbers.</param>
    public ValidationResult Validate(T message, ValidationContext? context = null)
    {
        ArgumentNullException.ThrowIfNull(message);

        var actualContext = context ?? new ValidationContext();
        return new ValidationResult(_rules
            .SelectMany(rule => rule.Validate(message, actualContext))
            .Select(issue => AddLineNumber(issue, actualContext)));
    }

    private static ValidationIssue AddLineNumber(ValidationIssue issue, ValidationContext context) =>
        issue is { LineNumber: null, XPath: { } xpath } && context.LineNumbers.TryGetValue(xpath, out var line)
            ? issue with { LineNumber = line }
            : issue;
}
