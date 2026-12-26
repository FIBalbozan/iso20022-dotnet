using System.Globalization;
using System.Xml.Linq;

namespace SepaKit.Shared;

/// <summary>Finds the line of an element by its XPath.</summary>
/// <param name="root">An element that was loaded with line numbers.</param>
/// <param name="rootPath">The path of <paramref name="root"/> in the document.</param>
internal sealed class LineNumberIndex(XElement root, string rootPath)
{
    private readonly Dictionary<(XElement Parent, string Name), List<XElement>> _children = [];

    /// <summary>
    /// The line of the element with this path. If it does not exist, for example because it is missing,
    /// the line of its nearest ancestor. Null if the path is outside of the root element.
    /// </summary>
    public int? Find(string xpath)
    {
        if (!xpath.StartsWith(rootPath, StringComparison.Ordinal)
            || (xpath.Length > rootPath.Length && xpath[rootPath.Length] != '/'))
        {
            return null;
        }

        var current = root;
        foreach (var step in xpath[rootPath.Length..].Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            var (name, position) = ParseStep(step);
            if (GetChildren(current, name).ElementAtOrDefault(position - 1) is not { } child)
            {
                break;
            }

            current = child;
        }

        return ElementReader.GetLineNumber(current);
    }

    private static (string Name, int Position) ParseStep(string step)
    {
        var bracket = step.IndexOf('[', StringComparison.Ordinal);
        return bracket < 0
            ? (step, 1)
            : (step[..bracket], int.Parse(step.AsSpan(bracket + 1, step.Length - bracket - 2), CultureInfo.InvariantCulture));
    }

    // Cached, because looking up the last of many siblings again and again would take quadratic time.
    private List<XElement> GetChildren(XElement parent, string name)
    {
        if (!_children.TryGetValue((parent, name), out var children))
        {
            children = parent.Elements(root.Name.Namespace + name).ToList();
            _children.Add((parent, name), children);
        }

        return children;
    }
}
