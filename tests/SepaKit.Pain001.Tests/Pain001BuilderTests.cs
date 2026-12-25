namespace SepaKit.Pain001.Tests;

public class Pain001BuilderTests
{
    private static readonly DateOnly Date = new(2030, 1, 16);

    [Fact]
    public void Build_CalculatesTotals()
    {
        var message = Pain001Builder.Create("MSG-1", TestData.Clock)
            .InitiatingParty("Example GmbH")
            .AddBatch("A", batch => Configure(batch).AddTransfer("1", 0.1m, "X", TestData.DutchIban).AddTransfer("2", 0.2m, "X", TestData.DutchIban))
            .AddBatch("B", batch => Configure(batch).AddTransfer("3", 10m, "X", TestData.DutchIban))
            .Build();

        message.DeclaredTransactionCount.ShouldBe(3);
        message.DeclaredControlSum.ShouldBe(10.3m);
        message.Batches.Select(batch => batch.DeclaredTransactionCount).ShouldBe([2, 1]);
        message.Batches.Select(batch => batch.DeclaredControlSum).ShouldBe([0.3m, 10m]);
        message.CreatedAt.ToString().ShouldBe("2030-01-15T12:00:00Z");
    }

    [Fact]
    public void Build_UsesSepaDefaults()
    {
        var batch = TestData.CreateMessage().Batches[0];

        batch.Method.ShouldBe(PaymentMethod.Transfer);
        batch.ServiceLevel.ShouldBe("SEPA");
        batch.ChargeBearer.ShouldBe(ChargeBearer.ServiceLevel);
        batch.Transfers[0].Amount.Currency.ShouldBe(CurrencyCode.Eur);
    }

    [Fact]
    public void Build_AllOptions_AreValid()
    {
        var bic = Bic.Parse("COBADEFFXXX");
        var party = new Party { Name = "Example Holding" };

        var message = Pain001Builder.Create("MSG-1", TestData.Clock)
            .InitiatingParty(party)
            .AddBatch("A", batch => batch
                .Debtor(party, TestData.GermanIban, bic)
                .UltimateDebtor(party)
                .BatchBooking(true)
                .CategoryPurpose("SALA")
                .ExecuteOn(Date)
                .AddTransfer("1", 1m, "X", TestData.DutchIban))
            .Build();

        var result = message.Batches[0];
        result.DebtorAgent.ShouldBe(bic);
        result.UltimateDebtor.ShouldBe(party);
        result.BatchBooking.ShouldBe(true);
        result.CategoryPurpose.ShouldBe("SALA");
        Pain001Validator.Create(timeProvider: TestData.Clock).Validate(TestData.Write(message)).Issues.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("10.0000", "10.00")]
    [InlineData("10.0100", "10.01")]
    [InlineData("10.001", "10.001")]
    [InlineData("10", "10")]
    public void AddTransfer_RemovesOnlyExtraZeros(string amount, string expected)
    {
        var message = Pain001Builder.Create("MSG-1")
            .InitiatingParty("X")
            .AddBatch("A", batch => Configure(batch).AddTransfer("1", decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture), "X", TestData.DutchIban))
            .Build();

        message.Batches[0].Transfers[0].Amount.ToString().ShouldBe(expected + " EUR");
    }

    [Fact]
    public void Build_WithoutInitiatingParty_Throws() =>
        Should.Throw<InvalidOperationException>(() => Pain001Builder.Create("MSG-1")
            .AddBatch("A", batch => Configure(batch).AddTransfer("1", 1m, "X", TestData.DutchIban))
            .Build()).Message.ShouldContain("InitiatingParty");

    [Fact]
    public void Build_WithoutBatches_Throws() =>
        Should.Throw<InvalidOperationException>(() => Pain001Builder.Create("MSG-1").InitiatingParty("X").Build())
            .Message.ShouldContain("AddBatch");

    [Fact]
    public void AddBatch_Incomplete_Throws()
    {
        AddBatchError(batch => batch.ExecuteOn(Date).AddTransfer("1", 1m, "X", TestData.DutchIban)).ShouldContain("Debtor");
        AddBatchError(batch => batch.Debtor("X", TestData.GermanIban).AddTransfer("1", 1m, "X", TestData.DutchIban)).ShouldContain("ExecuteOn");
        AddBatchError(batch => Configure(batch)).ShouldContain("AddTransfer");
    }

    private static string AddBatchError(Action<PaymentBatchBuilder> configure) =>
        Should.Throw<InvalidOperationException>(() => Pain001Builder.Create("MSG-1").AddBatch("A", configure)).Message;

    private static PaymentBatchBuilder Configure(PaymentBatchBuilder batch) =>
        batch.Debtor("Example GmbH", TestData.GermanIban).ExecuteOn(Date);
}
