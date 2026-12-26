namespace SepaKit.Camt053.Tests;

public class Camt053ReaderTests
{
    private static readonly AccountId OwnAccount = AccountId.FromUncheckedIban("DE89370400440532013000");

    [Fact]
    public void ReadStatements_Fixture_ReadsHeaders()
    {
        using var stream = TestData.OpenFixture(TestData.ValidFixture);
        using var reader = Camt053Reader.Create(stream);
        var statements = reader.ReadStatements().ToList();

        statements.Count.ShouldBe(2);
        statements[0].Message.ShouldBe(new MessageHeader
        {
            MessageId = "STMT-MSG-1",
            CreatedAt = IsoDateTime.Parse("2030-01-16T20:00:00+01:00"),
            PageNumber = 1,
            IsLastPage = true,
        });
        statements[0].Header.ShouldBe(new StatementHeader
        {
            Id = "STMT-1",
            ElectronicSequenceNumber = 16,
            LegalSequenceNumber = 3,
            CreatedAt = IsoDateTime.Parse("2030-01-16T20:00:00"),
            From = IsoDateTime.Parse("2030-01-16T00:00:00"),
            To = IsoDateTime.Parse("2030-01-16T23:59:59"),
            Account = OwnAccount,
            Currency = CurrencyCode.Eur,
            OwnerName = "Example GmbH",
            Servicer = Bic.Parse("COBADEFFXXX"),
            Balances =
            [
                new Balance
                {
                    Type = BalanceTypes.OpeningBooked,
                    Amount = new Money(100m, CurrencyCode.Eur),
                    Direction = CreditDebit.Debit,
                    Date = new DateOnly(2030, 1, 16),
                },
                new Balance
                {
                    Type = BalanceTypes.ClosingBooked,
                    Amount = new Money(849.50m, CurrencyCode.Eur),
                    Direction = CreditDebit.Credit,
                    Date = new DateOnly(2030, 1, 16),
                },
                new Balance
                {
                    ProprietaryType = "LIMIT",
                    Amount = new Money(5000m, CurrencyCode.Eur),
                    Direction = CreditDebit.Credit,
                    Date = new DateOnly(2030, 1, 16),
                },
            ],
        });
        statements[0].Header.Balances[0].SignedAmount.ShouldBe(-100m);
        statements[1].Header.Account.ShouldBe(AccountId.FromOther("12345"));
        statements[1].Message.ShouldBe(statements[0].Message);
    }

    [Fact]
    public void ReadEntries_Fixture_ReadsAllFields()
    {
        var entries = ReadFirstStatement();
        var debtor = new TransactionParty
        {
            Name = "Example B.V.",
            Account = AccountId.FromUncheckedIban("NL91ABNA0417164300"),
            Agent = Bic.Parse("ABNANL2A"),
        };

        entries.Select(entry => entry.SignedAmount).ShouldBe([1000m, -75.50m, 25m, -999.99m]);
        entries[0].ShouldBe(new StatementEntry
        {
            Reference = "1",
            Amount = new Money(1000m, CurrencyCode.Eur),
            Direction = CreditDebit.Credit,
            Status = EntryStatuses.Booked,
            BookingDate = new DateOnly(2030, 1, 16),
            ValueDate = new DateOnly(2030, 1, 17),
            ServicerReference = "BANK-1",
            TransactionCode = new BankTransactionCode
            {
                Domain = "PMNT",
                Family = "RCDT",
                SubFamily = "ESCT",
                ProprietaryCode = "NTRF+166",
                ProprietaryIssuer = "DK",
            },
            AdditionalInformation = "SEPA credit transfer",
            Transactions =
            [
                new TransactionDetails
                {
                    MessageId = "MSG-1",
                    PaymentInformationId = "BATCH-1",
                    InstructionId = "INSTR-1",
                    EndToEndId = "INVOICE-1",
                    TransactionId = "TX-1",
                    MandateId = "MANDATE-1",
                    ServicerReference = "BANK-1-1",
                    Amount = new Money(1000m, CurrencyCode.Eur),
                    Debtor = debtor,
                    Creditor = new TransactionParty { Name = "Example GmbH" },
                    Counterparty = debtor,
                    Purpose = "SUPP",
                    Remittance = new RemittanceInformation
                    {
                        Texts = ["Invoice 1"],
                        CreditorReferences = [new CreditorReference("RF18539007547034", "ISO")],
                    },
                    AdditionalInformation = "Details",
                },
            ],
        });
        entries[1].BookingDate.ShouldBe(new DateOnly(2030, 1, 16));
        entries[1].Transactions.Select(t => t.Counterparty?.Name).ShouldBe(["Supplier One", "Supplier Two"]);
        entries[2].IsReversal.ShouldBeTrue();
        entries[2].Transactions[0].Counterparty?.Name.ShouldBe("Closed Account Ltd");
        entries[2].Transactions[0].ReturnReason.ShouldBe("AC04");
        entries[3].Status.ShouldBe(EntryStatuses.Pending);
        entries[3].Transactions.ShouldBeEmpty();
    }

