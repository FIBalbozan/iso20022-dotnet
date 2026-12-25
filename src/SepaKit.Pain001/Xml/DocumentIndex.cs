using System.Globalization;
using System.Xml.Linq;

namespace SepaKit.Pain001.Xml;

/// <summary>Answers questions about the XML of a message that has already been read.</summary>
internal sealed class DocumentIndex(XElement root)
{
    private readonly Dictionary<(XElement Parent, string Name), List<XElement>> _children = [];

    /// <summary>
    /// The line of the element with this path. If it does not exist, for example because it is missing,
    /// the line of its nearest ancestor.
    /// </summary>
    public int? FindLineNumber(string xpath)
    {
        XElement? current = null;
        foreach (var step in xpath.Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            var (name, position) = ParseStep(step);
            var next = current is null
                ? (root.Name.LocalName == name ? root : null)
                : GetChildren(current, name).ElementAtOrDefault(position - 1);
            if (next is null)
            {
                break;
            }

            current = next;
        }

        return current is null ? null : ElementReader.GetLineNumber(current);
    }

    /// <summary>
    /// The elements that are not represented in the model, without their descendants. Of elements that
    /// repeat in the same place of the structure, only the first is returned.
    /// </summary>
    public IEnumerable<XElement> FindUnread(HashSet<XElement> visited)
    {
        var reported = new HashSet<string>(StringComparer.Ordinal);
        return root.Descendants()
            .Where(element => !visited.Contains(element) && visited.Contains(element.Parent!))
            .Where(element => reported.Add(string.Join('/', element.AncestorsAndSelf().Select(e => e.Name.LocalName))));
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
