using System.IO.Compression;
using System.Text;
using SepaKit.Validation;

namespace SepaKit.Pain001.Tests;

public class Pain001ValidatorTests
{
    private const string Root = "/Document/CstmrCdtTrfInitn";

    private static readonly Pain001Validator Validator = Pain001Validator.Create(timeProvider: TestData.Clock);

    [Theory]
    [InlineData("valid/pain.001.001.03.xml")]
    [InlineData("valid/pain.001.001.09.xml")]
    public void Validate_ValidFile_HasNoIssues(string fixture) => ValidateFixture(fixture).ShouldBeEmpty();

    [Fact]
    public void Validate_ElementOfOtherVersion_IsSchemaViolation()
    {
        var issue = ValidateVersion09("<BICFI>COBADEFFXXX</BICFI>", "<BIC>COBADEFFXXX</BIC>")[0];

        issue.Code.ShouldBe(SchemaIssueCodes.SchemaViolation);
        issue.XPath.ShouldBe(Root + "/PmtInf/DbtrAgt/FinInstnId/BIC");
    }

    [Theory]
    [InlineData("<Dt>2030-01-16</Dt>", "<DtTm>2030-01-16T10:00:00</DtTm>", "/PmtInf/ReqdExctnDt/DtTm")]
    [InlineData("INVOICE-1</EndToEndId>", "INVOICE-1</EndToEndId><UETR>3f0c2f5e-1b7a-4c3e-9d2a-0123456789ab</UETR>", "/PmtInf/CdtTrfTxInf/PmtId/UETR")]
    public void Validate_NewElementThatIsNotInTheModel_IsAWarning(string oldText, string newText, string xpath)
    {
        var issue = ValidateVersion09(oldText, newText).ShouldHaveSingleItem();

        issue.Severity.ShouldBe(ValidationSeverity.Warning);
        issue.Code.ShouldBe(Pain001RuleCodes.UnreadElement);
        issue.XPath.ShouldBe(Root + xpath);
    }

    [Fact]
    public void Validate_WrongContent_ReportsRulesWithLineNumbers() =>
        ValidateFixture("invalid/wrong-content.xml")
            .Select(issue => (issue.Code, issue.XPath, issue.LineNumber))
            .ShouldBe(
            [
                (Pain001RuleCodes.ControlSum, Root + "/GrpHdr/CtrlSum", 8),
                (Pain001RuleCodes.IdentifierSlashes, Root + "/PmtInf/CdtTrfTxInf[2]/PmtId/EndToEndId", 92),
                (Pain001RuleCodes.Iban, Root + "/PmtInf/CdtTrfTxInf/CdtrAcct/Id/IBAN", 80),
                (Pain001RuleCodes.CharacterSet, Root + "/PmtInf[2]/CdtTrfTxInf/Cdtr/Nm", 159),
            ]);

    [Fact]
    public void Validate_SchemaViolation_SkipsRules()
    {
        var issues = ValidateFixture("invalid/schema-violation.xml");

        issues.Count.ShouldBe(2);
        issues.ShouldAllBe(issue => issue.Code == SchemaIssueCodes.SchemaViolation);
    }

    [Fact]
    public void Validate_EquivalentAmount_IsReportedAsUnsupported()
    {
        var issue = ValidateFixture("invalid/unsupported-amount.xml").ShouldHaveSingleItem();

        issue.Code.ShouldBe(Pain001RuleCodes.UnsupportedContent);
        issue.XPath.ShouldBe(Root + "/PmtInf/CdtTrfTxInf/Amt");
        issue.LineNumber.ShouldBe(62);
    }

    [Theory]
    [InlineData("")]
    [InlineData("<Document/>")]
    public void Validate_OtherDocument_ReportsIssue(string text) =>
        Validator.Validate(new MemoryStream(Encoding.UTF8.GetBytes(text))).IsValid.ShouldBeFalse();

    [Fact]
    public void Validate_MissingElement_HasLineOfParent()
    {
        var message = TestData.CreateMessage();
        var batch = message.Batches[0];
        var xml = TestData.Write(message with { Batches = [batch with { Debtor = new Party() }] });

        var issue = Validator.Validate(xml).Issues.ShouldHaveSingleItem();

        issue.XPath.ShouldBe(Root + "/PmtInf/Dbtr/Nm");
        issue.LineNumber.ShouldNotBeNull();
        LineOf(xml, issue.LineNumber.Value).ShouldContain("<Dbtr");
    }