    [Fact]
    public void Read_Version08_ReturnsTheSameAsVersion02() =>
        ReadAll(TestData.ReadFixture(TestData.ValidFixture08)).ShouldBe(ReadAll(TestData.ReadFixture()));

    [Fact]
    public void Read_ElementsAddedInVersion08_AreInTheModel()
    {
        var xml = TestData.ReadFixture(TestData.ValidFixture08);
        xml = Insert(xml, after: "<Id>STMT-1</Id>", "<StmtPgntn><PgNb>2</PgNb><LastPgInd>false</LastPgInd></StmtPgntn>");
        xml = Insert(xml, after: "<EndToEndId>INVOICE-1</EndToEndId>", "<UETR>3f0c2f5e-1b7a-4c3e-9d2a-0123456789ab</UETR>");
        xml = Insert(xml, after: "</Refs>", "<Amt Ccy=\"EUR\">999.00</Amt><CdtDbtInd>DBIT</CdtDbtInd>");
        xml = xml.Replace("<Cd>PDNG</Cd>", "<Prtry>LATER</Prtry>", StringComparison.Ordinal);
        Camt053Validator.Create(rules => rules.Disable(Camt053RuleCodes.BalanceNotCheckable))
            .Validate(TestData.ToStream(xml)).Issues.ShouldBeEmpty();

        var (header, entries) = ReadAll(xml).First();

        header.PageNumber.ShouldBe(2);
        header.IsLastPage.ShouldBe(false);
        var transaction = entries[0].Transactions[0];
        transaction.Uetr.ShouldBe("3f0c2f5e-1b7a-4c3e-9d2a-0123456789ab");
        transaction.Amount.ShouldBe(new Money(999m, CurrencyCode.Eur));
        transaction.Direction.ShouldBe(CreditDebit.Debit);
        transaction.Counterparty.ShouldBe(transaction.Creditor);
        entries[3].Status.ShouldBeNull();
        entries[3].ProprietaryStatus.ShouldBe("LATER");
    }

    [Fact]
    public void Read_PartyIsABank_HasNameAndBic()
    {
        var xml = System.Text.RegularExpressions.Regex.Replace(
            TestData.ReadFixture(TestData.ValidFixture08),
            @"<Pty>\s*<Nm>Supplier One</Nm>\s*</Pty>",
            "<Agt><FinInstnId><BICFI>ABNANL2A</BICFI><Nm>Example Bank</Nm></FinInstnId></Agt>");
        Camt053Validator.Create().Validate(TestData.ToStream(xml)).Issues.ShouldBeEmpty();

        ReadAll(xml).First().Entries[1].Transactions[0].Counterparty
            .ShouldBe(new TransactionParty { Name = "Example Bank", Agent = Bic.Parse("ABNANL2A") });
    }

