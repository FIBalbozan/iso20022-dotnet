using System.IO.Compression;
using SepaKit.Validation;

namespace SepaKit.Camt053.Tests;

public class Camt053ValidatorTests
{
    private const string Statement = "/Document/BkToCstmrStmt/Stmt";

    private static readonly Camt053Validator Validator = Camt053Validator.Create();

    [Theory]
    [InlineData(TestData.ValidFixture)]
    [InlineData(TestData.ValidFixture08)]
    public void Validate_ValidFile_HasNoIssues(string fixture) => Validate(TestData.ReadFixture(fixture)).ShouldBeEmpty();

    [Fact]
    public void Validate_Version08_ChecksBalance() =>
        Validate(TestData.ReadFixture(TestData.ValidFixture08).Replace("849.50", "849.05", StringComparison.Ordinal))
            .ShouldHaveSingleItem().Code.ShouldBe(Camt053RuleCodes.Balance);

    [Fact]
    public void Balance_StatusDefinedByBank_IsOnlyAWarning()
    {
        var xml = TestData.ReadFixture(TestData.ValidFixture08);
        var changed = xml.Replace("<Cd>BOOK</Cd>", "<Prtry>DONE</Prtry>", StringComparison.Ordinal);

        var issue = Validate(changed).ShouldHaveSingleItem();

        issue.Severity.ShouldBe(ValidationSeverity.Warning);
        issue.Code.ShouldBe(Camt053RuleCodes.BalanceNotCheckable);
        issue.XPath.ShouldBe(Statement + "/Ntry/Sts");
        issue.LineNumber.ShouldBe(TestData.LineOf(xml, "<Sts>"));
    }

    [Fact]
    public void Validate_WrongContent_ReportsRulesWithLineNumbers()
    {
        var xml = TestData.ReadFixture("invalid/wrong-content.xml");

        Validate(xml).Select(issue => (issue.Severity, issue.Code, issue.XPath, issue.LineNumber)).ShouldBe(
        [
            (ValidationSeverity.Error, Camt053RuleCodes.Iban, Statement + "/Ntry", TestData.LineOf(xml, "<Ntry>")),
            (ValidationSeverity.Error, Camt053RuleCodes.Balance, Statement + "/Bal[2]/Amt", TestData.LineOf(xml, "849.05")),
            (ValidationSeverity.Warning, Camt053RuleCodes.BalanceNotCheckable, Statement + "[2]", TestData.LineOf(xml, "STMT-2") - 1),
        ]);
    }

    [Fact]
    public void Validate_SchemaViolation_SkipsRules()
    {
        var xml = TestData.ReadFixture("invalid/schema-violation.xml");

        var issue = Validate(xml).ShouldHaveSingleItem();

        issue.Code.ShouldBe(SchemaIssueCodes.SchemaViolation);
        issue.XPath.ShouldBe(Statement + "/Ntry[4]/Sts");
        issue.LineNumber.ShouldBe(TestData.LineOf(xml, "LATER"));
    }

    [Theory]
    [InlineData("OPBD", "10", "10")]
    [InlineData("PRCD", "10", "10")]
    [InlineData("OPBD", "-10", "-10")]
    public void Balance_NoEntries_MustNotChange(string openingType, string opening, string closing) =>
        Validate(TestData.Message(TestData.Balance(openingType, opening), TestData.Balance("CLBD", closing))).ShouldBeEmpty();

    [Fact]
    public void Balance_OnlyBookedEntriesCount() =>
        Validate(TestData.Message(
            TestData.Balance("OPBD", "-10"),
            TestData.Balance("CLBD", "5.25"),
            TestData.Entry("20.25"),
            TestData.Entry("-5"),
            TestData.Entry("100", "PDNG"),
            TestData.Entry("100", "INFO"))).ShouldBeEmpty();

    [Fact]
    public void Balance_OpeningBalanceWinsOverPreviousClosing() =>
        Validate(TestData.Message(
            TestData.Balance("PRCD", "1"),
            TestData.Balance("OPBD", "2"),
            TestData.Balance("CLBD", "2"))).ShouldBeEmpty();

    [Fact]
    public void Balance_OneCentOff_IsReported()
    {
        var issue = Validate(TestData.Message(
            TestData.Balance("OPBD", "10"),
            TestData.Balance("CLBD", "30.01"),
            TestData.Entry("20"))).ShouldHaveSingleItem();

        issue.Code.ShouldBe(Camt053RuleCodes.Balance);
        issue.Severity.ShouldBe(ValidationSeverity.Error);
        issue.XPath.ShouldBe(Statement + "/Bal[2]/Amt");
        issue.LineNumber.ShouldBe(7);
        issue.Message.ShouldBe("The closing balance is 30.01, but the opening balance 10 plus the booked entries 20 is 30.");
    }

