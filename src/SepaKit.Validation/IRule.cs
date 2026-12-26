namespace SepaKit.Validation;

/// <summary>Something that can be added to a <see cref="RuleSet{TRule}"/>.</summary>
public interface IRule
{
    /// <summary>The unique code of the rule, for example <c>AMT-001</c>.</summary>
    string Code { get; }
}
