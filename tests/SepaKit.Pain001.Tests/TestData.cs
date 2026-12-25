namespace SepaKit.Pain001.Tests;

internal static class TestData
{
    public static readonly Iban GermanIban = Iban.Parse("DE89370400440532013000");
    public static readonly Iban DutchIban = Iban.Parse("NL91ABNA0417164300");

    /// <summary>A clock at noon on the day before the first execution date in the test messages.</summary>
    public static readonly TimeProvider Clock =
        new FixedTimeProvider(new DateTimeOffset(2030, 1, 15, 12, 0, 0, TimeSpan.Zero));

    /// <summary>A valid message with one batch and two transfers.</summary>
    public static Pain001Message CreateMessage() =>
        Pain001Builder.Create("MSG-1", Clock)
            .InitiatingParty("Example GmbH")
            .AddBatch("BATCH-1", batch => batch
                .Debtor("Example GmbH", GermanIban)
                .ExecuteOn(new DateOnly(2030, 1, 16))
                .AddTransfer("E2E-1", 100.50m, "Example B.V.", DutchIban, "Invoice 1")
                .AddTransfer("E2E-2", 20m, "Example B.V.", DutchIban))
            .Build();

    public static Stream OpenFixture(string name) =>
        File.OpenRead(Path.Combine(AppContext.BaseDirectory, "Fixtures", name));

    public static MemoryStream Write(Pain001Message message, Pain001Version version = Pain001Version.V03)
    {
        var stream = new MemoryStream();
        Pain001Writer.Write(message, stream, version);
        stream.Position = 0;
        return stream;
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

        public override DateTimeOffset GetUtcNow() => now;
    }
}
