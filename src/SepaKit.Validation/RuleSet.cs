namespace SepaKit.Validation;

/// <summary>An editable list of rules, used to configure a validator.</summary>
/// <typeparam name="T">The type of the message.</typeparam>
public sealed class RuleSet<T>
{
    private readonly List<IValidationRule<T>> _rules = [];

    /// <summary>The rules, in the order in which they run.</summary>
    public IReadOnlyList<IValidationRule<T>> Rules => _rules.AsReadOnly();

    /// <summary>Adds a rule at the end.</summary>
    /// <exception cref="ArgumentException">
    /// There is already a rule with the same code. To replace a rule, disable the old one first.
    /// </exception>
    public RuleSet<T> Add(IValidationRule<T> rule)
    {
        ArgumentNullException.ThrowIfNull(rule);
        ArgumentException.ThrowIfNullOrWhiteSpace(rule.Code, nameof(rule));

        if (IndexOf(rule.Code) >= 0)
        {
            throw new ArgumentException($"There is already a rule with the code '{rule.Code}'.", nameof(rule));
        }

        _rules.Add(rule);
        return this;
    }

    /// <summary>Removes the rule with the given code.</summary>
    /// <exception cref="ArgumentException">
    /// There is no such rule. A typing error would otherwise leave the rule active without notice.
    /// </exception>
    public RuleSet<T> Disable(string code)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);

        var index = IndexOf(code);
        if (index < 0)
        {
            throw new ArgumentException($"There is no rule with the code '{code}'.", nameof(code));
        }

        _rules.RemoveAt(index);
        return this;
    }

    private int IndexOf(string code) =>
        _rules.FindIndex(rule => string.Equals(rule.Code, code, StringComparison.Ordinal));
}
