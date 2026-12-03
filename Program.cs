using WinGetScout;

if (args.Length > 0 && args [0] == "--check-updates")
{
    if (args.Any (a => a is "--mock" or "-m" or "--smoke"))
    {
        Console.Error.WriteLine ("Scheduled update checks are unavailable in mock mode.");
        Environment.ExitCode = 1;
        return;
    }
    WorkflowStore store = new ();
    bool notifyOnChange = false;
    try { notifyOnChange = store.Schedule ().NotifyOnChange; }
    catch (Exception ex) { Console.Error.WriteLine ($"Notification settings unavailable: {ex.Message}"); }
    IBackend checkBackend = SelectBackend (args);
    if (checkBackend is MockBackend)
    {
        UpdateCheckSnapshot unavailable = new (DateTimeOffset.UtcNow, "Failed",
            "A real WinGet backend is unavailable.", "Unavailable", [], 0);
        try { store.SaveCheck (unavailable); }
        catch (Exception ex)
        {
            Console.Error.WriteLine ($"Update check could not be saved: {ex.Message}");
            Environment.ExitCode = 1;
            return;
        }
        if (notifyOnChange)
        {
            string? notificationError = await UpdateNotification.TryShowAsync (unavailable, CancellationToken.None);
            if (notificationError is not null) Console.Error.WriteLine ($"Notification unavailable: {notificationError}");
        }
        Console.Error.WriteLine ($"Update check failed: {unavailable.Error}");
        Environment.ExitCode = 1;
        return;
    }

    UpdateCheckSnapshot check;
    try { check = await UpdateChecks.CheckAsync (checkBackend, store, CancellationToken.None); }
    catch (Exception ex)
    {
        Console.Error.WriteLine ($"Update check could not be saved: {ex.Message}");
        Environment.ExitCode = 1;
        return;
    }
    if (notifyOnChange)
    {
        string? notificationError = await UpdateNotification.TryShowAsync (check, CancellationToken.None);
        if (notificationError is not null) Console.Error.WriteLine ($"Notification unavailable: {notificationError}");
    }

    Console.WriteLine (check.Status == "Succeeded"
        ? $"{check.Actionable} available, {check.Pinned} pinned, {check.NewOrChanged} new or changed."
        : $"Update check failed: {check.Error}");
    Environment.ExitCode = check.Status == "Succeeded" ? 0 : 1;
    return;
}

if (args.Length > 0 && args [0] is "--dump")
{
    // Diagnostic mode: invoke winget the way the backend would and print the raw output
    // verbatim, plus a hex dump of the bytes immediately around the dash-line separator.
    // Use this on Windows to verify the encoding and figure out why ParseTable is empty:
    //
    //     wingetscout.exe --dump search vscode
    //     wingetscout.exe --dump list
    //     wingetscout.exe --dump upgrade
    string [] cmd = args.Length > 1
                        ? [.. args.Skip (1), "--accept-source-agreements"]
                        : ["list", "--accept-source-agreements"];

    cmd = [.. await new CliBackend ().PrepareCommandAsync (cmd, CancellationToken.None)];
    Console.OutputEncoding = System.Text.Encoding.UTF8;
    Console.WriteLine ($"Invoking: winget {string.Join (' ', cmd)}");
    Console.WriteLine ($"Console.OutputEncoding: {Console.OutputEncoding.WebName}");
    Console.WriteLine ();

    ProcessRunner.RunResult dumpResult = await CliBackend.RunDetailedWithCodeAsync (
                                               cmd,
                                               "winget",
                                               TimeSpan.FromMinutes (2),
                                               CancellationToken.None);
    int code = dumpResult.Code;
    string output = dumpResult.Output;
    Console.WriteLine ($"--- exit code: {code}");
    Console.WriteLine ($"--- output length: {output.Length} chars");
    Console.WriteLine ($"--- output complete: {dumpResult.OutputComplete}");

    if (!dumpResult.OutputComplete)
    {
        Console.WriteLine (
            $"--- incomplete reasons: stdout-truncated={dumpResult.StdoutTruncated}, "
            + $"stderr-truncated={dumpResult.StderrTruncated}, cleanup-incomplete={dumpResult.CleanupIncomplete}");
    }

    Console.WriteLine ("--- output:");
    Console.WriteLine (output);

    if (!dumpResult.OutputComplete)
    {
        Console.WriteLine ("--- parser skipped: incomplete bounded output cannot be parsed safely");

        return;
    }

    Console.WriteLine ("--- parser trace:");

    if (cmd [0] == "show")
    {
        // Extract the id from --id <X> for the parser's name fallback.
        int idIdx = Array.IndexOf (cmd, "--id");
        string id = idIdx >= 0 && idIdx + 1 < cmd.Length ? cmd [idIdx + 1] : string.Empty;
        PackageDetail? detail = CliBackend.ParseShowTraced (id, output, Console.Out);
        Console.WriteLine ();

        if (detail is null)
        {
            Console.WriteLine ("--- parsed detail: null");
        }
        else
        {
            Console.WriteLine ("--- parsed detail:");
            Console.WriteLine ($"  Name={detail.Name}");
            Console.WriteLine ($"  Id={detail.Id}");
            Console.WriteLine ($"  Version={detail.Version}");
            Console.WriteLine ($"  Publisher={detail.Publisher}");
            Console.WriteLine ($"  Homepage={detail.Homepage}");
            Console.WriteLine ($"  License={detail.License}");
            Console.WriteLine ($"  ReleaseNotesUrl={detail.ReleaseNotesUrl}");
            Console.WriteLine ($"  Description={detail.Description}");
        }
    }
    else
    {
        IReadOnlyList<Package> rows = CliBackend.ParseTableTraced (output, hasAvailable: cmd [0] == "upgrade", Console.Out);
        Console.WriteLine ();
        Console.WriteLine ($"--- parsed rows: {rows.Count}");

        foreach (Package row in rows.Take (5))
        {
            Console.WriteLine ($"  Name='{row.Name}' Id='{row.Id}' Version='{row.Version}' Available='{row.AvailableVersion}' Source='{row.Source}'");
        }
    }

    return;
}

