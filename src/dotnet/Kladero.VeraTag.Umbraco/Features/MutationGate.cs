namespace Kladero.VeraTag.Umbraco.Features;

// A single writer protects pull, push, reset and cache reconciliation on one running host.
public sealed class MutationGate : IDisposable
{
    private readonly SemaphoreSlim semaphore = new(1, 1);
    public async Task<T> RunAsync<T>(Func<Task<T>> work, CancellationToken cancellationToken)
    {
        await semaphore.WaitAsync(cancellationToken).ConfigureAwait(false);
        try { return await work().ConfigureAwait(false); }
        finally { semaphore.Release(); }
    }
    public void Dispose() => semaphore.Dispose();
}
