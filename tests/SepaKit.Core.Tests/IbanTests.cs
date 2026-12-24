namespace SepaKit.Tests;

public class IbanTests
{
    private const string German = "DE89370400440532013000";

    public static TheoryData<string> Examples => [.. ExampleIbans.All];

    [Theory]
    [MemberData(nameof(Examples))]
    public void TryParse_RegistryExample_Succeeds(string text)
    {
        Iban.TryParse(text, out var iban, out var error).ShouldBeTrue();

        error.ShouldBe(IbanError.None);
        iban.ShouldNotBeNull().Value.ShouldBe(text);
    }

    [Theory]
    [InlineData("DE89 3704 0044 0532 0130 00")]
    [InlineData("de89370400440532013000")]
    [InlineData("  De89 3704\t0044 0532\u00a00130 00\r\n")]
    public void Parse_SpacesAndLowerCase_AreNormalized(string text)
    {
        var iban = Iban.Parse(text);

        iban.Value.ShouldBe(German);
        iban.ShouldBe(Iban.Parse(German));
    }

    [Theory]
    [InlineData(null, IbanError.Empty)]
    [InlineData("", IbanError.Empty)]
    [InlineData(" \t ", IbanError.Empty)]
    [InlineData("DE89", IbanError.InvalidStructure)]
    [InlineData("D189370400440532013000", IbanError.InvalidStructure)]
    [InlineData("1E89370400440532013000", IbanError.InvalidStructure)]
    [InlineData("DEA9370400440532013000", IbanError.InvalidStructure)]
    [InlineData("DE8A370400440532013000", IbanError.InvalidStructure)]
    [InlineData("DE89-3704-0044-0532-0130-00", IbanError.InvalidStructure)]
    [InlineData("DE8937040044053201300Ö", IbanError.InvalidStructure)]
    [InlineData("DE8937040044053201300\u0663", IbanError.InvalidStructure)]
    [InlineData("US89370400440532013000", IbanError.UnknownCountry)]
    [InlineData("DE8937040044053201300", IbanError.InvalidLength)]
    [InlineData("DE893704004405320130000", IbanError.InvalidLength)]
    [InlineData("DE88370400440532013000", IbanError.InvalidChecksum)]
    [InlineData("DE89370400440532013001", IbanError.InvalidChecksum)]
    public void TryParse_InvalidText_ReportsReason(string? text, IbanError expected)
    {
        Iban.TryParse(text, out var iban, out var error).ShouldBeFalse();

        iban.ShouldBeNull();
        error.ShouldBe(expected);
    }

    [Theory]
    [InlineData("", "empty")]
    [InlineData("DE8A370400440532013000", "country code and two check digits")]
    [InlineData("US89370400440532013000", "registry")]
    [InlineData("DE8937040044053201300", "length")]
    [InlineData("DE88370400440532013000", "check digits of the IBAN are wrong")]
    public void Parse_InvalidText_ThrowsWithReason(string text, string expected) =>
        Should.Throw<FormatException>(() => Iban.Parse(text)).Message.ShouldContain(expected);

    [Fact]
    public void Parse_InvalidText_DoesNotLeakAccountNumber() =>
        Should.Throw<FormatException>(() => Iban.Parse("DE88370400440532013000"))
            .Message.ShouldNotContain("370400440532013000");

    [Fact]
    public void Parse_Null_Throws() => Should.Throw<ArgumentNullException>(() => Iban.Parse(null!));

    [Fact]
    public void Properties_ReturnParts()
    {
        var iban = Iban.Parse(German);

        iban.CountryCode.ShouldBe("DE");
        iban.CheckDigits.ShouldBe("89");
        iban.Bban.ShouldBe("370400440532013000");
    }

    [Theory]
    [InlineData(German, "DE89 3704 0044 0532 0130 00")]
    [InlineData("BE68539007547034", "BE68 5390 0754 7034")]
    public void ToPrintString_GroupsByFour(string text, string expected) =>
        Iban.Parse(text).ToPrintString().ShouldBe(expected);

    [Fact]
    public void ToString_ReturnsElectronicFormat() => Iban.Parse(German).ToString().ShouldBe(German);
}
