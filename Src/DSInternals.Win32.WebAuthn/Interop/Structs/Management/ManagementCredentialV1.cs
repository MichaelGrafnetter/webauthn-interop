using System;
using System.Runtime.InteropServices;

namespace DSInternals.Win32.WebAuthn.Interop
{
    /// <summary>
    /// Private display-credential record versions 1 and 2. This class comes from older layouts and should only be
    /// used by <see cref="Marshal.SizeOf(Type)"/> when sizing a record for <see cref="VersionedStructMarshaler"/>.
    /// </summary>
    /// <remarks>This is neither the documented WEBAUTHN_CREDENTIAL_DETAILS structure nor a CTAP2 credential-management CBOR response.</remarks>
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal sealed class ManagementCredentialV1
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

        /// <summary>Resident-credential flag; always 1. See <see cref="ManagementCredentialDetailsOut.IsResidentCredential"/>.</summary>
        private uint _isResidentCredential;

        /// <summary>Permissive-credProtect flag; 1 unless credProtect is level 2 or 3. See <see cref="ManagementCredentialDetailsOut.IsCredentialProtectionOptional"/>.</summary>
        private uint _isCredentialProtectionOptional;

        /// <summary>The instantiation of this class is blocked by this private constructor.</summary>
        private ManagementCredentialV1() { }
    }
}
