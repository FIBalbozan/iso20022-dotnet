namespace SepaKit.Validation;

/// <summary>How serious a <see cref="ValidationIssue"/> is.</summary>
public enum ValidationSeverity
{
    /// <summary>The message can be processed, but something is unusual.</summary>
    Warning,

    /// <summary>The message is not valid.</summary>
    Error,
}
