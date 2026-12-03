namespace WinGetScout;

/// <summary>Validate locally observable package identity rather than trusting a remote catalog's filters.</summary>
internal static class PackageMatching
{
    internal static bool IdEquals (string requested, string? actual)
        => BackendLimits.ExactIdentity (requested) is not null
        && BackendLimits.ExactIdentity (actual) is not null
        && string.Equals (requested, actual, StringComparison.OrdinalIgnoreCase);

    internal static bool SourceMatches (string? requested, string? actual, bool allowUnknown = false)
        => string.IsNullOrWhiteSpace (requested)
        || (allowUnknown && string.IsNullOrWhiteSpace (actual))
        || (BackendLimits.ExactIdentity (actual) is not null
            && string.Equals (requested, actual, StringComparison.OrdinalIgnoreCase));

    // CLI tables sometimes omit the Source column for a single-source query. Preserve
    // unknown identities rather than inventing a source; reject explicit mismatches.
    internal static IReadOnlyList<Package> FilterScopedRows (IReadOnlyList<Package> rows, string? source)
        => string.IsNullOrWhiteSpace (source) ? rows
            : rows.Where (row => SourceMatches (source, row.Source, allowUnknown: true)).ToArray ();

    internal static T? FindUnique<T> (IReadOnlyList<T> matches, string id, string? source,
        bool incomplete, Func<T, string?> getId, Func<T, string?> getSource, CancellationToken ct) where T : class
    {
        ct.ThrowIfCancellationRequested ();
        if (incomplete)
            throw new InvalidOperationException ("Package lookup was truncated; cannot establish an unambiguous match.");

        T? selected = null;
        foreach (T match in matches)
        {
            ct.ThrowIfCancellationRequested ();
            if (!IdEquals (id, getId (match)) || !SourceMatches (source, getSource (match))) continue;
            if (selected is not null)
                throw new InvalidOperationException ("Multiple packages match the requested identity; select a specific source.");
            selected = match;
        }
        return selected;
    }
}
