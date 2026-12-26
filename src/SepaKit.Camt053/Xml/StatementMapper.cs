using System.Globalization;
using System.Xml;
using SepaKit.Shared;

namespace SepaKit.Camt053.Xml;

/// <summary>Maps the XML of the parts of a message to the model.</summary>
internal static class StatementMapper
{
    public static MessageHeader ReadMessageHeader(ElementReader header)
    {
        var pagination = header.Optional("MsgPgntn");
        return new MessageHeader
        {
            MessageId = header.RequiredText("MsgId"),
            CreatedAt = header.Required("CreDtTm").Convert(IsoDateTime.Parse),
            PageNumber = pagination?.Required("PgNb").Convert(ParseInteger),
            IsLastPage = pagination?.Required("LastPgInd").Convert(XmlConvert.ToBoolean),
        };
    }

    public static StatementHeader ReadStatementHeader(ElementReader statement)
    {
        var account = statement.Required("Acct");
        var period = statement.Optional("FrToDt");
        var pagination = statement.Optional("StmtPgntn");
        return new StatementHeader
        {
            Id = statement.RequiredText("Id"),
            PageNumber = pagination?.Required("PgNb").Convert(ParseInteger),
            IsLastPage = pagination?.Required("LastPgInd").Convert(XmlConvert.ToBoolean),
            ElectronicSequenceNumber = statement.Optional("ElctrncSeqNb")?.Convert(XmlConvert.ToDecimal),
            LegalSequenceNumber = statement.Optional("LglSeqNb")?.Convert(XmlConvert.ToDecimal),
            CreatedAt = statement.Optional("CreDtTm")?.Convert(IsoDateTime.Parse),
            From = period?.Required("FrDtTm").Convert(IsoDateTime.Parse),
            To = period?.Required("ToDtTm").Convert(IsoDateTime.Parse),
            Account = ReadAccount(account),
            Currency = account.Optional("Ccy")?.Convert(CurrencyCode.Parse),
            OwnerName = account.Optional("Ownr")?.OptionalText("Nm"),
            Servicer = ReadAgent(account.Optional("Svcr")),
            Balances = [.. statement.All("Bal").Select(ReadBalance)],
        };
    }

    public static StatementEntry ReadEntry(ElementReader entry, AccountId statementAccount)
    {
        var direction = ReadDirection(entry);
        var status = entry.Required("Sts");
        var proprietaryStatus = status.OptionalText("Prtry");
        var isReversal = entry.Optional("RvslInd")?.Convert(XmlConvert.ToBoolean) ?? false;
        return new StatementEntry
        {
            Reference = entry.OptionalText("NtryRef"),
            Amount = ReadMoney(entry.Required("Amt")),
            Direction = direction,
            IsReversal = isReversal,

            // The status is a text in version 02, and an element with a code since version 08.
            Status = proprietaryStatus is null ? status.OptionalText("Cd") ?? status.Text : null,
            ProprietaryStatus = proprietaryStatus,
            BookingDate = ReadOptionalDate(entry, "BookgDt"),
            ValueDate = ReadOptionalDate(entry, "ValDt"),
            ServicerReference = entry.OptionalText("AcctSvcrRef"),
            TransactionCode = ReadTransactionCode(entry.Required("BkTxCd")),
            AdditionalInformation = entry.OptionalText("AddtlNtryInf"),
            Transactions =
            [
                .. entry.All("NtryDtls")
                    .SelectMany(details => details.All("TxDtls"))
                    .Select(details => ReadTransaction(details, statementAccount, direction, isReversal)),
            ],
        };
    }

    private static Balance ReadBalance(ElementReader balance)
    {
        var type = balance.Required("Tp").Required("CdOrPrtry");
        return new Balance
        {
            Type = type.OptionalText("Cd"),
            ProprietaryType = type.OptionalText("Prtry"),
            Amount = ReadMoney(balance.Required("Amt")),
            Direction = ReadDirection(balance),
            Date = ReadDate(balance.Required("Dt")),
        };
    }

    private static TransactionDetails ReadTransaction(
        ElementReader details,
        AccountId statementAccount,
        CreditDebit entryDirection,
        bool isReversal)
    {
        var direction = details.Optional("CdtDbtInd") is null ? (CreditDebit?)null : ReadDirection(details);
        var amount = details.Optional("Amt") ?? details.Optional("AmtDtls")?.Optional("TxAmt")?.Required("Amt");
        var references = details.Optional("Refs");
        var debtor = ReadParty(details, "Dbtr");
        var creditor = ReadParty(details, "Cdtr");
        return new TransactionDetails
        {
            MessageId = references?.OptionalText("MsgId"),
            PaymentInformationId = references?.OptionalText("PmtInfId"),
            InstructionId = references?.OptionalText("InstrId"),
            EndToEndId = references?.OptionalText("EndToEndId"),
            Uetr = references?.OptionalText("UETR"),
            TransactionId = references?.OptionalText("TxId"),
            MandateId = references?.OptionalText("MndtId"),
            ServicerReference = references?.OptionalText("AcctSvcrRef"),
            Amount = amount is null ? null : ReadMoney(amount),
            Direction = direction,
            Debtor = debtor,
            Creditor = creditor,
            Counterparty = FindCounterparty(debtor, creditor, statementAccount, direction ?? entryDirection, isReversal),
            Purpose = details.Optional("Purp")?.OptionalText("Cd"),
            Remittance = details.Optional("RmtInf") is { } remittance ? ReadRemittance(remittance) : null,
            ReturnReason = details.Optional("RtrInf")?.Optional("Rsn")?.OptionalText("Cd"),
            AdditionalInformation = details.OptionalText("AddtlTxInf"),
        };
    }

