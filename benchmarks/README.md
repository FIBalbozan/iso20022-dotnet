# Benchmarks

```
dotnet run -c Release -f net10.0 --project benchmarks/SepaKit.Benchmarks -- --filter '*'
```

This takes about four minutes. Close other programs first.

## Results

BenchmarkDotNet 0.15.8, Windows 11, AMD Ryzen 9 7900X, .NET 10.0.15. The files are in memory, so
the times do not include the disk.

### camt.053.001.08

| Method        | Entries |         Mean |  Allocated | Gen2 collections |
|---------------|--------:|-------------:|-----------:|:-----------------|
| LoadXDocument |   1,000 |     1.496 ms |     1.9 MB | no               |
| ReadEntries   |   1,000 |     5.067 ms |    9.31 MB | no               |
| Validate      |   1,000 |    11.456 ms |   28.69 MB | no               |
| LoadXDocument | 100,000 |   333.933 ms |  186.96 MB | yes              |
| ReadEntries   | 100,000 |   514.273 ms |  920.22 MB | no               |
| Validate      | 100,000 | 1,163.039 ms | 2861.52 MB | no               |

`LoadXDocument` is only a point of reference: it loads the document but does not read any value from
it, while `ReadEntries` returns typed entries.

**Allocated** is the sum over the whole run, not the memory in use. `ReadEntries` allocates more in
total, because it loads every entry on its own, but each entry can be collected right after it was
read. `XDocument` keeps everything until the end. `LargeStatementTests` checks that the memory in use
grows by less than 1 MB between entry 1,000 and entry 99,000.

### pain.001.001.09

| Method   | Transfers |       Mean | Allocated |
|----------|----------:|-----------:|----------:|
| Write    |       100 |   0.085 ms |   0.07 MB |
| Parse    |       100 |   0.318 ms |   0.77 MB |
| Validate |       100 |   0.948 ms |   2.59 MB |
| Write    |    10,000 |   8.336 ms |   5.88 MB |
| Parse    |    10,000 | 106.364 ms |  72.33 MB |
| Validate |    10,000 | 178.354 ms | 248.53 MB |

`Validate` includes the schema, parsing and all rules. Unlike a statement, a payment file is loaded
into memory as a whole.
