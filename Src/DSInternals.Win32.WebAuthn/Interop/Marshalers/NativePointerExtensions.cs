using System;

namespace DSInternals.Win32.WebAuthn.Interop
{
    /// <summary>Extension guards for pointers recovered from undocumented, unversioned native structures.</summary>
    internal static class NativePointerExtensions
    {
        /// <summary>Rejects null, sentinel, and non-canonical addresses before any dereference.</summary>
        /// <param name="pointer">A candidate pointer recovered from private internals.</param>
        /// <returns>True when the address is plausibly a user-mode heap pointer.</returns>
        internal static bool IsPlausibleHeapPointer(this IntPtr pointer)
        {
            ulong value = (ulong)pointer;
            // Reject the low 64 KiB reserved region and the x64/arm64 non-canonical and kernel ranges.
            return value >= 0x10000 && value < 0x0000_8000_0000_0000;
        }
    }
}
