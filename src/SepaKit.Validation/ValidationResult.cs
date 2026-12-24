namespace SepaKit.Validation;

/// <summary>The outcome of a validation.</summary>
public sealed class ValidationResult
{
    /// <summary>Creates a result from the issues that were found.</summary>
    public ValidationResult(IEnumerable<ValidationIssue> issues)
    {
        ArgumentNullException.ThrowIfNull(issues);

        Issues = Array.AsReadOnly(issues.ToArray());
        IsValid = Issues.All(issue => issue.Severity != ValidationSeverity.Error);
    }

    /// <summary>All issues, in the order in which they were found.</summary>
    public IReadOnlyList<ValidationIssue> Issues { get; }

    /// <summary>True if there are no errors. A valid message can still have warnings.</summary>
    public bool IsValid { get; }
}
