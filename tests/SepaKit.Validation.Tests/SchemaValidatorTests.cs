using System.Text;
using System.Xml.Schema;

namespace SepaKit.Validation.Tests;

public class SchemaValidatorTests
{
    // A made-up schema: the validator does not depend on any ISO 20022 message.
    private const string Schema = """
        <xs:schema xmlns="urn:test" xmlns:xs="http://www.w3.org/2001/XMLSchema"
                   targetNamespace="urn:test" elementFormDefault="qualified">
          <xs:element name="Order">
            <xs:complexType>
              <xs:sequence>
                <xs:element name="Item" maxOccurs="unbounded">
                  <xs:complexType>
                    <xs:sequence>
                      <xs:element name="Quantity" type="xs:int"/>
                      <xs:element name="Note" type="xs:string" minOccurs="0"/>
                    </xs:sequence>
                    <xs:attribute name="Id" type="xs:int"/>
                  </xs:complexType>
                </xs:element>
              </xs:sequence>
            </xs:complexType>
          </xs:element>
        </xs:schema>
        """;

    private static readonly SchemaValidator Validator = new(ToStream(Schema));

    [Fact]
    public void Validate_ValidDocument_HasNoIssues() =>
        Validate("""<Order xmlns="urn:test"><Item Id="1"><Quantity>2</Quantity></Item></Order>""").ShouldBeEmpty();

    [Fact]
    public void Validate_SeveralViolations_ReportsEachWithLocation()
    {
        var issues = Validate("""
            <Order xmlns="urn:test">
              <Item><Quantity>1</Quantity></Item>
              <Item>
                <Quantity>many</Quantity>
              </Item>
              <Item Id="x"><Quantity>1</Quantity></Item>
              <Item>
                <Note/>
              </Item>
              <Item>
              </Item>
              <Item/>
            </Order>
            """);

        issues.ShouldAllBe(issue =>
            issue.Severity == ValidationSeverity.Error && issue.Code == SchemaIssueCodes.SchemaViolation);
        issues.Select(issue => (issue.XPath, issue.LineNumber)).ShouldBe(
        [
            ("/Order/Item[2]/Quantity", 4),
            ("/Order/Item[3]", 6),
            ("/Order/Item[4]/Note", 8),
            ("/Order/Item[5]", 11),
            ("/Order/Item[6]", 12),
        ]);
        issues[0].Message.ShouldContain("Quantity");
    }

    [Theory]
    [InlineData("""<Order xmlns="urn:other"><Item/></Order>""", "/Order")]
    [InlineData("""<Order/>""", "/Order")]
    [InlineData("""<Item xmlns="urn:test"/>""", "/Item")]
    public void Validate_UnknownRoot_ReportsOneIssue(string xml, string xpath)
    {
        var issue = Validate(xml).ShouldHaveSingleItem();

        issue.Code.ShouldBe(SchemaIssueCodes.UnexpectedRoot);
        issue.XPath.ShouldBe(xpath);
        issue.LineNumber.ShouldBe(1);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not xml")]
    public void Validate_NotXml_ReportsMalformedXml(string text)
    {
        var issue = Validate(text).ShouldHaveSingleItem();

        issue.Code.ShouldBe(SchemaIssueCodes.MalformedXml);
        issue.XPath.ShouldBeNull();
    }

    [Fact]
    public void Validate_TruncatedDocument_KeepsEarlierIssues()
    {
        var issues = Validate("""
            <Order xmlns="urn:test">
              <Item><Quantity>many</Quantity></Item>
              <Item>
            """);

        issues.Select(issue => issue.Code)
            .ShouldBe([SchemaIssueCodes.SchemaViolation, SchemaIssueCodes.MalformedXml]);
        issues[1].XPath.ShouldBe("/Order/Item[2]");
        issues[1].LineNumber.ShouldBe(3);
    }

    [Fact]
    public void Validate_Dtd_IsRejected() =>
        Validate("""
            <!DOCTYPE Order [<!ENTITY file SYSTEM "file:///etc/passwd">]>
            <Order xmlns="urn:test"><Item><Quantity>1</Quantity><Note>&file;</Note></Item></Order>
            """)
            .ShouldHaveSingleItem().Code.ShouldBe(SchemaIssueCodes.MalformedXml);

    [Fact]
    public void Validate_SchemaLocationInDocument_IsIgnored() =>
        Validate("""
            <Order xmlns="urn:test" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance"
                   xsi:schemaLocation="urn:test missing.xsd"><Item><Quantity>1</Quantity></Item></Order>
            """)
            .ShouldBeEmpty();

    [Fact]
    public void Validate_LeavesStreamOpen()
    {
        using var stream = ToStream("""<Order xmlns="urn:test"><Item><Quantity>1</Quantity></Item></Order>""");

        Validator.Validate(stream);

        stream.CanRead.ShouldBeTrue();
    }

    [Fact]
    public void Validate_IsThreadSafe()
    {
        var counts = Enumerable.Range(0, 200).AsParallel()
            .Select(i => Validate(
                $"""<Order xmlns="urn:test"><Item><Quantity>{(i % 2 == 0 ? "1" : "x")}</Quantity></Item></Order>""").Count)
            .ToList();

        counts.Count(count => count == 0).ShouldBe(100);
        counts.Count(count => count == 1).ShouldBe(100);
    }

    [Fact]
    public void Constructor_InvalidSchema_Throws() =>
        Should.Throw<XmlSchemaException>(() => new SchemaValidator(ToStream(
            """<xs:schema xmlns:xs="http://www.w3.org/2001/XMLSchema"><xs:element name="A" type="Missing"/></xs:schema>""")));

    [Fact]
    public void Constructor_NoSchema_Throws() =>
        Should.Throw<ArgumentException>(() => new SchemaValidator());

    [Fact]
    public void Validate_SeveralSchemas_NamespaceSelectsSchema()
    {
        var newSchema = Schema.Replace("urn:test", "urn:new", StringComparison.Ordinal)
            .Replace("Quantity", "Count", StringComparison.Ordinal);
        var validator = new SchemaValidator(ToStream(Schema), ToStream(newSchema));

        validator.Validate(ToStream("""<Order xmlns="urn:test"><Item><Quantity>1</Quantity></Item></Order>""")).IsValid.ShouldBeTrue();
        validator.Validate(ToStream("""<Order xmlns="urn:new"><Item><Count>1</Count></Item></Order>""")).IsValid.ShouldBeTrue();
        validator.Validate(ToStream("""<Order xmlns="urn:new"><Item><Quantity>1</Quantity></Item></Order>""")).IsValid.ShouldBeFalse();
    }

    private static IReadOnlyList<ValidationIssue> Validate(string xml)
    {
        using var stream = ToStream(xml);
        return Validator.Validate(stream).Issues;
    }

    private static MemoryStream ToStream(string text) => new(Encoding.UTF8.GetBytes(text));
}
