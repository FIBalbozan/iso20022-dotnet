using System.Text;

namespace SepaKit.Camt053.Tests;

internal static class TestData
{
    public const string ValidFixture = "valid/camt.053.001.02.xml";
    public const string ValidFixture08 = "valid/camt.053.001.08.xml";
    public const string Namespace = "urn:iso:std:iso:20022:tech:xsd:camt.053.001.02";

    public static Stream OpenFixture(string name) =>
        File.OpenRead(Path.Combine(AppContext.BaseDirectory, "Fixtures", name));

    public static string ReadFixture(string name = ValidFixture) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", name));

    public static MemoryStream ToStream(string text) => new(Encoding.UTF8.GetBytes(text));

    public static int LineOf(string xml, string text) =>
        xml[..xml.IndexOf(text, StringComparison.Ordinal)].Count(c => c == '\n') + 1;

    public static string Balance(string type, string signedAmount, string currency = "EUR") =>
        $"""<Bal><Tp><CdOrPrtry><Cd>{type}</Cd></CdOrPrtry></Tp>{Amount(signedAmount, currency)}<Dt><Dt>2030-01-16</Dt></Dt></Bal>""";

    public static string Entry(string signedAmount, string status = "BOOK", string currency = "EUR") =>
        $"<Ntry>{Amount(signedAmount, currency)}<Sts>{status}</Sts><BkTxCd/></Ntry>";

    /// <summary>A message in which every balance and entry is on its own line, starting at line 6.</summary>
    public static string Message(params string[] content) =>
        string.Join('\n', Parts(content));

    public static IEnumerable<string> Parts(IEnumerable<string> content) =>
    [
        $"<Document xmlns=\"{Namespace}\"><BkToCstmrStmt>",
        "<GrpHdr><MsgId>M</MsgId><CreDtTm>2030-01-16T20:00:00Z</CreDtTm></GrpHdr>",
        "<Stmt>",
        "<Id>S</Id><CreDtTm>2030-01-16T20:00:00Z</CreDtTm>",
        "<Acct><Id><IBAN>DE89370400440532013000</IBAN></Id></Acct>",
        .. content,
        "</Stmt></BkToCstmrStmt></Document>",
    ];

    private static string Amount(string signedAmount, string currency) =>
        signedAmount.StartsWith('-')
            ? $"<Amt Ccy=\"{currency}\">{signedAmount[1..]}</Amt><CdtDbtInd>DBIT</CdtDbtInd>"
            : $"<Amt Ccy=\"{currency}\">{signedAmount}</Amt><CdtDbtInd>CRDT</CdtDbtInd>";
}
