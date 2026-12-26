using System.Globalization;

namespace SepaKit.Shared;

/// <summary>Writes paths in the format of <c>ValidationIssue.XPath</c>. The first position is left out.</summary>
internal static class XPathSteps
{
    /// <param name="path">The path of the parent.</param>
    /// <param name="name">The name of the element without prefix.</param>
    /// <param name="position">The position among siblings with the same name, starting at 1.</param>
    public static string Append(string path, string name, int position) =>
        position == 1
            ? $"{path}/{name}"
            : string.Create(CultureInfo.InvariantCulture, $"{path}/{name}[{position}]");
}
