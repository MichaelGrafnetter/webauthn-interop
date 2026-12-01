using System;
using System.Runtime.InteropServices;
using DSInternals.Win32.WebAuthn.COSE;

namespace DSInternals.Win32.WebAuthn.Interop
{
    /// <summary>
    /// A private display-credential record returned by WebAuthNCtapManageGetDisplayCredentials, marshaled into the
    /// newest (version-4) layout. Older records are zero-extended into this type by <see cref="VersionedStructMarshaler"/>.
    /// </summary>
    /// <remarks>
    /// Field identities were recovered by decompiling webauthn.dll 10.0.26100.8951. This is neither the documented
    /// WEBAUTHN_CREDENTIAL_DETAILS structure nor a CTAP2 credential-management CBOR response. The version-4 layout is
    /// produced when the SecurityKeyMgmt feature flag is enabled (the state on recent Insider builds that ship the
    /// Settings security-key UI); it adds the credential public key's COSE algorithm, its name, and the user handle.
    /// </remarks>
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal sealed class ManagementCredentialDetailsOut
    {
        /// <summary>Private record layout version.</summary>
        private ManagementCredentialVersion _version;

        /// <summary>The relying party identifier, if supplied.</summary>
        public string? RelyingPartyId { get; private set; }

        /// <summary>The account name, if supplied.</summary>
        public string? UserName { get; private set; }

        /// <summary>The account display name, if supplied.</summary>
        public string? DisplayName { get; private set; }

        /// <summary>Opaque credential identifier length in bytes.</summary>
        private int _credentialIdLength;

        /// <summary>Opaque credential identifier bytes.</summary>
        private ByteArrayOut? _credentialId;

        /// <summary>Whether the record marks a resident (discoverable) credential; effectively always true.</summary>
        /// <remarks>
        /// WebAuthNCtapManageGetDisplayCredentials unconditionally writes 1 here, and the Settings UI
        /// (shellcommon\...\securitykeyselectioncontext.cpp) reads it as a boolean credential flag. Because this API
        /// only enumerates resident credentials, the value is effectively constant. Name reconstructed by decompilation.
        /// </remarks>
        public bool IsResidentCredential { get; private set; }

        /// <summary>Whether the credential's credProtect policy is the permissive userVerificationOptional level (1) or absent.</summary>
        /// <remarks>
        /// WebAuthNCtapManageGetDisplayCredentials writes 1 unless the credential's credProtect value (enumerateCredentials
        /// response key 0x0A) is 2 or 3; that is, it is 1 for credProtect level 1 (userVerificationOptional) or an absent
        /// extension, and 0 for the more restrictive policies. The selection-context UI does not read this field.
        /// Name reconstructed by decompilation.
        /// </remarks>
        public bool IsCredentialProtectionOptional { get; private set; }

        /// <summary>Length of the credential's large-blob key in bytes; zero when none was reported.</summary>
        /// <remarks>Present since the version-3 record.</remarks>
        private int _largeBlobKeyLength;

        /// <summary>Large-blob key bytes for the credential.</summary>
        /// <remarks>Present since the version-3 record.</remarks>
        private ByteArrayOut? _largeBlobKey;

        /// <summary>The credential public key's COSE algorithm; the default value when it could not be decoded.</summary>
        /// <remarks>Present since the version-4 record.</remarks>
        public Algorithm CoseAlgorithm { get; private set; }

        /// <summary>A human-readable name for <see cref="CoseAlgorithm"/> as produced by Windows, or null when unavailable.</summary>
        /// <remarks>Present since the version-4 record.</remarks>
        public string? CoseAlgorithmName { get; private set; }

        /// <summary>User handle length in bytes; zero when none was reported.</summary>
        /// <remarks>Present since the version-4 record.</remarks>
        private int _userIdLength;

        /// <summary>User handle (WebAuthn user ID) bytes.</summary>
        /// <remarks>Present since the version-4 record.</remarks>
        private ByteArrayOut? _userId;

        /// <summary>This class is instantiated only by marshaling.</summary>
        private ManagementCredentialDetailsOut() { }

        /// <summary>Gets the opaque credential identifier bytes, or null when none were reported.</summary>
        public byte[]? CredentialId => _credentialId?.Read(_credentialIdLength);

        /// <summary>Gets the credential's large-blob key bytes, or null when none were reported.</summary>
        public byte[]? LargeBlobKey => _largeBlobKey?.Read(_largeBlobKeyLength);

        /// <summary>Gets the WebAuthn user handle bytes, or null when none were reported.</summary>
        public byte[]? UserId => _userId?.Read(_userIdLength);
    }
}
