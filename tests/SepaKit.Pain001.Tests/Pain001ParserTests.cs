using System.Text;

namespace SepaKit.Pain001.Tests;

public class Pain001ParserTests
{
    private const string Fixture = "valid/pain.001.001.03.xml";

    [Fact]
    public void Parse_Fixture_ReadsAllFields()
    {
        using var stream = TestData.OpenFixture(Fixture);
        var message = Pain001Parser.Parse(stream);

        message.MessageId.ShouldBe("MSG-2030-0001");
        message.CreatedAt.ShouldBe(IsoDateTime.Parse("2030-01-15T09:30:00+01:00"));
        message.DeclaredTransactionCount.ShouldBe(3);
        message.DeclaredControlSum.ShouldBe(1350.75m);
        message.InitiatingParty.ShouldBe(new Party
        {
            Name = "Example GmbH",
            Id = new PartyId(PartyKind.Organisation, "CUSTOMER-42") { SchemeCode = "CUST", Issuer = "Example Bank" },
        });
        message.Batches.Count.ShouldBe(2);

        message.Batches[0].ShouldBe(new PaymentBatch
        {
            Id = "SUPPLIERS",
            BatchBooking = false,
            DeclaredTransactionCount = 2,
            DeclaredControlSum = 350.75m,
            ServiceLevel = "SEPA",
            RequestedExecutionDate = new DateOnly(2030, 1, 16),
            Debtor = new Party
            {
                Name = "Example GmbH",
                Address = new PostalAddress
                {
                    StreetName = "Hauptstrasse",
                    BuildingNumber = "1",
                    PostCode = "10115",
                    TownName = "Berlin",
                    Country = "DE",
                },
            },
            DebtorAccount = AccountId.FromIban(TestData.GermanIban),
            DebtorAgent = Bic.Parse("COBADEFFXXX"),
            ChargeBearer = ChargeBearer.ServiceLevel,
            Transfers =
            [
                new CreditTransfer
                {
                    InstructionId = "INSTR-1",
                    EndToEndId = "INVOICE-1",
                    Amount = new Money(100.50m, CurrencyCode.Eur),
                    CreditorAgent = Bic.Parse("ABNANL2A"),
                    Creditor = new Party
                    {
                        Name = "Example B.V.",
                        Address = new PostalAddress { TownName = "Amsterdam", Country = "NL", Lines = ["Damrak 1, 1012 LG"] },
                    },
                    CreditorAccount = AccountId.FromIban(TestData.DutchIban),
                    Purpose = "SUPP",
                    Remittance = RemittanceInformation.FromText("Invoice 1"),
                },
                new CreditTransfer
                {
                    EndToEndId = "INVOICE-2",
                    Amount = new Money(250.25m, CurrencyCode.Eur),
                    Creditor = new Party { Name = "Example SA" },
                    CreditorAccount = AccountId.FromUncheckedIban("BE68539007547034"),
                    Remittance = RemittanceInformation.FromCreditorReference(new CreditorReference("RF18539007547034", "ISO")),
                },
            ],
        });

        message.Batches[1].DebtorAgent.ShouldBeNull();
        message.Batches[1].CategoryPurpose.ShouldBe("SALA");
    }

    [Theory]
    [InlineData("<MsgId>MSG-2030-0001</MsgId>", "", "/Document/CstmrCdtTrfInitn/GrpHdr", 4)]
    [InlineData("<ReqdExctnDt>2030-01-31<", "<ReqdExctnDt>2030<", "/Document/CstmrCdtTrfInitn/PmtInf[2]/ReqdExctnDt", 134)]
    [InlineData("<PmtMtd>TRF<", "<PmtMtd>XXX<", "/Document/CstmrCdtTrfInitn/PmtInf/PmtMtd", 26)]
    [InlineData("<ChrgBr>SLEV<", "<ChrgBr>XXXX<", "/Document/CstmrCdtTrfInitn/PmtInf/ChrgBr", 56)]
    [InlineData(">250.25<", ">1e3<", "/Document/CstmrCdtTrfInitn/PmtInf/CdtTrfTxInf[2]/Amt/InstdAmt", 95)]
    [InlineData("<InstdAmt Ccy=\"EUR\">250.25", "<InstdAmt>250.25", "/Document/CstmrCdtTrfInitn/PmtInf/CdtTrfTxInf[2]/Amt/InstdAmt", 95)]
    public void Parse_BadElement_ThrowsWithLocation(string oldText, string newText, string xpath, int line)
    {
        var exception = Should.Throw<MessageFormatException>(() => Pain001Parser.Parse(ReplaceInFixture(oldText, newText)));

        exception.XPath.ShouldBe(xpath);
        exception.LineNumber.ShouldBe(line);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not xml")]
    [InlineData("<Document/>")]
    [InlineData("<Document xmlns=\"urn:iso:std:iso:20022:tech:xsd:camt.053.001.02\"/>")]
    [InlineData("<!DOCTYPE x []><Document xmlns=\"urn:iso:std:iso:20022:tech:xsd:pain.001.001.03\"/>")]
    public void Parse_OtherDocument_Throws(string text) =>
        Should.Throw<MessageFormatException>(() => Pain001Parser.Parse(new MemoryStream(Encoding.UTF8.GetBytes(text))));

    [Fact]
    public void Parse_AccountWithoutIban_KeepsNumber()
    {
        var message = Pain001Parser.Parse(ReplaceInFixture(
            "<IBAN>NL91ABNA0417164300</IBAN>", "<Othr><Id>12345</Id></Othr>"));

        message.Batches[0].Transfers[0].CreditorAccount.ShouldBe(AccountId.FromOther("12345"));
    }

    [Theory]
    [InlineData("2030-01-31Z")]
    [InlineData("2030-01-31+01:00")]
    public void Parse_DateWithTimeZone_KeepsDate(string date) =>
        Pain001Parser.Parse(ReplaceInFixture("<ReqdExctnDt>2030-01-31<", $"<ReqdExctnDt>{date}<"))
            .Batches[1].RequestedExecutionDate.ShouldBe(new DateOnly(2030, 1, 31));

    private static MemoryStream ReplaceInFixture(string oldText, string newText)
    {
        using var reader = new StreamReader(TestData.OpenFixture(Fixture));
        var xml = reader.ReadToEnd();
        var index = xml.IndexOf(oldText, StringComparison.Ordinal);
        index.ShouldBeGreaterThan(0);
        return new MemoryStream(Encoding.UTF8.GetBytes(string.Concat(xml.AsSpan(0, index), newText, xml.AsSpan(index + oldText.Length))));
    }
}
