using CsCheck;

namespace SepaKit.Pain001.Tests;

/// <summary>Whatever is written can be read back without any difference.</summary>
public class RoundTripTests
{
    // Includes characters that XML escapes or normalizes.
    private static readonly Gen<string> Text = Gen.Char["abcXYZ019 /-?:().,'+&<>\"\t\r\nüßŞé€"].Array[1, 20].Select(chars => new string(chars));

    private static readonly Gen<Party> Parties = Gen.Select(
        Optional(Text),
        Optional(Gen.Select(Optional(Text), Optional(Text), Text.Array[0, 3], (street, town, lines) =>
            new PostalAddress { StreetName = street, TownName = town, Country = "DE", Lines = [.. lines] })),
        Optional(Gen.Select(Gen.Enum<PartyKind>(), Text, Optional(Text), Optional(Text), (kind, value, scheme, issuer) =>
            new PartyId(kind, value) { SchemeCode = scheme?[..Math.Min(4, scheme.Length)], Issuer = issuer })),
        (name, address, id) => new Party { Name = name, Address = address, Id = id });

    private static readonly Gen<AccountId> Accounts = Gen.OneOf(
        Gen.OneOfConst(AccountId.FromIban(TestData.GermanIban), AccountId.FromUncheckedIban("DE00WRONG")),
        Text.Select(AccountId.FromOther));

    private static readonly Gen<Bic> Bics = Gen.OneOfConst(Bic.Parse("COBADEFFXXX"), Bic.Parse("ABNANL2A"));

    private static readonly Gen<RemittanceInformation> Remittances = Gen.Select(
        Text.Array[0, 2],
        Gen.Select(Text, Optional(Text), (value, issuer) => new CreditorReference(value, issuer)).Array[0, 2],
        (texts, references) => new RemittanceInformation { Texts = [.. texts], CreditorReferences = [.. references] });

    private static readonly Gen<decimal> Amounts = Gen.Select(Gen.Int[0, 1_000_000], Gen.Int[0, 5], (value, scale) => new decimal(value, 0, 0, false, (byte)scale));

    private static readonly Gen<CreditTransfer> Transfers =
        from ids in Gen.Select(Text, Optional(Text))
        from amount in Amounts
        from currency in Gen.OneOfConst("EUR", "CHF")
        from bearer in OptionalValue(Gen.Enum<ChargeBearer>())
        from parties in Gen.Select(Optional(Parties), Optional(Parties), Optional(Parties))
        from account in Optional(Accounts)
        from agent in Optional(Bics)
        from codes in Gen.Select(OptionalCode, OptionalCode, OptionalCode)
        from remittance in Optional(Remittances)
        select new CreditTransfer
        {
            EndToEndId = ids.Item1,
            InstructionId = ids.Item2,
            Amount = new Money(amount, CurrencyCode.Parse(currency)),
            ChargeBearer = bearer,
            UltimateDebtor = parties.Item1,
            Creditor = parties.Item2,
            UltimateCreditor = parties.Item3,
            CreditorAccount = account,
            CreditorAgent = agent,
            ServiceLevel = codes.Item1,
            CategoryPurpose = codes.Item2,
            Purpose = codes.Item3,
            Remittance = remittance,
        };

    private static readonly Gen<PaymentBatch> Batches =
        from id in Text
        from method in Gen.Enum<PaymentMethod>()
        from booking in OptionalValue(Gen.Bool)
        from count in OptionalValue(Gen.Long[0, 999_999_999_999_999])
        from sum in OptionalValue(Amounts)
        from codes in Gen.Select(OptionalCode, OptionalCode)
        from day in Gen.Int[0, 100_000]
        from debtor in Parties
        from ultimateDebtor in Optional(Parties)
        from account in Accounts
        from agent in Optional(Bics)
        from bearer in OptionalValue(Gen.Enum<ChargeBearer>())
        from transfers in Transfers.Array[1, 3]
        select new PaymentBatch
        {
            Id = id,
            Method = method,
            BatchBooking = booking,
            DeclaredTransactionCount = count,
            DeclaredControlSum = sum,
            ServiceLevel = codes.Item1,
            CategoryPurpose = codes.Item2,
            RequestedExecutionDate = new DateOnly(2000, 1, 1).AddDays(day),
            Debtor = debtor,
            UltimateDebtor = ultimateDebtor,
            DebtorAccount = account,
            DebtorAgent = agent,
            ChargeBearer = bearer,
            Transfers = [.. transfers],
        };

    private static readonly Gen<Pain001Message> Messages =
        from id in Text
        from offset in OptionalValue(Gen.Int[-14 * 60, 14 * 60])
        from second in Gen.Int[0, 1_000_000_000]
        from count in Gen.Long[0, 999_999_999_999_999]
        from sum in OptionalValue(Amounts)
        from party in Parties
        from batches in Batches.Array[1, 3]
        select new Pain001Message
        {
            MessageId = id,
            CreatedAt = new IsoDateTime(
                new DateTime(2000, 1, 1).AddSeconds(second),
                offset is { } minutes ? TimeSpan.FromMinutes(minutes) : null),
            DeclaredTransactionCount = count,
            DeclaredControlSum = sum,
            InitiatingParty = party,
            Batches = [.. batches],
        };

    private static Gen<string?> OptionalCode => Optional(Gen.OneOfConst("SEPA", "SALA"));

    [Theory]
    [InlineData(Pain001Version.V03)]
    [InlineData(Pain001Version.V09)]
    public void ParseOfWrite_ReturnsEqualMessage(Pain001Version version) =>
        Messages.Sample(message => Pain001Parser.Parse(TestData.Write(message, version)) == message, iter: 1000);

    [Theory]
    [InlineData(Pain001Version.V03, "pain.001.001.03.xsd")]
    [InlineData(Pain001Version.V09, "pain.001.001.09.xsd")]
    public void Write_AnyMessage_FollowsSchema(Pain001Version version, string schemaName)
    {
        using var schema = typeof(Pain001Message).Assembly.GetManifestResourceStream(schemaName)!;
        var validator = new Validation.SchemaValidator(schema);

        Messages.Sample(
            message => validator.Validate(TestData.Write(message, version)).Issues.ShouldBeEmpty(),
            iter: 1000);
    }

    [Theory]
    [InlineData("valid/pain.001.001.03.xml", Pain001Version.V03)]
    [InlineData("valid/pain.001.001.09.xml", Pain001Version.V09)]
    [InlineData("valid/pain.001.001.03.xml", Pain001Version.V09, "valid/pain.001.001.09.xml")]
    [InlineData("valid/pain.001.001.09.xml", Pain001Version.V03, "valid/pain.001.001.03.xml")]
    public void WriteOfParse_ReturnsXmlOfTheVersion(string fixture, Pain001Version version, string? expectedFixture = null)
    {
        using var expected = new StreamReader(TestData.OpenFixture(expectedFixture ?? fixture));
        using var source = TestData.OpenFixture(fixture);
        using var actual = new StreamReader(TestData.Write(Pain001Parser.Parse(source), version));

        actual.ReadToEnd().ShouldBe(expected.ReadToEnd().TrimEnd());
    }

    private static Gen<T?> Optional<T>(Gen<T> gen)
        where T : class => Gen.Bool.SelectMany(present => present ? gen.Select(value => (T?)value) : Gen.Const((T?)null));

    private static Gen<T?> OptionalValue<T>(Gen<T> gen)
        where T : struct => Gen.Bool.SelectMany(present => present ? gen.Select(value => (T?)value) : Gen.Const((T?)null));
}
