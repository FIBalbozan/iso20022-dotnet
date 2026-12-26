using System.Globalization;
using System.Xml;
using System.Xml.Linq;
using SepaKit.Shared;

namespace SepaKit.Pain001.Xml;

/// <summary>Maps the XML of a message to the model.</summary>
internal static class MessageReader
{
    /// <summary>The path of the root element.</summary>
    public const string RootPath = "/Document";

    /// <summary>The text that stands for a missing value in SEPA messages.</summary>
    public const string NotProvided = "NOTPROVIDED";

    /// <summary>The code of a structured creditor reference.</summary>
    public const string StructuredCreditorReference = "SCOR";

    /// <summary>Loads XML with line numbers. DTDs and external resources are blocked.</summary>
    /// <exception cref="MessageFormatException">The XML is not well-formed or not a supported message.</exception>
    public static XElement Load(Stream stream)
    {
        var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
        try
        {
            using var reader = XmlReader.Create(stream, settings);
            var root = XDocument.Load(reader, LoadOptions.SetLineInfo | LoadOptions.PreserveWhitespace).Root!;
            return IsSupported(root.Name)
                ? root
                : throw new MessageFormatException(
                    $"The root element '{root.Name.LocalName}' in the namespace '{root.Name.NamespaceName}' is not a supported pain.001 message.")
                {
                    XPath = "/" + root.Name.LocalName,
                    LineNumber = ElementReader.GetLineNumber(root),
                };
        }
        catch (XmlException exception)
        {
            throw new MessageFormatException("The text is not well-formed XML: " + exception.Message, exception)
            {
                LineNumber = exception.LineNumber == 0 ? null : exception.LineNumber,
            };
        }
    }

    /// <summary>Reads a message.</summary>
    /// <param name="root">The root element, as returned by <see cref="Load"/>.</param>
    /// <param name="visited">Receives all elements that are represented in the model.</param>
    public static Pain001Message Read(XElement root, HashSet<XElement> visited)
    {
        var initiation = new ElementReader(root, RootPath, visited).Required("CstmrCdtTrfInitn");
        var header = initiation.Required("GrpHdr");

        return new Pain001Message
        {
            MessageId = header.RequiredText("MsgId"),
            CreatedAt = header.Required("CreDtTm").Convert(IsoDateTime.Parse),
            DeclaredTransactionCount = header.Required("NbOfTxs").Convert(ParseCount),
            DeclaredControlSum = header.Optional("CtrlSum")?.Convert(XmlConvert.ToDecimal),
            InitiatingParty = ReadParty(header.Required("InitgPty")),
            Batches = [.. initiation.All("PmtInf").Select(ReadBatch)],
        };
    }

    private static bool IsSupported(XName root) =>
        root.LocalName == "Document" && Schemas.IsSupported(root.NamespaceName);

    private static PaymentBatch ReadBatch(ElementReader batch)
    {
        var paymentType = batch.Optional("PmtTpInf");
        return new PaymentBatch
        {
            Id = batch.RequiredText("PmtInfId"),
            Method = batch.Required("PmtMtd").Convert(Codes.ParsePaymentMethod),
            BatchBooking = batch.Optional("BtchBookg")?.Convert(XmlConvert.ToBoolean),
            DeclaredTransactionCount = batch.Optional("NbOfTxs")?.Convert(ParseCount),
            DeclaredControlSum = batch.Optional("CtrlSum")?.Convert(XmlConvert.ToDecimal),
            ServiceLevel = ReadCode(paymentType, "SvcLvl"),
            CategoryPurpose = ReadCode(paymentType, "CtgyPurp"),
            RequestedExecutionDate = ReadExecutionDate(batch.Required("ReqdExctnDt")),
            Debtor = ReadParty(batch.Required("Dbtr")),
            DebtorAccount = ReadAccount(batch.Required("DbtrAcct")),
            DebtorAgent = ReadAgent(batch.Required("DbtrAgt")),
            UltimateDebtor = ReadOptionalParty(batch, "UltmtDbtr"),
            ChargeBearer = batch.Optional("ChrgBr")?.Convert(Codes.ParseChargeBearer),
            Transfers = [.. batch.All("CdtTrfTxInf").Select(ReadTransfer)],
        };
    }

    private static CreditTransfer ReadTransfer(ElementReader transfer)
    {
        var id = transfer.Required("PmtId");
        var paymentType = transfer.Optional("PmtTpInf");
        return new CreditTransfer
        {
            InstructionId = id.OptionalText("InstrId"),
            EndToEndId = id.RequiredText("EndToEndId"),
            ServiceLevel = ReadCode(paymentType, "SvcLvl"),
            CategoryPurpose = ReadCode(paymentType, "CtgyPurp"),
            Amount = ReadAmount(transfer.Required("Amt")),
            ChargeBearer = transfer.Optional("ChrgBr")?.Convert(Codes.ParseChargeBearer),
            UltimateDebtor = ReadOptionalParty(transfer, "UltmtDbtr"),
            CreditorAgent = transfer.Optional("CdtrAgt") is { } agent ? ReadAgent(agent) : null,
            Creditor = ReadOptionalParty(transfer, "Cdtr"),
            CreditorAccount = transfer.Optional("CdtrAcct") is { } account ? ReadAccount(account) : null,
            UltimateCreditor = ReadOptionalParty(transfer, "UltmtCdtr"),
            Purpose = ReadCode(transfer, "Purp"),
            Remittance = transfer.Optional("RmtInf") is { } remittance ? ReadRemittance(remittance) : null,
        };
    }

