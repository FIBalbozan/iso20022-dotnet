using System.Text;

namespace SepaKit.Camt053.Tests;

/// <summary>A stream that fails if it is read synchronously, like the request body in ASP.NET Core.</summary>
internal sealed class AsyncOnlyStream(string text) : MemoryStream(Encoding.UTF8.GetBytes(text))
{
    private bool _isAsync;

    public override int Read(byte[] buffer, int offset, int count) =>
        _isAsync ? base.Read(buffer, offset, count) : throw new InvalidOperationException("Synchronous read.");

    public override int Read(Span<byte> buffer) =>
        _isAsync ? base.Read(buffer) : throw new InvalidOperationException("Synchronous read.");

    public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
        ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
    {
        await Task.Yield();
        _isAsync = true;
        try
        {
            return base.Read(buffer.Span);
        }
        finally
        {
            _isAsync = false;
        }
    }
}
