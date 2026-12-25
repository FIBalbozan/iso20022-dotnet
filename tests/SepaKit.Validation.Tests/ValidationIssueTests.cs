namespace SepaKit.Validation.Tests;

public class ValidationIssueTests
{
    [Theory]
    [InlineData(12, "/Document", "Error AMT-001 (line 12, /Document): Too high.")]
    [InlineData(12, null, "Error AMT-001 (line 12): Too high.")]
    [InlineData(null, "/Document", "Error AMT-001 (/Document): Too high.")]
    [InlineData(null, null, "Error AMT-001: Too high.")]
    public void ToString_ShowsKnownLocation(int? line, string? xpath, string expected) =>
        new ValidationIssue(ValidationSeverity.Error, "AMT-001", "Too high.") { LineNumber = line, XPath = xpath }
            .ToString()
            .ShouldBe(expected);
}
