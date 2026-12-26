using System.Xml.Linq;

namespace SepaKit.Pain001.Xml;

/// <summary>Finds the parts of a message that are not represented in the model.</summary>
internal static class UnreadElements
{
    /// <summary>
    /// The elements that were not read, without their descendants. Of elements that repeat in the same
    /// place of the structure, only the first is returned.
    /// </summary>
    public static IEnumerable<XElement> Find(XElement root, HashSet<XElement> visited)
    {
        var reported = new HashSet<string>(StringComparer.Ordinal);
        return root.Descendants()
            .Where(element => !visited.Contains(element) && visited.Contains(element.Parent!))
            .Where(element => reported.Add(string.Join('/', element.AncestorsAndSelf().Select(e => e.Name.LocalName))));
    }
}
