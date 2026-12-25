using SepaKit.Validation;

namespace SepaKit.Pain001.Rules;

/// <summary>Base class of the built-in rules.</summary>
internal abstract class Rule(string code, ValidationSeverity severity = ValidationSeverity.Error)
    : IValidationRule<Pain001Message>
{
    public string Code => code;

    public abstract IEnumerable<ValidationIssue> Validate(Pain001Message message, ValidationContext context);

    protected ValidationIssue Issue(string xpath, string message) => new(severity, code, message) { XPath = xpath };
}
