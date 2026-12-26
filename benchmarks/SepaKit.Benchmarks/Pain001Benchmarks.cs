using BenchmarkDotNet.Attributes;
using SepaKit.Pain001;
using SepaKit.Validation;

namespace SepaKit.Benchmarks;

/// <summary>Payment files with one batch.</summary>
[MemoryDiagnoser]
public class Pain001Benchmarks
{
    private readonly Pain001Validator _validator = Pain001Validator.Create();
    private readonly MemoryStream _output = new();
    private Pain001Message _message = null!;
    private MemoryStream _xml = null!;

    [Params(100, 10_000)]
    public int Transfers { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _message = CreateMessage(Transfers);
        _xml = new MemoryStream();
        Pain001Writer.Write(_message, _xml, Pain001Version.V09);

        if (Validate().Issues.Count > 0)
        {
            throw new InvalidOperationException("The message must be valid, or the benchmark measures the wrong thing.");
        }
    }

    [Benchmark]
    public void Write()
    {
        _output.Position = 0;
        Pain001Writer.Write(_message, _output, Pain001Version.V09);
    }

    [Benchmark]
    public Pain001Message Parse()
    {
        _xml.Position = 0;
        return Pain001Parser.Parse(_xml);
    }

    [Benchmark]
    public ValidationResult Validate()
    {
        _xml.Position = 0;
        return _validator.Validate(_xml);
    }

    private static Pain001Message CreateMessage(int transfers) =>
        Pain001Builder.Create("MSG-1")
            .InitiatingParty("Example GmbH")
            .AddBatch("BATCH-1", batch =>
            {
                batch.Debtor("Example GmbH", Iban.Parse("DE89370400440532013000"))
                    .ExecuteOn(new DateOnly(2099, 1, 1));
                var creditor = Iban.Parse("NL91ABNA0417164300");
                for (var i = 1; i <= transfers; i++)
                {
                    batch.AddTransfer($"INVOICE-{i}", 100.50m, "Example B.V.", creditor, $"Invoice {i}");
                }
            })
            .Build();
}
