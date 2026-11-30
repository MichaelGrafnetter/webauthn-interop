using DSInternals.Win32.WebAuthn.COSE;

namespace DSInternals.Win32.WebAuthn
{
    /// <summary>Describes a discoverable credential's identifier, relying party, and user account.</summary>
    /// <remarks>
    /// The relying party display name and credential backup flags are not supplied by the private display API.
    /// The user handle, large-blob key, and COSE algorithm are populated only when the authenticator and the
    /// Windows build report them through the version-4 display record; otherwise they are null.
    /// </remarks>
    public sealed class DiscoverableCredentialDetails
    {
        /// <summary>The opaque credential identifier.</summary>
        public required byte[] CredentialId { get; init; }

        /// <summary>The relying party identifier, if supplied.</summary>
        public string? RelyingPartyId { get; init; }

        /// <summary>The account name, if supplied.</summary>
        public string? UserName { get; init; }

        /// <summary>The account display name, if supplied.</summary>
        public string? UserDisplayName { get; init; }

        /// <summary>Whether Windows marked the record as a resident (discoverable) credential.</summary>
        /// <remarks>
        /// The display API only enumerates resident credentials, so Windows sets this for every record; it is exposed
        /// for completeness. See <see cref="Interop.ManagementCredentialDetailsOut.IsResidentCredential"/>.
        /// </remarks>
        public bool IsResidentCredential { get; init; }

        /// <summary>Whether the credential's CTAP2 credProtect policy is the permissive userVerificationOptional level (1) or absent, rather than a level that hides the credential until user verification.</summary>
        /// <remarks>
        /// credProtect governs when the <em>authenticator reveals the credential</em> during a username-less (discoverable)
        /// request; it does not say whether a relying party requires user verification to sign in. Windows derives this
        /// boolean (the raw level is not exposed by the display API): it is <see langword="true"/> for credProtect level 1
        /// (userVerificationOptional) or an absent extension — the credential is surfaced during discovery without user
        /// verification — and <see langword="false"/> for the more restrictive levels 2 (userVerificationOptionalWithCredentialIDList)
        /// and 3 (userVerificationRequired), where the credential is only returned in a discoverable request after user
        /// verification. See <see cref="Interop.ManagementCredentialDetailsOut.IsCredentialProtectionOptional"/>.
        /// </remarks>
        public bool IsCredentialProtectionOptional { get; init; }

        /// <summary>The WebAuthn user handle (user ID) bytes, or null when the display record did not supply one.</summary>
        /// <remarks>Only the version-4 display record carries the user handle.</remarks>
        public byte[]? UserId { get; init; }

        /// <summary>The credential public key's COSE algorithm, or null when the display record did not supply one.</summary>
        /// <remarks>Only the version-4 display record carries the algorithm (for example <see cref="Algorithm.ES256"/>).</remarks>
        public Algorithm? CoseAlgorithm { get; init; }

        /// <summary>A human-readable name for <see cref="CoseAlgorithm"/> as produced by Windows, or null when unavailable.</summary>
        public string? CoseAlgorithmName { get; init; }

        /// <summary>The credential's large-blob key bytes, or null when none were reported.</summary>
        /// <remarks>Supplied only by the version-3 and version-4 display records.</remarks>
        public byte[]? LargeBlobKey { get; init; }
    }
}
