namespace DSInternals.Win32.WebAuthn.Interop
{
    /// <summary>Private display-credential record layout version reported by WebAuthNCtapManageGetDisplayCredentials.</summary>
    /// <remarks>
    /// This is a private Windows record version, independent of the documented WEBAUTHN_CREDENTIAL_DETAILS versions.
    /// Recent builds emit version 3 when the SecurityKeyMgmt feature flag is disabled and version 4 when it is enabled.
    /// </remarks>
    internal enum ManagementCredentialVersion : uint
    {
        /// <summary>Credential identity only; shares its layout with <see cref="Version2"/>.</summary>
        Version1 = 1,

        /// <summary>Equivalent record layout to <see cref="Version1"/>.</summary>
        Version2 = 2,

        /// <summary>Adds the credential's large-blob key.</summary>
        Version3 = 3,

        /// <summary>Adds the COSE algorithm, its human-readable name, and the user handle.</summary>
        Version4 = 4,

        /// <summary>The newest layout understood by this library.</summary>
        Current = Version4
    }
}