    // Version 03 has only a date. Since version 09 it is either a date or a date with a time. The model has
    // no time, because SEPA does not use it, so DtTm is not marked as read and will be reported.
    private static DateOnly ReadExecutionDate(ElementReader date)
    {
        if (date.Peek("DtTm") is { } dateTime)
        {
            return date.Convert(_ => DateOnly.FromDateTime(IsoDateTime.Parse(dateTime).LocalTime));
        }

        return (date.Optional("Dt") ?? date).Convert(XmlDate.Parse);
    }

    private static Money ReadAmount(ElementReader amount)
    {
        var instructed = amount.Optional("InstdAmt")
            ?? throw amount.CreateException("Only instructed amounts (InstdAmt) are supported.");
        return instructed.Convert(text => new Money(
            XmlConvert.ToDecimal(text),
            CurrencyCode.Parse(instructed.RequiredAttribute("Ccy"))));
    }

    private static Bic? ReadAgent(ElementReader agent)
    {
        var institution = agent.Required("FinInstnId");
        if ((institution.Optional("BIC") ?? institution.Optional("BICFI")) is { } bic)
        {
            return bic.Convert(Bic.Parse);
        }

        // NOTPROVIDED is how SEPA messages say that there is no BIC. Any other identification is not
        // part of the model and must be reported as such, so it is not marked as read.
        if (institution.Peek("Othr", "Id") == NotProvided)
        {
            _ = institution.Required("Othr").Required("Id");
        }

        return null;
    }

    private static AccountId ReadAccount(ElementReader account)
    {
        var id = account.Required("Id");
        return id.OptionalText("IBAN") is { } iban
            ? AccountId.FromUncheckedIban(iban)
            : AccountId.FromOther(id.Required("Othr").RequiredText("Id"));
    }

    private static Party? ReadOptionalParty(ElementReader parent, string name) =>
        parent.Optional(name) is { } party ? ReadParty(party) : null;

    private static Party ReadParty(ElementReader party) => new()
    {
        Name = party.OptionalText("Nm"),
        Address = party.Optional("PstlAdr") is { } address ? ReadAddress(address) : null,
        Id = party.Optional("Id") is { } id ? ReadPartyId(id) : null,
    };

    private static PostalAddress ReadAddress(ElementReader address) => new()
    {
        StreetName = address.OptionalText("StrtNm"),
        BuildingNumber = address.OptionalText("BldgNb"),
        PostCode = address.OptionalText("PstCd"),
        TownName = address.OptionalText("TwnNm"),
        Country = address.OptionalText("Ctry"),
        Lines = [.. address.All("AdrLine").Select(line => line.Text)],
    };

    private static PartyId? ReadPartyId(ElementReader id)
    {
        var organisation = id.Optional("OrgId");
        var other = (organisation ?? id.Optional("PrvtId"))?.Optional("Othr");
        return other is null
            ? null
            : new PartyId(
                organisation is null ? PartyKind.Person : PartyKind.Organisation,
                other.RequiredText("Id"))
            {
                SchemeCode = ReadCode(other, "SchmeNm"),
                Issuer = other.OptionalText("Issr"),
            };
    }

    private static RemittanceInformation ReadRemittance(ElementReader remittance) => new()
    {
        Texts = [.. remittance.All("Ustrd").Select(text => text.Text)],
        CreditorReferences =
        [
            .. remittance.All("Strd")
                .Select(structured => structured.Optional("CdtrRefInf"))
                .OfType<ElementReader>()
                .Select(ReadCreditorReference)
                .OfType<CreditorReference>(),
        ],
    };

    private static CreditorReference? ReadCreditorReference(ElementReader information)
    {
        var type = information.Optional("Tp");
        if (type?.Peek("CdOrPrtry", "Cd") == StructuredCreditorReference)
        {
            _ = type.Required("CdOrPrtry").Required("Cd");
        }

        return information.OptionalText("Ref") is { } reference
            ? new CreditorReference(reference, type?.OptionalText("Issr"))
            : null;
    }

    private static string? ReadCode(ElementReader? parent, string name) => parent?.Optional(name)?.OptionalText("Cd");

    private static long ParseCount(string text) =>
        long.Parse(text, NumberStyles.None, CultureInfo.InvariantCulture);
}
