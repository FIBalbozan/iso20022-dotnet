using CsCheck;

namespace SepaKit.Tests;

public class SepaTextTests
{
    [Theory]
    [InlineData("", true)]
    [InlineData("abcxyzABCXYZ0123456789 /-?:().,'+", true)]
    [InlineData("Müller", false)]
    [InlineData("A&B", false)]
    [InlineData("a\nb", false)]
    [InlineData("\u0663", false)]
    public void IsSupported_ChecksCharacterSet(string text, bool expected) =>
        SepaText.IsSupported(text).ShouldBe(expected);

    [Theory]
    [InlineData("Plain text", "Plain text")]
    [InlineData("Müller & Söhne", "Mueller + Soehne")]
    [InlineData("Mu\u0308ller", "Mueller")]
    [InlineData("Straße", "Strasse")]
    [InlineData("Über ÜBER", "Ueber UEBER")]
    [InlineData("Işık Şahin, İzmir, Çağrı", "Isik Sahin, Izmir, Cagri")]
    [InlineData("Société Générale à Nîmes", "Societe Generale a Nimes")]
    [InlineData("Łódź Ærø Œuvre Þór", "Lodz Aeroe Oeuvre Thor")]
    [InlineData("“quoted” – [x]_y", "'quoted' - (x)-y")]
    [InlineData("a\tb\nc", "a b c")]
    [InlineData("€ 😀 Ж", ". . .")]
    public void Transliterate_ReplacesUnsupportedCharacters(string text, string expected) =>
        SepaText.Transliterate(text).ShouldBe(expected);

    [Fact]
    public void Transliterate_ResultIsAlwaysSupportedAndStable() =>
        Gen.OneOf(Gen.Char.AlphaNumeric, Gen.Char['\u00a0', '\u024f'], Gen.Char[' ', '~']).Array.Sample(chars =>
        {
            var result = SepaText.Transliterate(new string(chars));
            return SepaText.IsSupported(result) && SepaText.Transliterate(result) == result;
        });
}
