using System.Runtime.InteropServices;

namespace DSInternals.Win32.WebAuthn.Interop
{
    /// <summary>
    /// The private selected-device information block referenced by the inner management context; it identifies the
    /// authenticator chosen during the selection ceremony.
    /// </summary>
    /// <remarks>
    /// A private, unversioned Windows memory layout reconstructed by decompiling webauthn.dll and confirmed against
    /// live USB authenticators, not a CTAP2 response or a documented WebAuthn structure. The device-identity strings
    /// (provider type and name, device path) originate from the Windows authenticator broker, not from the CTAP
    /// authenticatorGetInfo response. A valid block begins with <see cref="ExpectedVersion"/>.
    /// </remarks>
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal sealed class ManagementSelectedDevice
    {
        /// <summary>The layout version written at offset zero of a recognized selected-device information block.</summary>
        internal const uint ExpectedVersion = 2;

        /// <summary>Private block layout version; equals <see cref="ExpectedVersion"/> for a recognized block.</summary>
        private uint _version;

        /// <summary>Selection-time PIN status snapshot; superseded by the live capability snapshot.</summary>
        private AuthenticatorPinState _pinState;

        /// <summary>Selection-time PIN retry count; superseded by the live capability snapshot.</summary>
        private uint _pinRetries;

        /// <summary>Selection-time power-cycle state; superseded by the live capability snapshot.</summary>
        [MarshalAs(UnmanagedType.Bool)]
        private bool _powerCycled;

        /// <summary>Length in bytes of the selection-ceremony credential identifier.</summary>
        private int _credentialIdLength;

        /// <summary>The selection-ceremony credential identifier (a probe artifact, not a user credential).</summary>
        private ByteArrayOut? _credentialId;

        /// <summary>The Windows provider category servicing the device (for example "Hid"), or null when unavailable.</summary>
        public string? ProviderType { get; private set; }

        /// <summary>The authenticator-provider plugin name (for example "MicrosoftCtapHidProvider"), or null when unavailable.</summary>
        public string? ProviderName { get; private set; }

        /// <summary>The device path, such as an HID interface path, or null when unavailable.</summary>
        public string? DevicePath { get; private set; }

        /// <summary>This class is instantiated only by marshaling.</summary>
        private ManagementSelectedDevice() { }

        /// <summary>Gets the selection-ceremony credential identifier bytes, or null when none were reported.</summary>
        public byte[]? CredentialId => _credentialId?.Read(_credentialIdLength);
    }
}
