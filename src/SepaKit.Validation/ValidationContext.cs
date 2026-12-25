using System.Collections.ObjectModel;

namespace SepaKit.Validation;

/// <summary>What a rule can use besides the message itself.</summary>
public sealed class ValidationContext
{
    /// <summary>The clock. Rules must use it instead of <see cref="DateTime.Now"/>, so that they can be tested.</summary>
    public TimeProvider TimeProvider { get; init; } = TimeProvider.System;

    /// <summary>
    /// The line of each element, by <see cref="ValidationIssue.XPath"/>. Empty if the message was not
    /// read from XML. It is used to add line numbers to the issues that rules return.
    /// </summary>
    public IReadOnlyDictionary<string, int> LineNumbers { get; init; } = ReadOnlyDictionary<string, int>.Empty;
}
