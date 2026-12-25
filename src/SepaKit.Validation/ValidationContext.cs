namespace SepaKit.Validation;

/// <summary>What a rule can use besides the message itself.</summary>
public sealed class ValidationContext
{
    /// <summary>The clock. Rules must use it instead of <see cref="DateTime.Now"/>, so that they can be tested.</summary>
    public TimeProvider TimeProvider { get; init; } = TimeProvider.System;

    /// <summary>
    /// Finds the line of an element by its <see cref="ValidationIssue.XPath"/>, or returns null if it
    /// is not known. It is only called for issues, to add the line numbers that rules leave out.
    /// </summary>
    public Func<string, int?> FindLineNumber { get; init; } = static _ => null;
}
