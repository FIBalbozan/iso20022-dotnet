namespace SepaKit.Validation.Tests;

public class RuleValidatorTests
{
    [Fact]
    public void Validate_NoRules_IsValid() =>
        new RuleValidator<string>(new RuleSet<IValidationRule<string>>()).Validate("message").IsValid.ShouldBeTrue();

    [Fact]
    public void Validate_RunsEveryRuleInOrder()
    {
        var validator = CreateValidator(
            new DelegateRule("A", (message, _) => [Issue("A") with { Message = message }]),
            new DelegateRule("B"),
            new DelegateRule("C", (_, _) => [Issue("C"), Issue("C")]));

        var result = validator.Validate("text");

        result.Issues.Select(issue => issue.Code).ShouldBe(["A", "C", "C"]);
        result.Issues[0].Message.ShouldBe("text");
    }

    [Fact]
    public void Validate_AddsMissingLineNumbers()
    {
        var validator = CreateValidator(new DelegateRule("A", (_, _) =>
        [
            Issue("A") with { XPath = "/known" },
            Issue("A") with { XPath = "/unknown" },
            Issue("A") with { XPath = "/known", LineNumber = 99 },
            Issue("A"),
        ]));
        var context = new ValidationContext { FindLineNumber = xpath => xpath == "/known" ? 7 : null };

        validator.Validate("message", context).Issues.Select(issue => issue.LineNumber)
            .ShouldBe([7, null, 99, null]);
    }

    [Fact]
    public void Validate_PassesClockToRules()
    {
        var clock = new FixedTimeProvider(new DateTimeOffset(2030, 1, 2, 0, 0, 0, TimeSpan.Zero));
        TimeProvider? received = null;
        var validator = CreateValidator(new DelegateRule("A", (_, context) =>
        {
            received = context.TimeProvider;
            return [];
        }));

        validator.Validate("message", new ValidationContext { TimeProvider = clock });
        received.ShouldBe(clock);

        validator.Validate("message");
        received.ShouldBe(TimeProvider.System);
    }

    [Fact]
    public void Constructor_CopiesRules()
    {
        var rules = new RuleSet<IValidationRule<string>>();
        var validator = new RuleValidator<string>(rules);

        rules.Add(new DelegateRule("A", (_, _) => [Issue("A")]));

        validator.Validate("message").IsValid.ShouldBeTrue();
    }

    private static RuleValidator<string> CreateValidator(params DelegateRule[] rules) =>
        new(rules.Aggregate(new RuleSet<IValidationRule<string>>(), (set, rule) => set.Add(rule)));

    private static ValidationIssue Issue(string code) => new(ValidationSeverity.Error, code, "Wrong.");

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
