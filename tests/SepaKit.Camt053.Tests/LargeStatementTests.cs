using System.Text;
using SepaKit.Validation;

namespace SepaKit.Camt053.Tests;

/// <summary>The memory use does not depend on the number of entries.</summary>
[Collection(nameof(LargeStatementTests))]
[CollectionDefinition(nameof(LargeStatementTests), DisableParallelization = true)]
public class LargeStatementTests
{
    private const int EntryCount = 100_000;
    private const int FirstSample = 1_000;
    private const int LastSample = 99_000;

    // Keeping only the amounts of all entries would already need more than this.
    private const long MaxGrowth = 1_000_000;

    [Fact]
    public void Read_ManyEntries_NeedsConstantMemory()
    {
        using var stream = new GeneratedStream(CreateStatement());
        using var reader = Camt053Reader.Create(stream);
        var memory = new MemorySamples();
        var sum = 0m;

        foreach (var entry in reader.ReadStatements().First().ReadEntries())
        {
            sum += entry.SignedAmount;
            memory.CountEntry();
        }

        sum.ShouldBe(EntryCount);
        memory.Growth.ShouldBeLessThan(MaxGrowth);
    }

    [Fact]
    public void Validate_ManyEntries_NeedsConstantMemory()
    {
        using var stream = new MemoryStream();
        using (var generated = new GeneratedStream(CreateStatement()))
        {
            generated.CopyTo(stream);
        }

        stream.Position = 0;
        var memory = new MemorySamples();

        var result = Camt053Validator.Create(rules => rules.Add(new SamplingRule(memory))).Validate(stream);

        result.Issues.ShouldBeEmpty();
        memory.Growth.ShouldBeLessThan(MaxGrowth);
    }

    private static IEnumerable<string> CreateStatement() => TestData.Parts(
    [
        TestData.Balance("OPBD", "0"),
        TestData.Balance("CLBD", "100000"),
        .. Enumerable.Repeat(TestData.Entry("1"), EntryCount),
    ]);

    private sealed class MemorySamples
    {
        private int _count;
        private long _first;
        private long _last;

        public long Growth => _count == EntryCount
            ? _last - _first
            : throw new InvalidOperationException($"Only {_count} entries were counted.");

        public void CountEntry()
        {
            _count++;
            if (_count == FirstSample)
            {
                _first = GC.GetTotalMemory(forceFullCollection: true);
            }
            else if (_count == LastSample)
            {
                _last = GC.GetTotalMemory(forceFullCollection: true);
            }
        }
    }

    private sealed class SamplingRule(MemorySamples memory) : IStatementRule
    {
        public string Code => "TEST";

        public StatementCheck Start(StatementHeader statement, string xpath, ValidationContext context) => new Check(memory);

        private sealed class Check(MemorySamples memory) : StatementCheck
        {
            public override IEnumerable<ValidationIssue> CheckEntry(StatementEntry entry, string xpath)
            {
                memory.CountEntry();
                return [];
            }
        }
    }

    /// <summary>Creates its content while it is read, so that the test itself needs no memory for it.</summary>
    private sealed class GeneratedStream(IEnumerable<string> parts) : Stream
    {
        private readonly IEnumerator<string> _parts = parts.GetEnumerator();
        private byte[] _current = [];
        private int _position;

        public override bool CanRead => true;

        public override bool CanSeek => false;

        public override bool CanWrite => false;

        public override long Length => throw new NotSupportedException();

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            if (_position == _current.Length)
            {
                if (!_parts.MoveNext())
                {
                    return 0;
                }

                _current = Encoding.UTF8.GetBytes(_parts.Current);
                _position = 0;
            }

            var length = Math.Min(count, _current.Length - _position);
            _current.AsSpan(_position, length).CopyTo(buffer.AsSpan(offset));
            _position += length;
            return length;
        }

        public override void Flush() => throw new NotSupportedException();

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        protected override void Dispose(bool disposing)
        {
            _parts.Dispose();
            base.Dispose(disposing);
        }
    }
}
