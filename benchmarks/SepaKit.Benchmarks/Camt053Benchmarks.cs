using System.Globalization;
using System.Text;
using System.Xml.Linq;
using BenchmarkDotNet.Attributes;
using SepaKit.Camt053;
using SepaKit.Validation;

namespace SepaKit.Benchmarks;

/// <summary>Statements with one transaction per entry.</summary>
[MemoryDiagnoser]
public class Camt053Benchmarks
{
    private readonly Camt053Validator _validator = Camt053Validator.Create();
    private MemoryStream _xml = null!;

    [Params(1_000, 100_000)]
    public int Entries { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _xml = new MemoryStream(Encoding.UTF8.GetBytes(CreateStatement(Entries)));

        if (Validate().Issues.Count > 0)
        {
            throw new InvalidOperationException("The statement must be valid, or the benchmark measures the wrong thing.");
        }
    }

    /// <summary>For comparison: only loads the document, without reading any value from it.</summary>
    [Benchmark(Baseline = true)]
    public XDocument LoadXDocument()
    {
        _xml.Position = 0;
        return XDocument.Load(_xml);
    }

    [Benchmark]
    public decimal ReadEntries()
    {
        _xml.Position = 0;
        using var reader = Camt053Reader.Create(_xml);
        var sum = 0m;
        foreach (var statement in reader.ReadStatements())
        {
            foreach (var entry in statement.ReadEntries())
            {
                sum += entry.SignedAmount;
            }
        }

        return sum;
    }

    [Benchmark]
    public ValidationResult Validate()
    {
        _xml.Position = 0;
        return _validator.Validate(_xml);
    }

    private static string CreateStatement(int entries)
    {
        var xml = new StringBuilder();
        xml.Append("""
            <Document xmlns="urn:iso:std:iso:20022:tech:xsd:camt.053.001.08"><BkToCstmrStmt>
            <GrpHdr><MsgId>MSG-1</MsgId><CreDtTm>2030-01-16T20:00:00Z</CreDtTm></GrpHdr>
            <Stmt><Id>STMT-1</Id><CreDtTm>2030-01-16T20:00:00Z</CreDtTm>
            <Acct><Id><IBAN>DE89370400440532013000</IBAN></Id></Acct>
            """);
        AppendBalance("OPBD", 0);
        AppendBalance("CLBD", entries);
        for (var i = 1; i <= entries; i++)
        {
            xml.Append(CultureInfo.InvariantCulture, $"""
                <Ntry><Amt Ccy="EUR">1.00</Amt><CdtDbtInd>CRDT</CdtDbtInd><Sts><Cd>BOOK</Cd></Sts>
                <BookgDt><Dt>2030-01-16</Dt></BookgDt><ValDt><Dt>2030-01-16</Dt></ValDt><BkTxCd/>
                <NtryDtls><TxDtls><Refs><EndToEndId>INVOICE-{i}</EndToEndId></Refs>
                <RltdPties><Dbtr><Pty><Nm>Example B.V.</Nm></Pty></Dbtr>
                <DbtrAcct><Id><IBAN>NL91ABNA0417164300</IBAN></Id></DbtrAcct></RltdPties>
                <RmtInf><Ustrd>Invoice {i}</Ustrd></RmtInf></TxDtls></NtryDtls></Ntry>
                """);
        }

        return xml.Append("</Stmt></BkToCstmrStmt></Document>").ToString();

        void AppendBalance(string type, int amount) => xml.Append(CultureInfo.InvariantCulture, $"""
            <Bal><Tp><CdOrPrtry><Cd>{type}</Cd></CdOrPrtry></Tp><Amt Ccy="EUR">{amount}</Amt>
            <CdtDbtInd>CRDT</CdtDbtInd><Dt><Dt>2030-01-16</Dt></Dt></Bal>
            """);
    }
}
