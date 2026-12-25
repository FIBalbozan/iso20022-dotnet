using System.Globalization;

namespace SepaKit.Pain001.Rules;

/// <summary>Walks through a message together with the XPath of each part.</summary>
internal static class MessagePaths
{
    public const string Root = "/Document/CstmrCdtTrfInitn";
    public const string GroupHeader = Root + "/GrpHdr";

    public static IEnumerable<(PaymentBatch Batch, string Path)> BatchesWithPath(this Pain001Message message) =>
        message.Batches.Select((batch, index) => (batch, Repeated($"{Root}/PmtInf", index)));

    public static IEnumerable<(CreditTransfer Transfer, string Path)> TransfersWithPath(this Pain001Message message) =>
        message.BatchesWithPath().SelectMany(item =>
            item.Batch.Transfers.Select((transfer, index) => (transfer, Repeated($"{item.Path}/CdtTrfTxInf", index))));

    public static IEnumerable<(Party Party, string Path)> PartiesWithPath(this Pain001Message message)
    {
        yield return (message.InitiatingParty, GroupHeader + "/InitgPty");

        foreach (var (batch, path) in message.BatchesWithPath())
        {
            yield return (batch.Debtor, path + "/Dbtr");
            if (batch.UltimateDebtor is { } ultimateDebtor)
            {
                yield return (ultimateDebtor, path + "/UltmtDbtr");
            }
        }

        foreach (var (transfer, path) in message.TransfersWithPath())
        {
            if (transfer.UltimateDebtor is { } ultimateDebtor)
            {
                yield return (ultimateDebtor, path + "/UltmtDbtr");
            }

            if (transfer.Creditor is { } creditor)
            {
                yield return (creditor, path + "/Cdtr");
            }

            if (transfer.UltimateCreditor is { } ultimateCreditor)
            {
                yield return (ultimateCreditor, path + "/UltmtCdtr");
            }
        }
    }

    /// <summary>All identifications and references.</summary>
    public static IEnumerable<(string Text, string Path)> IdentifiersWithPath(this Pain001Message message)
    {
        yield return (message.MessageId, GroupHeader + "/MsgId");

        foreach (var (batch, path) in message.BatchesWithPath())
        {
            yield return (batch.Id, path + "/PmtInfId");
        }

        foreach (var (transfer, path) in message.TransfersWithPath())
        {
            if (transfer.InstructionId is { } instructionId)
            {
                yield return (instructionId, path + "/PmtId/InstrId");
            }

            yield return (transfer.EndToEndId, path + "/PmtId/EndToEndId");

            var references = transfer.Remittance?.CreditorReferences ?? [];
            for (var i = 0; i < references.Count; i++)
            {
                yield return (references[i].Value, Repeated(path + "/RmtInf/Strd", i) + "/CdtrRefInf/Ref");
            }
        }

        foreach (var (party, path) in message.PartiesWithPath())
        {
            if (party.Id is { } id)
            {
                yield return (id.Value, $"{path}/Id/{(id.Kind == PartyKind.Organisation ? "OrgId" : "PrvtId")}/Othr/Id");
            }
        }
    }

    /// <summary>All names, addresses and remittance texts.</summary>
    public static IEnumerable<(string Text, string Path)> FreeTextsWithPath(this Pain001Message message)
    {
        foreach (var (party, path) in message.PartiesWithPath())
        {
            if (party.Name is { } name)
            {
                yield return (name, path + "/Nm");
            }

            foreach (var part in AddressTexts(party.Address, path + "/PstlAdr"))
            {
                yield return part;
            }
        }

        foreach (var (transfer, path) in message.TransfersWithPath())
        {
            var texts = transfer.Remittance?.Texts ?? [];
            for (var i = 0; i < texts.Count; i++)
            {
                yield return (texts[i], Repeated(path + "/RmtInf/Ustrd", i));
            }
        }
    }

    private static IEnumerable<(string Text, string Path)> AddressTexts(PostalAddress? address, string path)
    {
        if (address is null)
        {
            return [];
        }

        (string? Text, string Path)[] parts =
        [
            (address.StreetName, path + "/StrtNm"),
            (address.BuildingNumber, path + "/BldgNb"),
            (address.PostCode, path + "/PstCd"),
            (address.TownName, path + "/TwnNm"),
            .. address.Lines.Select((line, index) => ((string?)line, Repeated(path + "/AdrLine", index))),
        ];
        return parts.Where(part => part.Text is not null).Select(part => (part.Text!, part.Path));
    }

    private static string Repeated(string path, int index) =>
        index == 0 ? path : string.Create(CultureInfo.InvariantCulture, $"{path}[{index + 1}]");
}
