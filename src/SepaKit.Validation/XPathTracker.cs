using SepaKit.Shared;

namespace SepaKit.Validation;

/// <summary>Builds the path of the current element while XML is read forward.</summary>
internal sealed class XPathTracker
{
    private readonly Stack<Level> _levels = new([new Level(string.Empty)]);

    /// <summary>The path in the format of <see cref="ValidationIssue.XPath"/>. Empty outside the root element.</summary>
    public string Current => _levels.Peek().Path;

    public void Enter(string name)
    {
        var parent = _levels.Peek();
        _levels.Push(new Level(XPathSteps.Append(parent.Path, name, parent.CountChild(name))));
    }

    public void Leave() => _levels.Pop();

    private sealed class Level(string path)
    {
        private readonly Dictionary<string, int> _children = new(StringComparer.Ordinal);

        public string Path { get; } = path;

        public int CountChild(string name) => _children[name] = _children.GetValueOrDefault(name) + 1;
    }
}