    [Theory]
    [InlineData("CRDT", "DE89370400440532013000", "NL91ABNA0417164300", "Creditor")]
    [InlineData("DBIT", "NL91ABNA0417164300", "DE89370400440532013000", "Debtor")]
    [InlineData("CRDT", "NL91ABNA0417164300", "BE68539007547034", "Debtor")]
    [InlineData("DBIT", "NL91ABNA0417164300", "BE68539007547034", "Creditor")]
    public void Counterparty_PrefersAccountOverDirection(string direction, string debtorIban, string creditorIban, string expected)
    {
        var xml = TestData.Message($"""
            <Ntry><Amt Ccy="EUR">1</Amt><CdtDbtInd>{direction}</CdtDbtInd><Sts>BOOK</Sts><BkTxCd/><NtryDtls><TxDtls><RltdPties>
            <Dbtr><Nm>Debtor</Nm></Dbtr><DbtrAcct><Id><IBAN>{debtorIban}</IBAN></Id></DbtrAcct>
            <Cdtr><Nm>Creditor</Nm></Cdtr><CdtrAcct><Id><IBAN>{creditorIban}</IBAN></Id></CdtrAcct>
            </RltdPties></TxDtls></NtryDtls></Ntry>
            """);
        using var reader = Camt053Reader.Create(TestData.ToStream(xml));

        reader.ReadStatements().First().ReadEntries().Single().Transactions[0].Counterparty?.Name.ShouldBe(expected);
    }

    [Fact]
    public async Task ReadAsync_ReturnsTheSameAsSync()
    {
        using var stream = new AsyncOnlyStream(TestData.ReadFixture());
        using var reader = Camt053Reader.Create(stream);
        var headers = new List<StatementHeader>();
        var entries = new List<StatementEntry>();

        await foreach (var statement in reader.ReadStatementsAsync(TestContext.Current.CancellationToken))
        {
            headers.Add(statement.Header);
            await foreach (var entry in statement.ReadEntriesAsync(TestContext.Current.CancellationToken))
            {
                entries.Add(entry);
            }
        }

        headers.Count.ShouldBe(2);
        entries.ShouldBe(ReadFirstStatement());
    }

    [Fact]
    public async Task ReadEntriesAsync_Cancelled_Throws()
    {
        using var cancellation = new CancellationTokenSource();
        using var reader = Camt053Reader.Create(TestData.ToStream(TestData.ReadFixture()));

        await Should.ThrowAsync<OperationCanceledException>(async () =>
        {
            await foreach (var statement in reader.ReadStatementsAsync(cancellation.Token))
            {
                await foreach (var _ in statement.ReadEntriesAsync(cancellation.Token))
                {
                    await cancellation.CancelAsync();
                }
            }
        });
    }

    [Fact]
    public void ReadStatements_EntriesPartlyRead_SkipsTheRest()
    {
        using var reader = Camt053Reader.Create(TestData.ToStream(TestData.ReadFixture()));
        var ids = new List<string>();

        foreach (var statement in reader.ReadStatements())
        {
            ids.Add(statement.Header.Id);
            _ = statement.ReadEntries().Take(1).Count();
        }

        ids.ShouldBe(["STMT-1", "STMT-2"]);
    }

    [Fact]
    public void ReadEntries_Twice_Throws()
    {
        using var reader = Camt053Reader.Create(TestData.ToStream(TestData.ReadFixture()));
        var statement = reader.ReadStatements().First();
        statement.ReadEntries().Count().ShouldBe(4);

        Should.Throw<InvalidOperationException>(() => statement.ReadEntries()).Message.ShouldContain("only once");
        Should.Throw<InvalidOperationException>(() => statement.ReadEntriesAsync()).Message.ShouldContain("only once");
    }

    [Fact]
    public void ReadEntries_AfterReaderMovedOn_Throws()
    {
        using var reader = Camt053Reader.Create(TestData.ToStream(TestData.ReadFixture()));
        var statements = reader.ReadStatements().ToList();

        // Also for the last statement: an empty list would look like a statement without entries.
        foreach (var statement in statements)
        {
            Should.Throw<InvalidOperationException>(() => statement.ReadEntries()).Message.ShouldContain("moved past");
        }
    }