    private static TransactionParty? FindCounterparty(
        TransactionParty? debtor,
        TransactionParty? creditor,
        AccountId statementAccount,
        CreditDebit direction,
        bool isReversal)
    {
        var ownsDebtorAccount = debtor?.Account == statementAccount;
        var ownsCreditorAccount = creditor?.Account == statementAccount;
        if (ownsDebtorAccount != ownsCreditorAccount)
        {
            return ownsDebtorAccount ? creditor : debtor;
        }

        return (direction == CreditDebit.Credit) != isReversal ? debtor : creditor;
    }

    private static TransactionParty? ReadParty(ElementReader details, string role)
    {
        var parties = details.Optional("RltdPties");
        var element = parties?.Optional(role);

        // Since version 08 the party is wrapped in an element that says whether it is a bank.
        var bank = element?.Optional("Agt");
        var person = element?.Optional("Pty") ?? element;
        var party = new TransactionParty
        {
            Name = (bank?.Required("FinInstnId") ?? person)?.OptionalText("Nm"),
            Account = parties?.Optional(role + "Acct") is { } account ? ReadAccount(account) : null,
            Agent = ReadAgent(details.Optional("RltdAgts")?.Optional(role + "Agt")) ?? ReadAgent(bank),
        };
        return party == new TransactionParty() ? null : party;
    }

    private static BankTransactionCode ReadTransactionCode(ElementReader code)
    {
        var domain = code.Optional("Domn");
        var family = domain?.Optional("Fmly");
        var proprietary = code.Optional("Prtry");
        return new BankTransactionCode
        {
            Domain = domain?.OptionalText("Cd"),
            Family = family?.OptionalText("Cd"),
            SubFamily = family?.OptionalText("SubFmlyCd"),
            ProprietaryCode = proprietary?.OptionalText("Cd"),
            ProprietaryIssuer = proprietary?.OptionalText("Issr"),
        };
    }

    private static RemittanceInformation ReadRemittance(ElementReader remittance) => new()
    {
        Texts = [.. remittance.All("Ustrd").Select(text => text.Text)],
        CreditorReferences =
        [
            .. remittance.All("Strd")
                .Select(structured => structured.Optional("CdtrRefInf"))
                .Where(information => information?.Optional("Ref") is not null)
                .Select(information => new CreditorReference(
                    information!.RequiredText("Ref"),
                    information.Optional("Tp")?.OptionalText("Issr"))),
        ],
    };

    private static AccountId ReadAccount(ElementReader account)
    {
        var id = account.Required("Id");
        return id.OptionalText("IBAN") is { } iban
            ? AccountId.FromUncheckedIban(iban)
            : AccountId.FromOther(id.Required("Othr").RequiredText("Id"));
    }

    private static Bic? ReadAgent(ElementReader? agent)
    {
        var institution = agent?.Required("FinInstnId");
        return (institution?.Optional("BIC") ?? institution?.Optional("BICFI"))?.Convert(Bic.Parse);
    }

    private static Money ReadMoney(ElementReader amount) =>
        amount.Convert(text => new Money(
            XmlConvert.ToDecimal(text),
            CurrencyCode.Parse(amount.RequiredAttribute("Ccy"))));

    private static CreditDebit ReadDirection(ElementReader parent) =>
        parent.Required("CdtDbtInd").Convert(code => code switch
        {
            "CRDT" => CreditDebit.Credit,
            "DBIT" => CreditDebit.Debit,
            _ => throw new FormatException("Unknown credit or debit indicator."),
        });

    private static DateOnly? ReadOptionalDate(ElementReader parent, string name) =>
        parent.Optional(name) is { } date ? ReadDate(date) : null;

    private static DateOnly ReadDate(ElementReader date) =>
        date.Optional("Dt") is { } day
            ? day.Convert(XmlDate.Parse)
            : date.Required("DtTm").Convert(text => DateOnly.FromDateTime(IsoDateTime.Parse(text).LocalTime));

    private static int ParseInteger(string text) => int.Parse(text, NumberStyles.None, CultureInfo.InvariantCulture);
}
