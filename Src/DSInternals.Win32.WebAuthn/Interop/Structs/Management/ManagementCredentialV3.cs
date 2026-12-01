using System;
using System.Runtime.InteropServices;

namespace DSInternals.Win32.WebAuthn.Interop
{
    /// <summary>
    /// Private display-credential record version 3. This class comes from an older layout and should only be used by
    /// <see cref="Marshal.SizeOf(Type)"/> when sizing a record for <see cref="VersionedStructMarshaler"/>.
    /// </summary>
    /// <remarks>Extends the version-1 record with the credential's large-blob key.</remarks>
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal sealed class ManagementCredentialV3
    {
        /// <summary>Private record layout version.</summary>
        private ManagementCredentialVersion _version;

        /// <summary>NUL-terminated UTF-16 relying party identifier.</summary>
        private IntPtr _relyingPartyId;

        /// <summary>NUL-terminated UTF-16 account name.</summary>
        private IntPtr _userName;

        /// <summary>NUL-terminated UTF-16 account display name.</summary>
        private IntPtr _displayName;

        /// <summary>Opaque credential identifier length in bytes.</summary>
        private int _credentialIdLength;

        /// <summary>Opaque credential identifier bytes.</summary>
        private IntPtr _credentialId;

        /// <summary>Resident-credential flag; always 1.</summary>
        private uint _isResidentCredential;

        /// <summary>Permissive-credProtect flag; 1 unless credProtect is level 2 or 3.</summary>
        private uint _isCredentialProtectionOptional;

        /// <summary>Length of the credential's large-blob key in bytes; zero when none was reported.</summary>
        private int _largeBlobKeyLength;

        /// <summary>Large-blob key bytes for the credential.</summary>
        private IntPtr _largeBlobKey;

        /// <summary>The instantiation of this class is blocked by this private constructor.</summary>
        private ManagementCredentialV3() { }
    }
}
