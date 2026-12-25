namespace SepaKit.Validation.Tests;

public class ValidationResultTests
{
    private static readonly ValidationIssue Warning = new(ValidationSeverity.Warning, "W", "Unusual.");
    private static readonly ValidationIssue Error = new(ValidationSeverity.Error, "E", "Wrong.");

    [Fact]
    public void NoIssues_IsValid() => new ValidationResult([]).IsValid.ShouldBeTrue();

    [Fact]
    public void OnlyWarnings_IsValid() => new ValidationResult([Warning]).IsValid.ShouldBeTrue();

    [Fact]
    public void AnyError_IsNotValid()
    {
        var result = new ValidationResult([Warning, Error]);

        result.IsValid.ShouldBeFalse();
        result.Issues.ShouldBe([Warning, Error]);
    }
}
