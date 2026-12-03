using System.Text.RegularExpressions;

namespace WinGetScout;

/// <summary>
/// Discover the installed CLI's common output-locale option using read-only help,
/// independently of the version of the bundled COM server. Never retry a mutation
/// to discover whether an argument is supported.
/// </summary>
internal sealed class WingetCommandRunner
{
    private readonly Func<IReadOnlyList<string>, TimeSpan, CancellationToken, Task<ProcessRunner.RunResult>> _run;
    private readonly SemaphoreSlim _probeGate = new (1, 1);
    // 0 = unknown, 1 = unsupported/unavailable, 2 = supported.
    private int _localeSupport;

    internal WingetCommandRunner (Func<IReadOnlyList<string>, TimeSpan, CancellationToken, Task<ProcessRunner.RunResult>> run)
        => _run = run;

    internal async Task<IReadOnlyList<string>> PrepareAsync (IReadOnlyList<string> args, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested ();
        if (args.Count == 0 || args [0] is "--version" or "-v" or "--help" or "-?"
            || args.Any (arg => arg.Equals ("--output-locale", StringComparison.OrdinalIgnoreCase)
                                || arg.StartsWith ("--output-locale=", StringComparison.OrdinalIgnoreCase)))
            return args;

        if (Volatile.Read (ref _localeSupport) == 0)
        {
            await _probeGate.WaitAsync (ct).ConfigureAwait (false);
            try
            {
                if (_localeSupport == 0)
                {
                    bool supported = false;
                    try
                    {
                        ProcessRunner.RunResult help = await _run (["--help"], TimeSpan.FromSeconds (5), ct).ConfigureAwait (false);
                        supported = help.Code == 0 && help.OutputComplete
                                    && Regex.IsMatch (help.StdoutDiagnostics ?? help.Output,
                                        @"(?<![\w-])--output-locale(?=$|[\s=,])", RegexOptions.CultureInvariant);
                    }
                    catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
                    catch (Exception)
                    {
                        // Optional capability detection must not prevent the original command.
                        // A later Scout session can probe again after a CLI update or repair.
                    }
                    ct.ThrowIfCancellationRequested ();
                    Volatile.Write (ref _localeSupport, supported ? 2 : 1);
                }
            }
            finally { _probeGate.Release (); }
        }

        ct.ThrowIfCancellationRequested ();
        return Volatile.Read (ref _localeSupport) == 2
            ? [.. args, "--output-locale", "en-US"] : args;
    }

    internal async Task<ProcessRunner.RunResult> RunAsync (IReadOnlyList<string> args, TimeSpan timeout, CancellationToken ct)
    {
        IReadOnlyList<string> prepared = await PrepareAsync (args, ct).ConfigureAwait (false);
        ct.ThrowIfCancellationRequested ();
        return await _run (prepared, timeout, ct).ConfigureAwait (false);
    }
}