#if WINGET_COM
// Read-only published-backend check. Deliberately construct COM directly so a
// fallback cannot turn failed COM validation into a successful CLI smoke test.
if (args.Length > 0 && args [0] == "--comsmoke")
{
    using CancellationTokenSource deadline = new (TimeSpan.FromMinutes (2));
    CancellationToken ct = deadline.Token;
    try
    {
        ComBackend probe = new ();
        Console.WriteLine (await probe.DescribeAsync (ct));
        IReadOnlyList<string> sources = await probe.ListSourcesAsync (ct);
        if (sources.Count == 0) throw new InvalidOperationException ("No COM sources were returned.");
        Console.WriteLine ($"sources: {string.Join (", ", sources)}");
        Console.WriteLine ($"installed: {(await probe.ListInstalledAsync ("winget", ct)).Count}");
        Console.WriteLine ($"upgrades: {(await probe.ListUpgradesAsync ("winget", ct)).Count}");
        IReadOnlyList<Package> matches = await probe.SearchAsync ("Microsoft.PowerToys", "winget", ct);
        Package match = matches.FirstOrDefault (p => p.Id.Equals ("Microsoft.PowerToys", StringComparison.OrdinalIgnoreCase))
                        ?? throw new InvalidOperationException ("COM search did not return Microsoft.PowerToys.");
        PackageDetail detail = await probe.ShowAsync (match.Id, ct, match.Source)
                               ?? throw new InvalidOperationException ("COM details were unavailable.");
        IReadOnlyList<string> versions = await probe.ListVersionsAsync (match.Id, ct, match.Source);
        if (versions.Count == 0) throw new InvalidOperationException ("COM package versions were unavailable.");
        InstallerPreview preview = await probe.GetInstallerPreviewAsync (match.Id, null, null, ct, match.Source)
                                   ?? throw new InvalidOperationException ("COM installer preview was unavailable.");
        Console.WriteLine ($"search/details/versions/preview: {detail.Id}, {versions.Count} versions, {preview}");
        InstallerPreview x64Preview = await probe.GetInstallerPreviewAsync (match.Id, null,
            new InstallSettings { Architecture = InstallArchPref.X64 }, ct, match.Source)
            ?? throw new InvalidOperationException ("Explicit x64 installer preview was unavailable.");
        if (!string.Equals (x64Preview.Architecture, "x64", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException ($"Explicit x64 override selected {x64Preview.Architecture} instead.");
        Console.WriteLine ($"explicit architecture preview: {x64Preview.Summary}");
        Console.WriteLine ("Read-only COM smoke passed.");
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine ($"Read-only COM smoke failed: {ex}");
        Environment.ExitCode = 1;
    }
    return;
}

// Apartment + COM-activation probe. This is the decisive "is the COM server actually reachable?"
// diagnostic — run it as the FIRST COM activity after a clean reboot to separate a genuine
// AOT-activation bug from a wedged WinGet OOP server (both surface as 0x80073D54
// APPMODEL_ERROR_NO_PACKAGE). Prints the apartment state + catalog count for the main and a
// threadpool thread; a healthy in-proc activation reports "activation OK; catalogs = 3".
//   wingetscout.exe --comdiag
if (args.Length > 0 && args [0] is "--comdiag")
{
    Console.WriteLine ($"main thread apartment = {Thread.CurrentThread.GetApartmentState ()}");

    try
    {
        Microsoft.Management.Deployment.PackageManager pm = ComBackend.ActivateManager ();
        Console.WriteLine ($"main-thread activation OK; catalogs = {pm.GetPackageCatalogs ().Count}");
    }
    catch (Exception ex)
    {
        Console.WriteLine ($"main-thread activation FAILED: 0x{(uint) ex.HResult:X8} {ex.Message}");
        Environment.ExitCode = 1;
    }

    await Task.Run (() =>
                    {
                        Console.WriteLine ($"threadpool apartment = {Thread.CurrentThread.GetApartmentState ()}");

                        try
                        {
                            Microsoft.Management.Deployment.PackageManager pm = ComBackend.ActivateManager ();
                            Console.WriteLine ($"threadpool activation OK; catalogs = {pm.GetPackageCatalogs ().Count}");
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine ($"threadpool activation FAILED: 0x{(uint) ex.HResult:X8} {ex.Message}");
                            Environment.ExitCode = 1;
                        }
                    });

    return;
}
#endif

// Backend selection (precedence: --mock > --cli > --com > default):
//   --mock / -m   the in-memory mock (cross-platform dev/parity)
//   --cli         the winget.exe CLI parser
//   --com         the WinGet COM API backend (Windows builds only)
//   (default)     COM on Windows builds, CLI elsewhere
// These are preferences, not hard guarantees: a requested backend that can't run degrades
// (with a stderr note) — --com on a non-Windows build → CLI, and any CLI path with no winget
// on PATH → mock. Scripts that need a guaranteed backend should check that note.
bool smokeMode = args.Any (a => a == "--smoke");
IBackend backend = SelectBackend (args);

// Theme selection: --theme=<amber|sage|moss|rose>. Defaults to Sage. An unrecognized id
// degrades gracefully (stderr note, keep the default) rather than crashing. TryApply already
// registers schemes on success, so Register() below only needs to run for the default case.
string? themeArg = args.FirstOrDefault (a => a.StartsWith ("--theme=", StringComparison.OrdinalIgnoreCase))
                       ?[8..];

if (themeArg is null || !Theme.TryApply (themeArg))
{
    if (themeArg is not null)
    {
        string validIds = string.Join (", ", Theme.Palettes.Select (p => p.Id));
        Console.Error.WriteLine ($"Unknown theme '{themeArg}' - valid values are: {validIds}. Using the default (sage).");
    }

    Theme.Register ();
}

Environment.ExitCode = ApplicationLifetime.Run (
    () => new TerminalApplication (Application.Create ()),
    () => new App (backend, smokeMode ? TimeSpan.FromSeconds (1) : null),
    Console.Error);

return;

static IBackend SelectBackend (string [] args)
{
    bool wantMock = args.Any (a => a is "--mock" or "-m" or "--smoke");
    bool wantCli = args.Any (a => a is "--cli");
    bool wantCom = args.Any (a => a is "--com");

    if (wantMock)
    {
        return new MockBackend ();
    }

#if WINGET_COM
    // Precedence: an explicit --cli always wins over --com (and over the Windows COM default).
    // So COM is chosen only when --cli was NOT passed and either --com was, or we're the
    // default on Windows.
    if (!wantCli && (wantCom || OperatingSystem.IsWindows ()))
    {
        try
        {
            return new ComBackend ();
        }
        catch (Exception ex)
        {
            // COM server not registered / activation failed — degrade gracefully rather than crash.
            // The stderr note is immediately painted over by the TUI redraw (invisible in practice),
            // so also stash the reason for the in-app Help dialog ('?') to surface.
            StartupDiagnostics.ComFallbackReason = ex is ComActivationException ? ex.Message : ComActivation.DescribeFailure (ex);
            Console.Error.WriteLine ($"COM backend unavailable ({StartupDiagnostics.ComFallbackReason}); falling back to the CLI backend.");
        }
    }
#else
    if (wantCom)
    {
        Console.Error.WriteLine ("--com is only available in the Windows build (net11.0-windows…); using the CLI backend instead.");
    }
#endif

    // CLI path (explicit --cli, or the non-Windows / COM-unavailable default).
    if (!IsWingetAvailable ())
    {
        if (!wantCli)
        {
            Console.Error.WriteLine ("winget not found on PATH — falling back to mock backend. Run with `winget` available to drive the real CLI.");
        }
        else
        {
            Console.Error.WriteLine ("winget not found on PATH — mock backend used despite --cli.");
        }

        return new MockBackend ();
    }

    return new CliBackend ();
}

static bool IsWingetAvailable ()
{
    try
    {
        (int code, _) = CliBackend.ProbeWingetAsync (TimeSpan.FromMilliseconds (1500), CancellationToken.None)
                                  .GetAwaiter ()
                                  .GetResult ();

        return code == 0;
    }
    catch
    {
        return false;
    }
}

namespace WinGetScout
{
    /// <summary>
    /// Startup-time diagnostics carried into the running app. Currently just the reason a requested
    /// COM backend fell back to CLI — the stderr note is invisible (overdrawn by the TUI), so the
    /// Help dialog surfaces this so a Windows user can see *why* the badge reads "CLI".
    /// </summary>
    internal static class StartupDiagnostics
    {
        public static string? ComFallbackReason;
    }
}
