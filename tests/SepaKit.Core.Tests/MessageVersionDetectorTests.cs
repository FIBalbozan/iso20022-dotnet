using System.IO.Compression;
using System.Text;

namespace SepaKit.Tests;

public class MessageVersionDetectorTests
{
    [Theory]
    [InlineData("""<Document xmlns="urn:iso:std:iso:20022:tech:xsd:pain.001.001.03"/>""", "pain.001.001.03")]
    [InlineData("""<?xml version="1.0"?><!-- c --> <p:Document xmlns:p="urn:iso:std:iso:20022:tech:xsd:camt.053.001.08">""", "camt.053.001.08")]
    [InlineData("""<Document xmlns="urn:iso:std:iso:20022:tech:xsd:pacs.008.001.08"><Broken</Document>""", "pacs.008.001.08")]
    public void Detect_Message_ReturnsName(string xml, string expected) => Detect(xml).ShouldBe(expected);

    [Theory]
    [InlineData("")]
    [InlineData("not xml")]
    [InlineData("<Document/>")]
    [InlineData("""<Document xmlns="urn:other"/>""")]
    [InlineData("""<Document xmlns="urn:iso:std:iso:20022:tech:xsd:"/>""")]
    [InlineData("""<Other xmlns="urn:iso:std:iso:20022:tech:xsd:pain.001.001.03"/>""")]
    [InlineData("""<!DOCTYPE x []><Document xmlns="urn:iso:std:iso:20022:tech:xsd:pain.001.001.03"/>""")]
    public void Detect_SomethingElse_ReturnsNull(string text) => Detect(text).ShouldBeNull();

    [Fact]
    public void Detect_RestoresPosition()
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("""skip<Document xmlns="urn:iso:std:iso:20022:tech:xsd:pain.001.001.09"/>"""));
        stream.Position = 4;

        MessageVersionDetector.Detect(stream).ShouldBe("pain.001.001.09");

        stream.Position.ShouldBe(4);
    }

    [Fact]
    public void Detect_StreamThatCannotSeek_Throws()
    {
        using var stream = new GZipStream(new MemoryStream(), CompressionMode.Decompress);

        Should.Throw<ArgumentException>(() => MessageVersionDetector.Detect(stream));
    }

    private static string? Detect(string text) =>
        MessageVersionDetector.Detect(new MemoryStream(Encoding.UTF8.GetBytes(text)));
}
