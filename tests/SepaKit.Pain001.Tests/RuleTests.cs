using SepaKit.Validation;

namespace SepaKit.Pain001.Tests;

public class RuleTests
{
    private const string Header = "/Document/CstmrCdtTrfInitn/GrpHdr";
    private const string Batch = "/Document/CstmrCdtTrfInitn/PmtInf";
    private const string First = Batch + "/CdtTrfTxInf";
    private const string Second = Batch + "/CdtTrfTxInf[2]";

    private static readonly Pain001Validator Validator = Pain001Validator.Create(timeProvider: TestData.Clock);

    [Fact]
    public void ValidMessage_HasNoIssues() => Validator.Validate(TestData.CreateMessage()).Issues.ShouldBeEmpty();

    [Fact]
    public void TransactionCount_Wrong_IsReported()
    {
        var message = TestData.CreateMessage();
        ShouldReport(message with { DeclaredTransactionCount = 3 }, Pain001RuleCodes.TransactionCount, Header + "/NbOfTxs");
        ShouldReport(ChangeBatch(b => b with { DeclaredTransactionCount = 1 }), Pain001RuleCodes.TransactionCount, Batch + "/NbOfTxs");
        ShouldPass(ChangeBatch(b => b with { DeclaredTransactionCount = null }));
    }

    [Fact]
    public void ControlSum_Wrong_IsReported()
    {
        var message = TestData.CreateMessage();
        ShouldReport(message with { DeclaredControlSum = 120.51m }, Pain001RuleCodes.ControlSum, Header + "/CtrlSum");
        ShouldReport(ChangeBatch(b => b with { DeclaredControlSum = 120.4999m }), Pain001RuleCodes.ControlSum, Batch + "/CtrlSum");
        ShouldPass(message with { DeclaredControlSum = 120.500m });
        ShouldPass(message with { DeclaredControlSum = null });
    }

    [Theory]
    [InlineData("DE88370400440532013000", "check digits")]
    [InlineData("DE8937040044053201300", "length")]
    [InlineData("XX89370400440532013000", "country")]
    [InlineData("?", "country code and two check digits")]
    public void Iban_Invalid_IsReportedWithoutNumber(string iban, string reason)
    {
        var message = ChangeSecond(t => t with { CreditorAccount = AccountId.FromUncheckedIban(iban) });

        var issue = ShouldReport(message, Pain001RuleCodes.Iban, Second + "/CdtrAcct/Id/IBAN");
        issue.Message.ShouldContain(reason);
        issue.Message.ShouldNotContain(iban);
    }

    [Fact]
    public void Iban_OtherAccountNumber_IsReported() =>
        ShouldReport(ChangeBatch(b => b with { DebtorAccount = AccountId.FromOther("1") }), Pain001RuleCodes.Iban, Batch + "/DbtrAcct/Id/Othr/Id");

    [Fact]
    public void CharacterSet_UnsupportedCharacter_IsReported()
    {
        var address = new PostalAddress { StreetName = "Straße", TownName = "Berlin", Country = "DE", Lines = ["ok", "Köln"] };

        ShouldReport(ChangeSecond(t => t with { Creditor = new Party { Name = "Müller" } }), Pain001RuleCodes.CharacterSet, Second + "/Cdtr/Nm");
        ShouldReport(ChangeSecond(t => t with { Remittance = RemittanceInformation.FromText("A&B") }), Pain001RuleCodes.CharacterSet, Second + "/RmtInf/Ustrd");
        ShouldReport(ChangeSecond(t => t with { EndToEndId = "É" }), Pain001RuleCodes.CharacterSet, Second + "/PmtId/EndToEndId");
        Validate(ChangeBatch(b => b with { Debtor = new Party { Name = "X", Address = address } }))
            .Select(issue => issue.XPath).ShouldBe([Batch + "/Dbtr/PstlAdr/StrtNm", Batch + "/Dbtr/PstlAdr/AdrLine[2]"]);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(35, true)]
    [InlineData(36, false)]
    public void IdentifierLength_IsChecked(int length, bool valid)
    {
        var message = ChangeSecond(t => t with { InstructionId = new string('A', length) });

        if (valid)
        {
            ShouldPass(message);
        }
        else
        {
            ShouldReport(message, Pain001RuleCodes.IdentifierLength, Second + "/PmtId/InstrId");
        }
    }

