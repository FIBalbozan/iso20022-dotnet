# SepaKit

[![CI](https://github.com/FIBalbozan/iso20022-dotnet/actions/workflows/ci.yml/badge.svg)](https://github.com/FIBalbozan/iso20022-dotnet/actions/workflows/ci.yml)
[![NuGet](https://img.shields.io/nuget/v/SepaKit.Pain001?label=NuGet)](https://www.nuget.org/packages/SepaKit.Pain001)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue)](https://github.com/FIBalbozan/iso20022-dotnet/blob/main/LICENSE)

A .NET library that creates, reads and validates the two ISO 20022 files that companies exchange with
their bank in Europe: payment files (**pain.001**) and account statements (**camt.053**).

- Checks files against the official schema **and** the SEPA rules that a schema cannot express.
- Tells you where the problem is: every issue has a rule code, an XPath and a line number.
- Reads statements as a stream, so the size of the file does not matter.
- Lets you add your own rules, for example those of your bank, and switch off built-in ones.
- Needs nothing but .NET 8 or later.

## ISO 20022 in one minute

ISO 20022 is a standard for financial messages in XML. Every message has a name such as
`pain.001.001.09`: the business area (`pain`, payment initiation), the message (`001`), the variant
(`001`) and the version (`09`). Two messages matter most to a company:

- **pain.001**, *customer credit transfer initiation*: you send it to your bank to pay suppliers or salaries.
  It contains batches (one account to debit, one date), and each batch contains transfers.
- **camt.053**, *bank to customer statement*: your bank sends it at the end of the day. It contains the opening
  and closing balance and all entries in between.

SEPA, the euro payment area, uses these messages with additional rules: only euro, a limited character set,
a maximum amount and so on. A file that follows the schema but breaks one of these rules is
rejected by the bank, often hours later. SepaKit finds such problems before you send the file.

## Install

| Package | Use it to |
|---|---|
| `SepaKit.Pain001` | create, read and validate payment files |
| `SepaKit.Camt053` | read and validate account statements |
| `SepaKit.Cli` | validate files on the command line |
| `SepaKit.Core` | work with IBANs, BICs and SEPA texts only |
| `SepaKit.Validation` | build validators for other messages |

```
dotnet add package SepaKit.Pain001
dotnet add package SepaKit.Camt053
```

## Quick start

### Create and validate a payment file

```csharp
using SepaKit;
using SepaKit.Pain001;

var message = Pain001Builder.Create("MSG-1")
    .InitiatingParty("Example GmbH")
    .AddBatch("SUPPLIERS", batch => batch
        .Debtor("Example GmbH", Iban.Parse("DE89 3704 0044 0532 0130 00"))
        .ExecuteOn(DateOnly.FromDateTime(DateTime.Today).AddDays(1))
        .AddTransfer("INVOICE-1", 1250.00m, "Example B.V.", Iban.Parse("NL91 ABNA 0417 1643 00"), "Invoice 1"))
    .Build();

var result = Pain001Validator.Create().Validate(message);
if (result.IsValid)
{
    using var file = File.Create("payment.xml");
    Pain001Writer.Write(message, file, Pain001Version.V09);
}
```

Names often contain characters that SEPA does not allow. `SepaText.Transliterate("Müller & Söhne")` returns
`Mueller + Soehne`.

### Validate a file

```csharp
using SepaKit.Pain001;

using var file = File.OpenRead("payment.xml");
var result = Pain001Validator.Create().Validate(file);
foreach (var issue in result.Issues)
{
    Console.WriteLine($"{issue.Severity} {issue.Code} in line {issue.LineNumber}: {issue.Message}");
}
```

### Read an account statement

```csharp
using SepaKit.Camt053;

using var file = File.OpenRead("statement.xml");
using var reader = Camt053Reader.Create(file);
await foreach (var statement in reader.ReadStatementsAsync())
{
    await foreach (var entry in statement.ReadEntriesAsync())
    {
        var transaction = entry.Transactions.FirstOrDefault();
        Console.WriteLine($"{entry.BookingDate} {entry.SignedAmount} {transaction?.Counterparty?.Name} {transaction?.EndToEndId}");
    }
}
```

Only one entry is in memory at a time. There are synchronous methods as well.

The [sample](https://github.com/FIBalbozan/iso20022-dotnet/tree/main/samples/SepaKit.Sample) puts it all together.

### Validate on the command line

```
dotnet tool install --global SepaKit.Cli
iso20022 validate payment.xml
```

```
Error SUM-001 (line 8, /Document/CstmrCdtTrfInitn/GrpHdr/CtrlSum): The control sum is 1350.57, but the sum of the amounts is 1350.75.
payment.xml: pain.001.001.03 is not valid (errors: 1, warnings: 0)
```

The exit code is `0` if the file is valid, `1` if it has errors and `2` if it could not be checked.

## Supported versions

| Message | Versions | Create | Read | Validate |
|---|---|:-:|:-:|:-:|
| Customer credit transfer initiation | `pain.001.001.03`, `pain.001.001.09` | ✓ | ✓ | ✓ |
| Bank to customer statement | `camt.053.001.02`, `camt.053.001.08` | | ✓ | ✓ |

The version is detected from the file, and all versions of a message use the same model.

## Validation rules

Rules run only if the file follows the schema. Issues are errors unless the table says otherwise.

### Every file

| Code | Check |
|---|---|
| `XML-001` | The file is well-formed XML without a DTD. |
| `XSD-001` | The message and its version are supported. |
| `XSD-002` | The file follows the official schema. |

These checks cannot be disabled.

### pain.001

| Code | Check |
|---|---|
| `CNT-001` | `NbOfTxs` is the number of transfers, in the message and in each batch. |
| `SUM-001` | `CtrlSum` is the sum of the amounts, in the message and in each batch. |
| `AMT-001` | Amounts are between 0.01 and 999999999.99 and have at most two decimals. |
| `AMT-002` | Amounts are in euro. |
| `IBAN-001` | Accounts have a valid IBAN: country, length and check digits. |
| `DAT-001` | The requested execution date is not in the past. |
| `ID-001` | Identifications have 1 to 35 characters. |
| `ID-002` | Identifications do not start or end with a slash and do not contain two in a row. |
| `ID-003` | `PmtInfId` is unique in the file. |
| `ID-004` | `EndToEndId` is unique in the file, except for `NOTPROVIDED` (warning). |
| `CHR-001` | Texts contain only the characters that every SEPA bank supports. |
| `PTY-001` | Debtors and creditors have a name, and every transfer has a creditor account. |
| `PTY-002` | Names have at most 70 characters. |
| `PTY-003` | Addresses have at most two address lines. |
| `PTY-004` | Addresses have a town and a country (warning). |
| `RMT-001` | A transfer has one text of at most 140 characters or one creditor reference. |
| `SCT-001` | The payment method is `TRF`. |
| `SCT-002` | The service level, if there is one, is `SEPA`. |
| `SCT-003` | The charge bearer, if there is one, is `SLEV`. |
| `ELM-001` | The file has no elements that SepaKit does not read (warning, cannot be disabled). |
| `ELM-002` | SepaKit can read the content (cannot be disabled). |

### camt.053

| Code | Check |
|---|---|
| `BAL-001` | The opening balance plus the booked entries is the closing balance. |
| `BAL-002` | `BAL-001` could be checked: the balances it needs are there (warning). |
| `IBAN-001` | IBANs are valid. |
| `ELM-002` | SepaKit can read the content (cannot be disabled). |

### What is not checked

- Whether an identification was already used in an earlier file. SepaKit sees only one file.
- Whether an account exists, or whether a date is a bank working day.
- Rules of your bank. Add them yourself:

## Add your own rule

```csharp
using SepaKit.Pain001;
using SepaKit.Validation;

var validator = Pain001Validator.Create(rules => rules
    .Add(new MaxAmountRule(10_000m))
    .Disable(Pain001RuleCodes.ExecutionDate));

internal sealed class MaxAmountRule(decimal maxAmount) : IValidationRule<Pain001Message>
{
    public string Code => "BANK-001";

    public IEnumerable<ValidationIssue> Validate(Pain001Message message, ValidationContext context) =>
        from batch in message.Batches
        from transfer in batch.Transfers
        where transfer.Amount.Amount > maxAmount
        select new ValidationIssue(ValidationSeverity.Error, Code, $"{transfer.EndToEndId} is larger than {maxAmount}.");
}
```

Set `XPath` on the issue, and the validator adds the line number. Rules for statements implement
`IStatementRule`, which sees one entry after the other. For tests, `Create` also accepts a `TimeProvider`.

## Performance

Measured on an AMD Ryzen 9 7900X with .NET 10, without the time to read from the disk:

| Operation | Size | Time |
|---|---|--:|
| Read a statement | 100,000 entries | 514 ms |
| Validate a statement | 100,000 entries | 1,163 ms |
| Write a payment file | 10,000 transfers | 8 ms |
| Read a payment file | 10,000 transfers | 106 ms |
| Validate a payment file | 10,000 transfers | 178 ms |

[All results](https://github.com/FIBalbozan/iso20022-dotnet/blob/main/benchmarks/README.md), including the allocated
memory, and how to run the benchmarks yourself.

## Limitations

- The time `24:00:00` is allowed in ISO 20022, but the schema validator of .NET rejects it.
- Elements of a statement that are not part of the model are ignored without a warning.
- SepaKit is not affiliated with ISO or the European Payments Council, and a valid file is no guarantee
  that your bank accepts it. Test with your bank first.

## Contributing

See [CONTRIBUTING.md](https://github.com/FIBalbozan/iso20022-dotnet/blob/main/CONTRIBUTING.md). Changes are listed in the
[changelog](https://github.com/FIBalbozan/iso20022-dotnet/blob/main/CHANGELOG.md).

## License

[MIT](https://github.com/FIBalbozan/iso20022-dotnet/blob/main/LICENSE). The ISO 20022 schemas are
[not covered by it](https://github.com/FIBalbozan/iso20022-dotnet/blob/main/THIRD-PARTY-NOTICES.md).
