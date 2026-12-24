namespace SepaKit.Validation.Tests;

/// <summary>A rule for text messages that is defined by a function.</summary>
internal sealed class DelegateRule(
    string code,
    Func<string, ValidationContext, IEnumerable<ValidationIssue>>? validate = null) : IValidationRule<string>
{
    public string Code => code;

    public IEnumerable<ValidationIssue> Validate(string message, ValidationContext context) =>
        validate?.Invoke(message, context) ?? [];
}