    [Theory]
    [InlineData("/A")]
    [InlineData("A/")]
    [InlineData("A//B")]
    public void IdentifierSlashes_AreReported(string id)
    {
        var party = new Party { Name = "X", Id = new PartyId(PartyKind.Person, id) };
        var reference = RemittanceInformation.FromCreditorReference(new CreditorReference(id));

        ShouldReport(TestData.CreateMessage() with { MessageId = id }, Pain001RuleCodes.IdentifierSlashes, Header + "/MsgId");
        ShouldReport(ChangeBatch(b => b with { Id = id }), Pain001RuleCodes.IdentifierSlashes, Batch + "/PmtInfId");
        ShouldReport(ChangeSecond(t => t with { EndToEndId = id }), Pain001RuleCodes.IdentifierSlashes, Second + "/PmtId/EndToEndId");
        ShouldReport(ChangeSecond(t => t with { UltimateCreditor = party }), Pain001RuleCodes.IdentifierSlashes, Second + "/UltmtCdtr/Id/PrvtId/Othr/Id");
        ShouldReport(ChangeSecond(t => t with { Remittance = reference }), Pain001RuleCodes.IdentifierSlashes, Second + "/RmtInf/Strd/CdtrRefInf/Ref");
    }

    [Fact]
    public void IdentifierSlashes_InsideOrInFreeText_AreAllowed()
    {
        ShouldPass(ChangeSecond(t => t with { EndToEndId = "A/B/C" }));
        ShouldPass(ChangeSecond(t => t with { Remittance = RemittanceInformation.FromText("/A//B/") }));
    }

    [Fact]
    public void UniqueBatchId_Duplicate_IsReported()
    {
        var message = TestData.CreateMessage();
        var batch = message.Batches[0];
        var twoBatches = message with { DeclaredTransactionCount = 4, DeclaredControlSum = null };
        var otherTransfers = EquatableList.Create<CreditTransfer>(
            batch.Transfers.Select(t => t with { EndToEndId = t.EndToEndId + "-B" }).ToArray());

        ShouldReport(
            twoBatches with { Batches = [batch, batch with { Transfers = otherTransfers }] },
            Pain001RuleCodes.UniqueBatchId,
            "/Document/CstmrCdtTrfInitn/PmtInf[2]/PmtInfId");
        ShouldPass(twoBatches with { Batches = [batch, batch with { Id = "BATCH-2", Transfers = otherTransfers }] });
    }

    [Fact]
    public void UniqueEndToEndId_Duplicate_IsOnlyAWarning()
    {
        var message = ChangeSecond(t => t with { EndToEndId = "E2E-1" });

        ShouldReport(message, Pain001RuleCodes.UniqueEndToEndId, Second + "/PmtId/EndToEndId")
            .Severity.ShouldBe(ValidationSeverity.Warning);
        Validator.Validate(message).IsValid.ShouldBeTrue();
    }

    [Fact]
    public void UniqueEndToEndId_NotProvided_CanRepeat() =>
        ShouldPass(ChangeBatch(b => b with
        {
            Transfers = [b.Transfers[0] with { EndToEndId = "NOTPROVIDED" }, b.Transfers[1] with { EndToEndId = "NOTPROVIDED" }],
        }));

    [Theory]
    [InlineData("0.01", true)]
    [InlineData("999999999.99", true)]
    [InlineData("0", false)]
    [InlineData("-1", false)]
    [InlineData("1000000000", false)]
    [InlineData("1.001", false)]
    [InlineData("1.000", false)]
    public void Amount_IsChecked(string text, bool valid)
    {
        var amount = new Money(decimal.Parse(text, System.Globalization.CultureInfo.InvariantCulture), CurrencyCode.Eur);
        var message = ChangeSecond(t => t with { Amount = amount }) with { DeclaredControlSum = null };
        message = message with { Batches = [message.Batches[0] with { DeclaredControlSum = null }] };

        if (valid)
        {
            ShouldPass(message);
        }
        else
        {
            ShouldReport(message, Pain001RuleCodes.Amount, Second + "/Amt/InstdAmt");
        }
    }

    [Fact]
    public void Currency_NotEuro_IsReported() =>
        ShouldReport(ChangeSecond(t => t with { Amount = new Money(20m, CurrencyCode.Parse("CHF")) }), Pain001RuleCodes.Currency, Second + "/Amt/InstdAmt");

    [Fact]
    public void ExecutionDate_InThePast_IsReported()
    {
        ShouldReport(ChangeBatch(b => b with { RequestedExecutionDate = new DateOnly(2030, 1, 14) }), Pain001RuleCodes.ExecutionDate, Batch + "/ReqdExctnDt");
        ShouldPass(ChangeBatch(b => b with { RequestedExecutionDate = new DateOnly(2030, 1, 15) }));
    }

    [Fact]
    public void SchemeCodes_NotSepa_AreReported()
    {
        ShouldReport(ChangeBatch(b => b with { Method = PaymentMethod.Cheque }), Pain001RuleCodes.PaymentMethod, Batch + "/PmtMtd");
        ShouldReport(ChangeBatch(b => b with { ServiceLevel = "URGP" }), Pain001RuleCodes.ServiceLevel, Batch + "/PmtTpInf/SvcLvl/Cd");
        ShouldReport(ChangeSecond(t => t with { ServiceLevel = "URGP" }), Pain001RuleCodes.ServiceLevel, Second + "/PmtTpInf/SvcLvl/Cd");
        ShouldReport(ChangeBatch(b => b with { ChargeBearer = ChargeBearer.Shared }), Pain001RuleCodes.ChargeBearer, Batch + "/ChrgBr");
        ShouldReport(ChangeSecond(t => t with { ChargeBearer = ChargeBearer.Debtor }), Pain001RuleCodes.ChargeBearer, Second + "/ChrgBr");
        ShouldPass(ChangeBatch(b => b with { ServiceLevel = null, ChargeBearer = null }));
    }

