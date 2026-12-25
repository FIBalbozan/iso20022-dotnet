namespace SepaKit.Tests;

public class IsoDateTimeTests
{
    [Theory]
    [InlineData("2026-01-31T10:20:30", null)]
    [InlineData("2026-01-31T10:20:30Z", 0)]
    [InlineData("2026-01-31T10:20:30+01:00", 60)]
    [InlineData("2026-01-31T10:20:30-05:30", -330)]
    public void Parse_KeepsLocalTimeAndOffset(string text, int? offsetMinutes)
    {
        var value = IsoDateTime.Parse(text);

        value.LocalTime.ShouldBe(new DateTime(2026, 1, 31, 10, 20, 30));
        value.Offset.ShouldBe(offsetMinutes is { } minutes ? TimeSpan.FromMinutes(minutes) : null);
        value.ToString().ShouldBe(text);
    }

    [Fact]
    public void Parse_Fraction_IsKept() =>
        IsoDateTime.Parse(" 2026-01-31T10:20:30.123+01:00 ").ToString().ShouldBe("2026-01-31T10:20:30.123+01:00");

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("T")]
    [InlineData("2026-01-31")]
    [InlineData("2026-02-30T10:20:30")]
    [InlineData("2026-01-31T25:20:30")]
    [InlineData("31.01.2026T10:20")]
    public void TryParse_InvalidText_Fails(string? text) => IsoDateTime.TryParse(text, out _).ShouldBeFalse();

    [Fact]
    public void Parse_InvalidText_Throws() => Should.Throw<FormatException>(() => IsoDateTime.Parse("today"));

    [Fact]
    public void ToDateTimeOffset_UsesDefaultOnlyIfOffsetIsMissing()
    {
        var twoHours = TimeSpan.FromHours(2);

        IsoDateTime.Parse("2026-01-31T10:00:00").ToDateTimeOffset(twoHours).Offset.ShouldBe(twoHours);
        IsoDateTime.Parse("2026-01-31T10:00:00Z").ToDateTimeOffset(twoHours).Offset.ShouldBe(TimeSpan.Zero);
    }

    [Fact]
    public void From_IgnoresDateTimeKind()
    {
        var value = new DateTimeOffset(2026, 1, 31, 10, 0, 0, TimeSpan.FromHours(1));

        IsoDateTime.From(value).ShouldBe(IsoDateTime.Parse("2026-01-31T10:00:00+01:00"));
        new IsoDateTime(value.UtcDateTime, null).ShouldBe(IsoDateTime.Parse("2026-01-31T09:00:00"));
    }
}