    [Theory]
    [InlineData("<Id>STMT-2</Id>", "", "/Document/BkToCstmrStmt/Stmt[2]", "<Id>STMT-2</Id>", -1)]
    [InlineData("<Sts>PDNG</Sts>", "", "/Document/BkToCstmrStmt/Stmt/Ntry[4]", "<Amt Ccy=\"EUR\">999.99", -1)]
    [InlineData(">75.50<", ">x<", "/Document/BkToCstmrStmt/Stmt/Ntry[2]/Amt", ">75.50<", 0)]
    [InlineData("<Amt Ccy=\"EUR\">75.50", "<Amt>75.50", "/Document/BkToCstmrStmt/Stmt/Ntry[2]/Amt", ">75.50<", 0)]
    [InlineData("<CdtDbtInd>DBIT", "<CdtDbtInd>X", "/Document/BkToCstmrStmt/Stmt/Bal/CdtDbtInd", "<CdtDbtInd>DBIT", 0)]
    [InlineData("<MsgId>STMT-MSG-1</MsgId>", "", "/Document/BkToCstmrStmt/GrpHdr", "<MsgId>STMT-MSG-1", -1)]
    public void Read_BadElement_ThrowsWithLocation(string oldText, string newText, string xpath, string lineText, int lineOffset)
    {
        var original = TestData.ReadFixture();
        var index = original.IndexOf(oldText, StringComparison.Ordinal);
        var xml = original[..index] + newText + original[(index + oldText.Length)..];

        var exception = Should.Throw<MessageFormatException>(() => ReadEverything(xml));

        exception.XPath.ShouldBe(xpath);
        exception.LineNumber.ShouldBe(TestData.LineOf(original, lineText) + lineOffset);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not xml")]
    [InlineData("<Document/>")]
    [InlineData("<Document xmlns=\"urn:iso:std:iso:20022:tech:xsd:pain.001.001.03\"/>")]
    [InlineData("<Document xmlns=\"" + TestData.Namespace + "\"/>")]
    [InlineData("<Document xmlns=\"" + TestData.Namespace + "\"></Document>")]
    [InlineData("<Document xmlns=\"" + TestData.Namespace + "\"><BkToCstmrStmt/></Document>")]
    [InlineData("<Document xmlns=\"" + TestData.Namespace + "\"><BkToCstmrStmt><Stmt/></BkToCstmrStmt></Document>")]
    [InlineData("<!DOCTYPE x []><Document xmlns=\"" + TestData.Namespace + "\"/>")]
    public void Read_OtherDocument_Throws(string xml) =>
        Should.Throw<MessageFormatException>(() => ReadEverything(xml));

    [Fact]
    public void Read_TruncatedInsideEntry_ReturnsEarlierEntriesFirst()
    {
        var xml = TestData.ReadFixture();
        using var reader = Camt053Reader.Create(TestData.ToStream(xml[..xml.IndexOf("Supplier Two", StringComparison.Ordinal)]));
        using var entries = reader.ReadStatements().First().ReadEntries().GetEnumerator();

        entries.MoveNext().ShouldBeTrue();
        Should.Throw<MessageFormatException>(() => entries.MoveNext()).LineNumber.ShouldNotBeNull();
    }

    [Fact]
    public void Dispose_LeavesStreamOpen()
    {
        using var stream = TestData.ToStream(TestData.ReadFixture());

        using (var reader = Camt053Reader.Create(stream))
        {
            reader.ReadStatements().Count().ShouldBe(2);
        }

        stream.CanRead.ShouldBeTrue();
    }

    private static string Insert(string xml, string after, string text)
    {
        var index = xml.IndexOf(after, StringComparison.Ordinal);
        index.ShouldBeGreaterThan(0);
        return xml.Insert(index + after.Length, text);
    }

    private static List<(StatementHeader Header, EquatableList<StatementEntry> Entries)> ReadAll(string xml)
    {
        using var reader = Camt053Reader.Create(TestData.ToStream(xml));
        return reader.ReadStatements()
            .Select(statement => (statement.Header, (EquatableList<StatementEntry>)[.. statement.ReadEntries()]))
            .ToList();
    }

    private static List<StatementEntry> ReadFirstStatement()
    {
        using var reader = Camt053Reader.Create(TestData.ToStream(TestData.ReadFixture()));
        return reader.ReadStatements().First().ReadEntries().ToList();
    }

    private static void ReadEverything(string xml)
    {
        using var reader = Camt053Reader.Create(TestData.ToStream(xml));
        foreach (var statement in reader.ReadStatements())
        {
            _ = statement.ReadEntries().Count();
        }
    }
}