    [Fact]
    public void RequiredParties_Missing_AreReported()
    {
        ShouldReport(ChangeBatch(b => b with { Debtor = new Party() }), Pain001RuleCodes.RequiredParties, Batch + "/Dbtr/Nm");
        ShouldReport(ChangeSecond(t => t with { Creditor = null }), Pain001RuleCodes.RequiredParties, Second + "/Cdtr/Nm");
        ShouldReport(ChangeSecond(t => t with { CreditorAccount = null }), Pain001RuleCodes.RequiredParties, Second + "/CdtrAcct");
    }

    [Fact]
    public void Lengths_TooLong_AreReported()
    {
        var threeLines = new Party { Name = "X", Address = new PostalAddress { TownName = "Berlin", Country = "DE", Lines = ["1", "2", "3"] } };

        ShouldPass(ChangeSecond(t => t with { Creditor = new Party { Name = new string('A', 70) } }));
        ShouldReport(ChangeSecond(t => t with { Creditor = new Party { Name = new string('A', 71) } }), Pain001RuleCodes.NameLength, Second + "/Cdtr/Nm");
        ShouldReport(ChangeSecond(t => t with { Creditor = threeLines }), Pain001RuleCodes.AddressLines, Second + "/Cdtr/PstlAdr/AdrLine[3]");
    }

    [Theory]
    [InlineData("Berlin", "DE", true)]
    [InlineData("Berlin", null, false)]
    [InlineData(null, "DE", false)]
    public void Address_WithoutTownOrCountry_IsOnlyAWarning(string? town, string? country, bool complete)
    {
        var address = new PostalAddress { TownName = town, Country = country, Lines = ["Hauptstrasse 1"] };
        var message = ChangeSecond(t => t with { Creditor = new Party { Name = "X", Address = address } });

        if (complete)
        {
            ShouldPass(message);
        }
        else
        {
            ShouldReport(message, Pain001RuleCodes.UnstructuredAddress, Second + "/Cdtr/PstlAdr")
                .Severity.ShouldBe(ValidationSeverity.Warning);
        }
    }

    [Fact]
    public void Remittance_MoreThanSepaAllows_IsReported()
    {
        var both = new RemittanceInformation { Texts = ["A"], CreditorReferences = [new CreditorReference("B")] };

        ShouldPass(ChangeSecond(t => t with { Remittance = RemittanceInformation.FromText(new string('A', 140)) }));
        ShouldReport(ChangeSecond(t => t with { Remittance = RemittanceInformation.FromText(new string('A', 141)) }), Pain001RuleCodes.Remittance, Second + "/RmtInf/Ustrd");
        ShouldReport(ChangeSecond(t => t with { Remittance = both }), Pain001RuleCodes.Remittance, Second + "/RmtInf");
        ShouldReport(ChangeSecond(t => t with { Remittance = new RemittanceInformation { Texts = ["A", "B"] } }), Pain001RuleCodes.Remittance, Second + "/RmtInf");
    }

    [Fact]
    public void FirstTransfer_HasPathWithoutPosition() =>
        ShouldReport(
            ChangeBatch(b => b with { Transfers = [b.Transfers[0] with { UltimateDebtor = new Party { Name = "Ü" } }, b.Transfers[1]] }),
            Pain001RuleCodes.CharacterSet,
            First + "/UltmtDbtr/Nm");

    private static IReadOnlyList<ValidationIssue> Validate(Pain001Message message) => Validator.Validate(message).Issues;

    private static void ShouldPass(Pain001Message message) => Validate(message).ShouldBeEmpty();

    private static ValidationIssue ShouldReport(Pain001Message message, string code, string xpath)
    {
        var issue = Validate(message).ShouldHaveSingleItem();
        issue.Code.ShouldBe(code);
        issue.XPath.ShouldBe(xpath);
        issue.LineNumber.ShouldBeNull();
        return issue;
    }

    private static Pain001Message ChangeBatch(Func<PaymentBatch, PaymentBatch> change)
    {
        var message = TestData.CreateMessage();
        return message with { Batches = [change(message.Batches[0])] };
    }

    private static Pain001Message ChangeSecond(Func<CreditTransfer, CreditTransfer> change) =>
        ChangeBatch(batch => batch with { Transfers = [batch.Transfers[0], change(batch.Transfers[1])] });
}