    [Theory]
    [InlineData("OPBD", "ITBD", "EUR")]
    [InlineData("ITBD", "CLBD", "EUR")]
    [InlineData("OPBD", "CLBD", "CHF")]
    public void Balance_NotCheckable_IsOnlyAWarning(string first, string second, string secondCurrency)
    {
        var result = Validator.Validate(TestData.ToStream(TestData.Message(
            TestData.Balance(first, "1"), TestData.Balance(second, "2", secondCurrency))));

        result.IsValid.ShouldBeTrue();
        var issue = result.Issues.ShouldHaveSingleItem();
        issue.Code.ShouldBe(Camt053RuleCodes.BalanceNotCheckable);
        issue.XPath.ShouldBe(Statement);
        issue.LineNumber.ShouldBe(3);
    }

    [Fact]
    public void Balance_EntryInOtherCurrency_IsReportedOnce()
    {
        var issue = Validate(TestData.Message(
            TestData.Balance("OPBD", "1"),
            TestData.Balance("CLBD", "2"),
            TestData.Entry("5", "PDNG", "CHF"),
            TestData.Entry("5", "BOOK", "CHF"),
            TestData.Entry("5", "BOOK", "CHF"))).ShouldHaveSingleItem();

        issue.Code.ShouldBe(Camt053RuleCodes.BalanceNotCheckable);
        issue.XPath.ShouldBe(Statement + "/Ntry[2]/Amt");
        issue.LineNumber.ShouldBe(9);
    }

    [Fact]
    public void Iban_OfStatementAccount_IsChecked()
    {
        var xml = TestData.Message(TestData.Balance("OPBD", "1"), TestData.Balance("CLBD", "1"))
            .Replace("DE89", "DE88", StringComparison.Ordinal);

        var issue = Validate(xml).ShouldHaveSingleItem();

        issue.Code.ShouldBe(Camt053RuleCodes.Iban);
        issue.XPath.ShouldBe(Statement + "/Acct/Id/IBAN");
        issue.LineNumber.ShouldBe(5);
        issue.Message.ShouldNotContain("370400440532013000");
    }

    [Theory]
    [InlineData("")]
    [InlineData("<Document/>")]
    public void Validate_OtherDocument_ReportsIssue(string xml) => Validate(xml).ShouldHaveSingleItem();

    [Theory]
    [InlineData("2030-01-16Z")]
    [InlineData("2030-01-16+01:00")]
    [InlineData(" 2030-01-16 ")]
    public void Validate_DateWithTimeZoneOrSpaces_IsAccepted(string date) =>
        Validate(CreateWithDate(date)).ShouldBeEmpty();

    [Fact]
    public void Validate_DateThatFollowsTheSchemaButIsOutOfRange_ReportsIssue()
    {
        var issue = Validate(CreateWithDate("0001-01-01+14:00")).ShouldHaveSingleItem();

        issue.Code.ShouldBe(Camt053RuleCodes.UnsupportedContent);
        issue.XPath.ShouldBe(Statement + "/Bal/Dt/Dt");
        issue.LineNumber.ShouldBe(6);
    }

    [Fact]
    public void Validate_StartsAtCurrentPosition()
    {
        var stream = TestData.ToStream("garbage" + TestData.ReadFixture());
        stream.Position = "garbage".Length;

        Validator.Validate(stream).Issues.ShouldBeEmpty();
    }

    [Fact]
    public void Validate_StreamThatCannotSeek_Throws()
    {
        using var stream = new GZipStream(new MemoryStream(), CompressionMode.Decompress);

        Should.Throw<ArgumentException>(() => Validator.Validate(stream));
    }

    [Fact]
    public void Create_RulesCanBeDisabledAndAdded()
    {
        var validator = Camt053Validator.Create(rules => rules
            .Disable(Camt053RuleCodes.Balance)
            .Disable(Camt053RuleCodes.BalanceNotCheckable)
            .Disable(Camt053RuleCodes.Iban)
            .Add(new MaxAmountRule()));

        var issues = validator.Validate(TestData.OpenFixture("invalid/wrong-content.xml")).Issues;

        issues.Select(issue => (issue.Code, issue.XPath)).ShouldBe([("BANK-001", Statement + "/Ntry/Amt")]);
        issues[0].LineNumber.ShouldNotBeNull();
    }

    private static string CreateWithDate(string date) =>
        TestData.Message(TestData.Balance("OPBD", "1"), TestData.Balance("CLBD", "1"))
            .Replace("<Dt>2030-01-16<", $"<Dt>{date}<", StringComparison.Ordinal);

    private static IReadOnlyList<ValidationIssue> Validate(string xml) =>
        Validator.Validate(TestData.ToStream(xml)).Issues;

    private sealed class MaxAmountRule : IStatementRule
    {
        public string Code => "BANK-001";

        public StatementCheck Start(StatementHeader statement, string xpath, ValidationContext context) => new Check();

        private sealed class Check : StatementCheck
        {
            public override IEnumerable<ValidationIssue> CheckEntry(StatementEntry entry, string xpath) =>
                entry.Amount.Amount >= 1000m
                    ? [new ValidationIssue(ValidationSeverity.Error, "BANK-001", "Too high.") { XPath = xpath + "/Amt" }]
                    : [];
        }
    }
}
