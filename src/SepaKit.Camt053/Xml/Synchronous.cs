using System.Diagnostics;

namespace SepaKit.Camt053.Xml;

internal static class Synchronous
{
    /// <summary>The result of an operation that was started with <c>async: false</c>. It never blocks.</summary>
    public static T GetResult<T>(ValueTask<T> completed)
    {
        Debug.Assert(completed.IsCompleted, "The operation must not be asynchronous.");
        return completed.GetAwaiter().GetResult();
    }
}
