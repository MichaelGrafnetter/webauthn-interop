using System;
using DSInternals.Win32.WebAuthn.FIDO;

namespace DSInternals.Win32.WebAuthn
{
    /// <summary>
    /// A managed snapshot of a selected authenticator's management context: its identity, capabilities, configuration,
    /// and available storage.
    /// </summary>
    /// <remarks>
    /// A pointer-free copy of the native context, resolved once when the management session is created; it does not
    /// change as the session performs operations. The identity fields (<see cref="ProviderType"/>,
    /// <see cref="ProviderName"/>, <see cref="DevicePath"/>, <see cref="TransactionId"/>) are recovered best-effort from
    /// undocumented, unversioned context internals and may be null; treat them as diagnostic only and do not use them
    /// for security decisions. The authenticator's AAGUID, supported versions, and extensions are not available here;
    /// obtaining those requires querying the device (for example via a CTAP getInfo command).
    /// </remarks>
    public sealed class ManagementContext
    {
        /// <summary>Creates an empty snapshot populated only from a reviewed native context.</summary>
        internal ManagementContext() { }

        /// <summary>The private context layout version.</summary>
        public ManagementContextVersion ContextVersion { get; internal set; }

        /// <summary>The Windows provider category servicing the device (for example "Hid"), or null when unavailable.</summary>
        public string? ProviderType { get; internal set; }

        /// <summary>
        /// The name of the Windows authenticator-provider plugin servicing the selected device
        /// (for example "MicrosoftCtapHidProvider"), or null when unavailable.
        /// </summary>
        /// <remarks>This names the provider, not the device model, so it is identical for every authenticator on the same provider and does not distinguish devices.</remarks>
        public string? ProviderName { get; internal set; }

        /// <summary>The selected authenticator's device path (for example an HID interface path), or null when unavailable.</summary>
        /// <remarks>This is the only broker-sourced per-device identifier; its vendor and product IDs distinguish one connected authenticator from another.</remarks>
        public string? DevicePath { get; internal set; }

        /// <summary>The identifier of the selection transaction that produced this context.</summary>
        public Guid TransactionId { get; internal set; }

        /// <summary>The selected provider's transport bits.</summary>
        public AuthenticatorTransport Transport { get; internal set; }

        /// <summary>The authenticator PIN configuration status.</summary>
        public AuthenticatorPinState PinState { get; internal set; }

        /// <summary>Raw remaining PIN attempts; zero can also mean unreported.</summary>
        public uint PinRetries { get; internal set; }

        /// <summary>The reported fingerprint enrollment state.</summary>
        public AuthenticatorFingerprintState FingerprintState { get; internal set; }

        /// <summary>The reported fingerprint sensor kind.</summary>
        public AuthenticatorFingerprintKind FingerprintKind { get; internal set; }

        /// <summary>The maximum number of good fingerprint samples required for enrollment.</summary>
        /// <remarks>Corresponds to CTAP2 maxCaptureSamplesRequiredForEnroll.</remarks>
        public uint MaximumFingerprintCaptureSamples { get; internal set; }

        /// <summary>The reported credential management availability.</summary>
        public AuthenticatorCredentialManagementState CredentialManagementState { get; internal set; }

        /// <summary>The authenticator's PIN and user-verification policy.</summary>
        public AuthenticatorPinPolicy PinPolicy { get; internal set; } = new AuthenticatorPinPolicy();

        /// <summary>Reported maximum CTAP message bytes, or null when unavailable.</summary>
        public uint? MaximumMessageSize { get; internal set; }

        /// <summary>The estimated number of additional discoverable credentials the authenticator can store, or null if unreported.</summary>
        /// <remarks>A zero estimate indicates that a new credential may not fit; a smaller credential or replacement may still succeed.</remarks>
        public uint? RemainingDiscoverableCredentials { get; internal set; }

        /// <summary>Returns the most useful available identifier for the selected authenticator.</summary>
        /// <remarks>
        /// The device path is preferred because it distinguishes individual authenticators, with the provider name
        /// appended for readability; the provider name or type is used only when no path is available.
        /// </remarks>
        public override string ToString() =>
            DevicePath is not null
                ? (ProviderName is not null ? $"{ProviderName} ({DevicePath})" : DevicePath)
                : ProviderName ?? ProviderType ?? nameof(ManagementContext);
    }
}
