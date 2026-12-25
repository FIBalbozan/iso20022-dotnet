using System.Globalization;
using System.Xml;
using System.Xml.Linq;

namespace SepaKit.Pain001.Xml;

/// <summary>Reads the children of an element and remembers which elements were read.</summary>
internal sealed class ElementReader
{
    private readonly XElement _element;
    private readonly HashSet<XElement> _visited;

    public ElementReader(XElement element, HashSet<XElement> visited)
    {
        _element = element;
        _visited = visited;
        _visited.Add(element);
    }

    /// <summary>The first child with this name, or null.</summary>
    public ElementReader? Optional(string name) =>
        _element.Element(_element.Name.Namespace + name) is { } child ? new ElementReader(child, _visited) : null;

    /// <summary>The first child with this name.</summary>
    public ElementReader Required(string name) =>
        Optional(name) ?? throw CreateException($"The element '{name}' is missing.");

    /// <summary>All children with this name.</summary>
    public IEnumerable<ElementReader> All(string name) =>
        _element.Elements(_element.Name.Namespace + name).Select(child => new ElementReader(child, _visited));

    /// <summary>The text of a descendant, without marking anything as read.</summary>
    public string? Peek(params string[] names) =>
        names.Aggregate((XElement?)_element, (element, name) => element?.Element(_element.Name.Namespace + name))?.Value;

    public string? OptionalText(string name) => Optional(name)?._element.Value;

    public string RequiredText(string name) => Required(name)._element.Value;

    /// <summary>Converts the text of this element.</summary>
    public T Convert<T>(Func<string, T> convert)
    {
        try
        {
            return convert(_element.Value);
        }
        catch (Exception exception) when (exception is (FormatException and not MessageFormatException) or OverflowException)
        {
            throw CreateException($"The value of '{_element.Name.LocalName}' is not valid.", exception);
        }
    }

    public string RequiredAttribute(string name) =>
        _element.Attribute(name)?.Value ?? throw CreateException($"The attribute '{name}' is missing.");

    public MessageFormatException CreateException(string message, Exception? innerException = null) =>
        new(message, innerException)
        {
            XPath = GetXPath(_element),
            LineNumber = GetLineNumber(_element),
        };

    /// <summary>The path in the format that <see cref="Validation.ValidationIssue.XPath"/> uses.</summary>
    public static string GetXPath(XElement element) =>
        string.Concat(element.AncestorsAndSelf().Reverse().Select(e =>
        {
            var position = e.ElementsBeforeSelf(e.Name).Count() + 1;
            return position == 1
                ? $"/{e.Name.LocalName}"
                : string.Create(CultureInfo.InvariantCulture, $"/{e.Name.LocalName}[{position}]");
        }));

    public static int? GetLineNumber(IXmlLineInfo element) => element.HasLineInfo() ? element.LineNumber : null;
}
