namespace SepaKit.Validation;

/// <summary>A check that a message must pass.</summary>
/// <typeparam name="T">The type of the message.</typeparam>
/// <remarks>A rule can be used by several threads at the same time, so it must not keep state between calls.</remarks>
public interface IValidationRule<in T>
{
    /// <summary>The unique code of the rule, for example <c>AMT-001</c>.</summary>
    string Code { get; }

    /// <summary>Checks a message.</summary>
    /// <returns>
    /// One issue per problem, or nothing if the message passes. If an issue has an XPath but no line
    /// number, the validator looks up the line number.
    /// </returns>
    IEnumerable<ValidationIssue> Validate(T message, ValidationContext context);
}
