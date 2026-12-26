using SepaKit;
using SepaKit.Camt053;
using SepaKit.Pain001;
using SepaKit.Sample;

// 1. Create a payment file with two transfers.
var tomorrow = DateOnly.FromDateTime(DateTime.Today).AddDays(1);
var message = Pain001Builder.Create("MSG-1")
    .InitiatingParty("Example GmbH")
    .AddBatch("SUPPLIERS", batch => batch
        .Debtor("Example GmbH", Iban.Parse("DE89 3704 0044 0532 0130 00"))
        .ExecuteOn(tomorrow)
        .AddTransfer("INVOICE-1", 1250.00m, "Example B.V.", Iban.Parse("NL91 ABNA 0417 1643 00"), "Invoice 1")
        .AddTransfer("INVOICE-2", 75.50m, SepaText.Transliterate("Müller & Söhne"), Iban.Parse("BE68 5390 0754 7034"), "Invoice 2"))
    .Build();

// 2. Validate it with the built-in rules and one of our own.
var validator = Pain001Validator.Create(rules => rules.Add(new MaxAmountRule(1000m)));
var result = validator.Validate(message);

Console.WriteLine($"The payment file is {(result.IsValid ? "valid" : "not valid")}.");
foreach (var issue in result.Issues)
{
    Console.WriteLine($"  {issue}");
}

// 3. Write it as XML.
Console.WriteLine();
using (var console = Console.OpenStandardOutput())
{
    Pain001Writer.Write(message, console, Pain001Version.V09);
}

// 4. Read an account statement and find out which invoices the bank has paid.
Console.WriteLine();
Console.WriteLine();
var openInvoices = message.Batches.SelectMany(batch => batch.Transfers).ToDictionary(transfer => transfer.EndToEndId);

using var file = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "statement.xml"));
using var reader = Camt053Reader.Create(file);
await foreach (var statement in reader.ReadStatementsAsync())
{
    Console.WriteLine($"Statement {statement.Header.Id} of account {statement.Header.Account}");
    await foreach (var entry in statement.ReadEntriesAsync())
    {
        Console.WriteLine($"  {entry.BookingDate:yyyy-MM-dd} {entry.Direction,-6} {entry.Amount}");
        foreach (var transaction in entry.Transactions)
        {
            if (transaction.EndToEndId is { } id && openInvoices.Remove(id))
            {
                Console.WriteLine($"    pays {id}");
            }
        }
    }
}

Console.WriteLine($"Still open: {string.Join(", ", openInvoices.Keys)}");
