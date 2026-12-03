namespace WinGetScout.Tests;

public sealed class WingetCompatibilityTests
{
    private static ProcessRunner.RunResult Result (int code, string output, bool incomplete = false) =>
        new (code, output, incomplete, false, false);

    [Theory]
    [InlineData ("Options:\n  --output-locale <locale>  Output language", 0, false, true)]
    [InlineData ("Options:\n  --output-locale-extra", 0, false, false)]
    [InlineData ("Options:\n  --locale", 0, false, false)]
    [InlineData ("--output-locale", 1, false, false)]
    [InlineData ("--output-locale", 0, true, false)]
    public async Task LocaleCapabilityIsDetectedOnceAndNeverRetriesMutation (
        string help, int code, bool incomplete, bool supported)
    {
        List<string[]> calls = [];
        WingetCommandRunner commands = new ((args, _, _) =>
        {
            calls.Add (args.ToArray ());
            return Task.FromResult (args[0] == "--help" ? Result (code, help, incomplete) : Result (123, "operation failed"));
        });
        CliBackend backend = new (commands);
        Assert.False ((await backend.InstallAsync ("Example.Tool", null, null, null, CancellationToken.None)).Success);
        await backend.PinAsync ("Example.Tool", CancellationToken.None);

        Assert.Equal (3, calls.Count);
        Assert.Equal (new [] { "--help" }, calls[0]);
        Assert.Equal (supported, calls[1].Contains ("--output-locale"));
        Assert.Equal (supported, calls[2].Contains ("--output-locale"));
        if (supported)
        {
            Assert.Equal ("en-US", calls[1][^1]);
            Assert.Equal ("en-US", calls[2][^1]);
        }
    }

    [Fact]
    public async Task LocaleAppliesToQueriesScheduledChecksAndMutations ()
    {
        List<string[]> calls = [];
        WingetCommandRunner commands = new ((args, _, _) =>
        {
            calls.Add (args.ToArray ());
            return Task.FromResult (args[0] == "--help" ? Result (0, "--output-locale <locale>") : Result (0, ""));
        });
        CliBackend backend = new (commands);
        CancellationToken ct = CancellationToken.None;
        await backend.SearchAsync ("tool", "winget", ct);
        await backend.ListInstalledAsync ("winget", ct);
        await backend.ListUpgradesAsync ("winget", ct);
        await backend.ListSourcesAsync (ct);
        await backend.FindInstalledVersionAsync ("Example.Tool", ct);
        await backend.ReadUpdateCheckAsync (ct);
        await backend.UpgradeAsync ("Example.Tool", null, ct, "winget");
        await backend.UninstallAsync ("Example.Tool", null, ct);
        await backend.UnpinAsync ("Example.Tool", ct);

        Assert.Equal (new [] { "--help", "search", "list", "upgrade", "source", "list", "upgrade", "pin", "upgrade", "uninstall", "pin" },
            calls.Select (args => args[0]));
        Assert.All (calls.Skip (1), args =>
            Assert.Equal (new [] { "--output-locale", "en-US" }, args[^2..]));
    }

    [Fact]
    public async Task ConcurrentCommandsShareProbeAndKeepExplicitLocaleAndManifestLocale ()
    {
        int probes = 0;
        TaskCompletionSource<ProcessRunner.RunResult> help = new (TaskCreationOptions.RunContinuationsAsynchronously);
        WingetCommandRunner commands = new ((args, _, _) =>
        {
            if (args[0] == "--help")
            {
                Interlocked.Increment (ref probes);
                return help.Task;
            }
            return Task.FromResult (Result (0, ""));
        });

        Task<IReadOnlyList<string>> first = commands.PrepareAsync (["show", "--locale", "de-DE"], CancellationToken.None);
        Task<IReadOnlyList<string>> second = commands.PrepareAsync (["pin", "list"], CancellationToken.None);
        help.SetResult (Result (0, "--output-locale <locale>"));
        Assert.Equal (new [] { "show", "--locale", "de-DE", "--output-locale", "en-US" }, await first);
        Assert.Equal (new [] { "pin", "list", "--output-locale", "en-US" }, await second);
        Assert.Equal (1, probes);
        string[] explicitLocale = ["show", "--output-locale=fr-FR"];
        Assert.Same (explicitLocale, await commands.PrepareAsync (explicitLocale, CancellationToken.None));
        string[] version = ["--version"];
        Assert.Same (version, await commands.PrepareAsync (version, CancellationToken.None));
    }

    [Fact]
    public async Task CancelledProbeDoesNotRunMutationOrPoisonFutureDetection ()
    {
        int probes = 0, mutations = 0;
        using CancellationTokenSource cancellation = new ();
        WingetCommandRunner commands = new ((args, _, token) =>
        {
            if (args[0] == "--help")
            {
                if (++probes == 1)
                {
                    cancellation.Cancel ();
                    token.ThrowIfCancellationRequested ();
                }
                return Task.FromResult (Result (0, "--output-locale <locale>"));
            }
            mutations++;
            return Task.FromResult (Result (0, ""));
        });
        await Assert.ThrowsAnyAsync<OperationCanceledException> (() => commands.RunAsync (["install"], TimeSpan.FromSeconds (1), cancellation.Token));
        Assert.Equal (0, mutations);
        await commands.RunAsync (["install"], TimeSpan.FromSeconds (1), CancellationToken.None);
        Assert.Equal (2, probes);
        Assert.Equal (1, mutations);
    }

