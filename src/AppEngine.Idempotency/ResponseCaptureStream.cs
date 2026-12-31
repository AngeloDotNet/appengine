namespace AppEngine.Idempotency;

// Trattiene la risposta finché resta entro il limite, così viene salvata prima di essere inviata.
// Oltre il limite la inoltra al client man mano e non la conserva
internal sealed class ResponseCaptureStream(Stream inner, int limit) : Stream
{
    private readonly MemoryStream buffer = new();

    public bool Overflowed { get; private set; }

    public override bool CanRead => false;

    public override bool CanSeek => false;

    public override bool CanWrite => true;

    public override long Length => throw new NotSupportedException();

    public override long Position
    {
        get => throw new NotSupportedException();
        set => throw new NotSupportedException();
    }

    public byte[] ToArray() => buffer.ToArray();

    public override async ValueTask WriteAsync(ReadOnlyMemory<byte> data, CancellationToken cancellationToken = default)
    {
        if (!Overflowed)
        {
            if (buffer.Length + data.Length <= limit)
            {
                buffer.Write(data.Span);
                return;
            }

            Overflowed = true;
            await inner.WriteAsync(buffer.GetBuffer().AsMemory(0, (int)buffer.Length), cancellationToken);
            buffer.SetLength(0);
        }

        await inner.WriteAsync(data, cancellationToken);
    }

    public override Task WriteAsync(byte[] data, int offset, int count, CancellationToken cancellationToken)
        => WriteAsync(data.AsMemory(offset, count), cancellationToken).AsTask();

    public override void Write(byte[] data, int offset, int count)
        => throw new InvalidOperationException("Synchronous writes are not supported. Use WriteAsync.");

    public override Task FlushAsync(CancellationToken cancellationToken)
        => Overflowed ? inner.FlushAsync(cancellationToken) : Task.CompletedTask;

    public override void Flush()
    {
    }

    public override int Read(byte[] data, int offset, int count) => throw new NotSupportedException();

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    public override void SetLength(long value) => throw new NotSupportedException();

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            buffer.Dispose();
        }

        base.Dispose(disposing);
    }
}
