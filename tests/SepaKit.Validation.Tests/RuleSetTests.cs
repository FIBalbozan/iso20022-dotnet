namespace SepaKit.Validation.Tests;

public class RuleSetTests
{
    [Fact]
    public void Add_KeepsOrder() =>
        new RuleSet<IValidationRule<string>>().Add(new DelegateRule("B")).Add(new DelegateRule("A"))
            .Rules.Select(rule => rule.Code).ShouldBe(["B", "A"]);

    [Fact]
    public void Add_DuplicateCode_Throws()
    {
        var rules = new RuleSet<IValidationRule<string>>().Add(new DelegateRule("A"));

        Should.Throw<ArgumentException>(() => rules.Add(new DelegateRule("A"))).Message.ShouldContain("'A'");
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Add_EmptyCode_Throws(string code) =>
        Should.Throw<ArgumentException>(() => new RuleSet<IValidationRule<string>>().Add(new DelegateRule(code)));

    [Fact]
    public void Disable_RemovesRule() =>
        new RuleSet<IValidationRule<string>>().Add(new DelegateRule("A")).Add(new DelegateRule("B")).Disable("A")
            .Rules.Select(rule => rule.Code).ShouldBe(["B"]);

    [Fact]
    public void Disable_ThenAdd_ReplacesRule()
    {
        var replacement = new DelegateRule("A");

        new RuleSet<IValidationRule<string>>().Add(new DelegateRule("A")).Disable("A").Add(replacement)
            .Rules.ShouldBe([replacement]);
    }

    [Fact]
    public void Disable_UnknownCode_Throws() =>
        Should.Throw<ArgumentException>(() => new RuleSet<IValidationRule<string>>().Add(new DelegateRule("A")).Disable("a"))
            .Message.ShouldContain("'a'");
}
