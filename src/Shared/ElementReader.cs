using System.Xml;
using System.Xml.Linq;

namespace SepaKit.Shared;

/// <summary>Reads the children of an element. Errors contain the location in the document.</summary>
internal sealed class ElementReader
{
    private readonly XElement _element;
    private readonly string _rootPath;
    private readonly HashSet<XElement>? _visited;

    /// <param name="element">The element to read.</param>
    /// <param name="rootPath">The path of the topmost ancestor of <paramref name="element"/> in the document.</param>
    /// <param name="visited">Receives all elements that are read, or null.</param>
    public ElementReader(XElement element, string rootPath, HashSet<XElement>? visited = null)
    {
        _element = element;
        _rootPath = rootPath;
        _visited = visited;
        _visited?.Add(element);
    }

    public string Text => _element.Value;

    /// <summary>The first child with this name, or null.</summary>
    public ElementReader? Optional(string name) =>
        _element.Element(_element.Name.Namespace + name) is { } child ? new ElementReader(child, _rootPath, _visited) : null;

    /// <summary>The first child with this name.</summary>
    public ElementReader Required(string name) =>
        Optional(name) ?? throw CreateException($"The element '{name}' is missing.");

    /// <summary>All children with this name.</summary>
    public IEnumerable<ElementReader> All(string name) =>
        _element.Elements(_element.Name.Namespace + name).Select(child => new ElementReader(child, _rootPath, _visited));

    /// <summary>The text of a descendant, without marking anything as read.</summary>
    public string? Peek(params string[] names) =>
        names.Aggregate((XElement?)_element, (element, name) => element?.Element(_element.Name.Namespace + name))?.Value;

    public string? OptionalText(string name) => Optional(name)?.Text;

    public string RequiredText(string name) => Required(name).Text;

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
            XPath = GetXPath(_element, _rootPath),
            LineNumber = GetLineNumber(_element),
        };

    /// <summary>The path in the format of <c>ValidationIssue.XPath</c>.</summary>
    public static string GetXPath(XElement element, string rootPath) =>
        element.Parent is { } parent
            ? XPathSteps.Append(GetXPath(parent, rootPath), element.Name.LocalName, element.ElementsBeforeSelf(element.Name).Count() + 1)
            : rootPath;

    public static int? GetLineNumber(IXmlLineInfo element) => element.HasLineInfo() ? element.LineNumber : null;
}
