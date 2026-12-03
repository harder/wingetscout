using System.IO.Pipes;

namespace WinGetScout.Tests;

// While the test owns an inheritable handle, no other test may launch a process.
[CollectionDefinition ("Windows handle isolation", DisableParallelization = true)]
public sealed class WindowsHandleIsolationCollection;

[Collection ("Windows handle isolation")]
public sealed class WindowsProcessIsolationTests
{
    [Fact]
    public async Task ContainedProcessDoesNotInheritUnrelatedPipe ()
    {
        if (!OperatingSystem.IsWindows ()) return;

        using AnonymousPipeServerStream unrelated = new (PipeDirection.In, HandleInheritability.Inheritable);
        using CancellationTokenSource cancellation = CancellationTokenSource.CreateLinkedTokenSource (TestContext.Current.CancellationToken);
        Task<(int Code, string Output)> run = CliBackend.RunWithCodeAsync (
            ["-NoLogo", "-NoProfile", "-NonInteractive", "-Command", "Start-Sleep -Seconds 60"],
            "pwsh", TimeSpan.FromSeconds (20), cancellation.Token);

        try
        {
            // The launch is complete when the runner returns its pending task. After
            // closing our write end, EOF must arrive while the contained child is alive.
            Assert.False (run.IsCompleted);
            unrelated.DisposeLocalCopyOfClientHandle ();
            int read = await unrelated.ReadAsync (new byte [1], cancellation.Token).AsTask ()
                .WaitAsync (TimeSpan.FromSeconds (3), TestContext.Current.CancellationToken);
            Assert.Equal (0, read);
            Assert.False (run.IsCompleted);
        }
        finally
        {
            cancellation.Cancel ();
            await Assert.ThrowsAnyAsync<OperationCanceledException> (
                () => run.WaitAsync (TimeSpan.FromSeconds (10), TestContext.Current.CancellationToken));
        }
    }
}
