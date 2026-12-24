namespace SepaKit.Tests;

public class BicTests
{
    [Theory]
    [InlineData("COBADEFF", "COBA", "DE", "FF", null)]
    [InlineData("COBADEFFXXX", "COBA", "DE", "FF", "XXX")]
    [InlineData("ABNANL2A", "ABNA", "NL", "2A", null)]
    [InlineData("AB12NL2A123", "AB12", "NL", "2A", "123")]
    [InlineData(" cobadeff ", "COBA", "DE", "FF", null)]
    public void Parse_ValidText_ReturnsParts(
        string text, string institution, string country, string location, string? branch)
    {
        var bic = Bic.Parse(text);

        bic.InstitutionCode.ShouldBe(institution);
        bic.CountryCode.ShouldBe(country);
        bic.LocationCode.ShouldBe(location);
        bic.BranchCode.ShouldBe(branch);
        bic.ToString().ShouldBe(institution + country + location + branch);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("COBADEF")]
    [InlineData("COBADEFFX")]
    [InlineData("COBADEFFXX")]
    [InlineData("COBADEFFXXXX")]
    [InlineData("COBA1EFF")]
    [InlineData("COBAD1FF")]
    [InlineData("COBA DEFF")]
    [InlineData("COBADEF-")]
    [InlineData("ÇOBADEFF")]
    public void TryParse_InvalidText_Fails(string? text)
    {
        Bic.TryParse(text, out var bic).ShouldBeFalse();

        bic.ShouldBeNull();
    }

    [Fact]
    public void Parse_InvalidText_Throws() => Should.Throw<FormatException>(() => Bic.Parse("COBA"));

    [Fact]
    public void Parse_Null_Throws() => Should.Throw<ArgumentNullException>(() => Bic.Parse(null!));

    [Fact]
    public void Equality_ComparesText()
    {
        Bic.Parse("cobadeff").ShouldBe(Bic.Parse("COBADEFF"));
        Bic.Parse("COBADEFF").ShouldNotBe(Bic.Parse("COBADEFFXXX"));
    }
}