    [Fact]
    public void Validate_UnreadElements_AreReportedOncePerPlace()
    {
        using var reader = new StreamReader(TestData.OpenFixture("valid/pain.001.001.03.xml"));
        var xml = reader.ReadToEnd()
            .Replace("</InstdAmt>\n        </Amt>", "</InstdAmt>\n        </Amt><ChqInstr><ChqTp>CCHQ</ChqTp></ChqInstr>", StringComparison.Ordinal)
            .Replace("</Id>\n      </DbtrAcct>", "</Id><Ccy>EUR</Ccy></DbtrAcct>", StringComparison.Ordinal);

        var result = Validator.Validate(new MemoryStream(Encoding.UTF8.GetBytes(xml)));

        result.IsValid.ShouldBeTrue();
        result.Issues.ShouldAllBe(issue =>
            issue.Code == Pain001RuleCodes.UnreadElement && issue.Severity == ValidationSeverity.Warning);
        result.Issues.Select(issue => issue.XPath).ShouldBe(
            [Root + "/PmtInf/DbtrAcct/Ccy", Root + "/PmtInf/CdtTrfTxInf/ChqInstr"]);
    }

    [Fact]
    public void Validate_StreamThatCannotSeek_IsSupported()
    {
        var compressed = new MemoryStream();
        using (var gzip = new GZipStream(compressed, CompressionMode.Compress, leaveOpen: true))
        using (var fixture = TestData.OpenFixture("valid/pain.001.001.03.xml"))
        {
            fixture.CopyTo(gzip);
        }

        compressed.Position = 0;
        using var decompressed = new GZipStream(compressed, CompressionMode.Decompress);

        Validator.Validate(decompressed).Issues.ShouldBeEmpty();
    }

    [Fact]
    public void Create_RulesCanBeDisabledAndAdded()
    {
        var validator = Pain001Validator.Create(
            rules => rules.Disable(Pain001RuleCodes.CharacterSet).Add(new MaxTransfersRule()),
            TestData.Clock);
        var message = TestData.CreateMessage() with { MessageId = "Ü" };

        validator.Validate(message).Issues.ShouldHaveSingleItem().Code.ShouldBe("BANK-001");
    }

    [Fact]
    public void Create_EveryRuleCode_CanBeDisabled()
    {
        var codes = typeof(Pain001RuleCodes).GetFields()
            .Select(field => (string)field.GetRawConstantValue()!)
            .Except([Pain001RuleCodes.UnreadElement, Pain001RuleCodes.UnsupportedContent])
            .ToList();
        var remaining = -1;

        Pain001Validator.Create(rules =>
        {
            codes.ForEach(code => rules.Disable(code));
            remaining = rules.Rules.Count;
        });

        remaining.ShouldBe(0);
    }

    private static IReadOnlyList<ValidationIssue> ValidateVersion09(string oldText, string newText)
    {
        using var reader = new StreamReader(TestData.OpenFixture("valid/pain.001.001.09.xml"));
        var xml = reader.ReadToEnd();
        xml.ShouldContain(oldText);
        var changed = xml.Replace(oldText, newText, StringComparison.Ordinal);
        return Validator.Validate(new MemoryStream(Encoding.UTF8.GetBytes(changed))).Issues;
    }

    private static IReadOnlyList<ValidationIssue> ValidateFixture(string name)
    {
        using var stream = TestData.OpenFixture(name);
        return Validator.Validate(stream).Issues;
    }

    private static string LineOf(MemoryStream xml, int number) =>
        Encoding.UTF8.GetString(xml.ToArray()).Split('\n')[number - 1];

    private sealed class MaxTransfersRule : IValidationRule<Pain001Message>
    {
        public string Code => "BANK-001";

        public IEnumerable<ValidationIssue> Validate(Pain001Message message, ValidationContext context) =>
            message.DeclaredTransactionCount > 1
                ? [new ValidationIssue(ValidationSeverity.Error, Code, "Too many transfers.")]
                : [];
    }
}