    [Fact]
    public async Task LocaleProbeFailureFallsBackWithoutReplayingCommands ()
    {
        List<string> calls = [];
        WingetCommandRunner commands = new ((args, _, _) =>
        {
            calls.Add (args[0]);
            if (args[0] == "--help") throw new TimeoutException ();
            Assert.DoesNotContain ("--output-locale", args);
            return Task.FromResult (Result (0, ""));
        });
        await commands.RunAsync (["list"], TimeSpan.FromSeconds (1), CancellationToken.None);
        await commands.RunAsync (["pin", "list"], TimeSpan.FromSeconds (1), CancellationToken.None);
        Assert.Equal (new [] { "--help", "list", "pin" }, calls);
    }

    [Fact]
    public void ExactLookupRejectsUnrelatedAndAmbiguousResults ()
    {
        Package incorrect = new () { Id = "Example.Tool.Extra", Name = "Wrong ID", Source = "winget" };
        Package wrongSource = new () { Id = "Example.Tool", Name = "Wrong Source", Source = "other" };
        Package expected = new () { Id = "example.tool", Name = "Correct", Source = "WinGet" };
        Package missingSource = new () { Id = "Example.Tool", Name = "Unknown" };
        Package? Find (Package[] rows, string? source = "winget", bool incomplete = false)
            => PackageMatching.FindUnique (rows, "Example.Tool", source, incomplete, x => x.Id, x => x.Source, CancellationToken.None);
        Assert.Same (expected, Find ([incorrect, wrongSource, missingSource, expected]));
        Assert.Null (Find ([incorrect, wrongSource, missingSource]));
        Assert.Throws<InvalidOperationException> (() => Find ([expected, wrongSource], null));
        Assert.Throws<InvalidOperationException> (() => Find ([expected], incomplete: true));
        Assert.Throws<InvalidOperationException> (() => Find ([expected, expected]));
        Assert.Equal (new [] { missingSource, expected }, PackageMatching.FilterScopedRows ([wrongSource, missingSource, expected], "winget"));
    }

    [Fact]
    public void InstalledBadgeDoesNotArbitrarilyChooseDifferentVersions ()
    {
        Package first = new () { Id = "Example.Tool", Name = "Tool", Source = "winget", Version = "1.0" };
        Package different = new () { Id = "example.tool", Name = "Tool", Source = "other", Version = "2.0" };
        Assert.Equal ("1.0", CliBackend.FindInstalledVersion ("Example.Tool", [first]));
        Assert.Null (CliBackend.FindInstalledVersion ("Example.Tool", [first, different]));
    }

    [Theory]
    [InlineData ("Example.Tool", "winget", true)]
    [InlineData ("Example.Tool", "", true)]
    [InlineData ("Example.Tool.Extra", "winget", false)]
    [InlineData ("Example.Tool", "other", false)]
    public async Task CliDetailsRejectReportedMismatches (string actualId, string actualSource, bool matches)
    {
        WingetCommandRunner commands = new ((args, _, _) => Task.FromResult (args[0] == "--help"
            ? Result (0, "--output-locale <locale>")
            : Result (0, $"Found Tool [{actualId}]\nVersion: 1.0\nSource: {actualSource}")));
        CliBackend backend = new (commands);
        Assert.Equal (matches, await backend.ShowAsync ("Example.Tool", CancellationToken.None, "winget") is not null);
    }

    [Fact]
    public void EmptyRegistrationDoesNotEnterNativeActivationAndPreservesHResult ()
    {
        bool activated = false;
        ComActivationException ex = Assert.Throws<ComActivationException> (() => ComActivation.Activate (
            () => { activated = true; return new object (); }, () => ComActivation.ValidateRegistration (0, 0)));
        Assert.False (activated);
        Assert.Equal (ComActivation.PackageNotRegisteredForUser, ex.HResult);
        Assert.Contains ("current user", ex.Message);
        Assert.IsType<System.Runtime.InteropServices.COMException> (ex.InnerException);
    }

    [Fact]
    public void ActivationReportsAccessDeniedAndRetainsOriginalException ()
    {
        object manager = new ();
        Assert.Same (manager, ComActivation.Activate (() => manager, () => ComActivation.ValidateRegistration (122, 1)));
        var cause = new System.Runtime.InteropServices.COMException ("Denied", unchecked ((int)0x80070005));
        ComActivationException ex = Assert.Throws<ComActivationException> (() => ComActivation.Activate<object> (() => throw cause));
        Assert.Same (cause, ex.InnerException);
        Assert.Equal (cause.HResult, ex.HResult);
        Assert.Contains ("0x80070005", ex.Message);
        Assert.Equal (cause.HResult, Assert.Throws<System.Runtime.InteropServices.COMException> (
            () => ComActivation.ValidateRegistration (5, 0)).HResult);
    }
}
