using System.Runtime.InteropServices;

namespace WinGetScout;

/// <summary>Keep activation failures actionable without masking the original HRESULT.</summary>
internal static class ComActivation
{
    internal const int PackageNotRegisteredForUser = unchecked ((int)0x80073D35);
    private const int ErrorInsufficientBuffer = 122;

    // The native manual activation bug treats an empty successful enumeration as
    // a failure-only status and can fail-fast. Check the same condition before
    // entering the registered server; a fail-fast itself is not catchable.
    internal static void ValidateRegistration (int status, uint count)
    {
        if ((status == 0 || status == ErrorInsufficientBuffer) && count == 0)
            throw new COMException ("Microsoft App Installer is not registered for the current user. Install or repair App Installer under this account.", PackageNotRegisteredForUser);
        if (status == ErrorInsufficientBuffer && count > 0) return;
        if (status == 0 && count > 0) return;

        int hr = status < 0 ? status : unchecked ((int)(0x80070000u | ((uint)status & 0xFFFF)));
        throw new COMException ("Could not check App Installer registration for the current user.", hr);
    }

    internal static T Activate<T> (Func<T> create, Action? preflight = null)
    {
        try
        {
            preflight?.Invoke ();
            return create ();
        }
        catch (Exception ex)
        {
            throw new ComActivationException (ex);
        }
    }

    internal static string DescribeFailure (Exception ex)
    {
        string guidance = ex.HResult switch
        {
            PackageNotRegisteredForUser => "App Installer must be registered for the current Windows user.",
            unchecked ((int)0x80073D54) => "Package identity is unavailable; use the portable COM build or install the MSIX.",
            unchecked ((int)0x80040154) => "The WinGet COM class is not registered; repair App Installer or use the portable build.",
            unchecked ((int)0x80070005) => "WinGet COM activation was denied; check the current account and policy.",
            _ => "Verify the WinGet installation and, for the portable build, its bundled COM files."
        };
        return $"0x{(uint)ex.HResult:X8} — {ex.Message} {guidance}";
    }

#if WINGET_COM_IDENTITY
    internal static void CheckCurrentUserRegistration ()
    {
        const uint PackageFilterHead = 0x10;
        uint count = 0, bufferLength = 0;
        int status = FindPackagesByPackageFamily ("Microsoft.DesktopAppInstaller_8wekyb3d8bbwe",
            PackageFilterHead, ref count, IntPtr.Zero, ref bufferLength, IntPtr.Zero, IntPtr.Zero);
        ValidateRegistration (status, count);
    }

    [DllImport ("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int FindPackagesByPackageFamily (string packageFamilyName, uint packageFilters,
        ref uint count, IntPtr packageFullNames, ref uint bufferLength, IntPtr buffer, IntPtr packageProperties);
#endif
}

internal sealed class ComActivationException : InvalidOperationException
{
    internal ComActivationException (Exception cause)
        : base ($"WinGet COM activation failed: {ComActivation.DescribeFailure (cause)}", cause)
        => HResult = cause.HResult;
}
