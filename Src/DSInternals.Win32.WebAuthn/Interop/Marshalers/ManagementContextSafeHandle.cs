using System;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace DSInternals.Win32.WebAuthn.Interop
{
    /// <summary>Owns a selected management context released by WebAuthNCtapManageClose.</summary>
    internal class ManagementContextSafeHandle : SafeHandleZeroOrMinusOneIsInvalid
    {
        /// <summary>Creates an empty owning context handle for native selection output.</summary>
        public ManagementContextSafeHandle() : base(true) { }

        /// <summary>Copies the versioned context into an independent managed snapshot, including the selected device identity.</summary>
        /// <remarks>
        /// The caller must serialize this read with native context refreshes. The device identity is recovered
        /// best-effort by chasing undocumented inner pointers, so any inconsistency leaves those fields null, never a throw.
        /// </remarks>
        /// <returns>A snapshot preserving unreported policy values, and an unrecoverable device identity, as null.</returns>
        internal ManagementContext ToManaged() => this.Read(pointer =>
        {
            // The context begins with a DWORD version. Marshal has no ReadUInt32, so read the 32 bits and reinterpret
            // them as the unsigned version the native layout uses.
            var version = (ManagementContextVersion)unchecked((uint)Marshal.ReadInt32(pointer));
            int sourceStructSize = version switch
            {
                ManagementContextVersion.Version1 => ManagementContextV2.Version1Size,
                ManagementContextVersion.Version2 => Marshal.SizeOf<ManagementContextV2>(),
                _ => throw new NotSupportedException($"Private management context version {(uint)version} is unsupported.")
            };

            // A version-1 context is zero-extended into the version-2 layout; the version-2 nullable getters then report
            // the absent policy and storage tail as null, so both versions are read uniformly.
            var context = VersionedStructMarshaler.PtrToStructure<ManagementContextV2>(pointer, sourceStructSize)!;

            var result = new ManagementContext
            {
                ContextVersion = context.Version,
                Transport = context.Transport,
                PinState = context.PinState,
                PinRetries = context.PinRetries,
                FingerprintState = context.FingerprintState,
                FingerprintKind = context.FingerprintKind,
                MaximumFingerprintCaptureSamples = context.MaximumFingerprintCaptureSamples,
                CredentialManagementState = context.CredentialManagementState,
                PinPolicy = new AuthenticatorPinPolicy
                {
                    AuthenticatorConfigSupported = context.AuthenticatorConfig,
                    EnterpriseAttestationEnabled = context.EnterpriseAttestation,
                    AlwaysUvEnabled = context.AlwaysUv,
                    MinimumPinLength = context.MinimumPinLength,
                    ForcePinChangeRequired = context.ForcePinChange,
                    SetMinPinLengthSupported = context.SetMinPinLength,
                    MaximumRpIds = context.MaximumRpIds,
                    MaximumLargeBlobBytes = context.MaximumLargeBlobBytes
                },
                MaximumMessageSize = context.MaximumMessageSize,
                RemainingDiscoverableCredentials = context.RemainingCredentials
            };

            // Recover the selected device identity from the inner, unversioned context two pointer hops deeper. The walk
            // is defensive: the borrowed pointer is range-checked and the inner block's format marker is validated (by
            // ManagementInternalContext.SelectedDevice) before any field is read, so anything unexpected leaves the
            // identity fields null. These layouts are undocumented, so the identity is diagnostic only.
            if (context.InternalContext.IsPlausibleHeapPointer())
            {
                var inner = Marshal.PtrToStructure<ManagementInternalContext>(context.InternalContext);
                ManagementSelectedDevice? device = inner.SelectedDevice;
                if (device is not null &&
                    (device.ProviderType is not null || device.ProviderName is not null || device.DevicePath is not null))
                {
                    result.ProviderType = device.ProviderType;
                    result.ProviderName = device.ProviderName;
                    result.DevicePath = device.DevicePath;
                    result.TransactionId = inner.TransactionId;
                }
            }

            return result;
        });

        /// <summary>Closes the selected context and releases its interior allocations.</summary>
        /// <returns>True after closing the context.</returns>
        protected override bool ReleaseHandle()
        {
            NativeMethods.CtapManageClose(handle);
            return true;
        }
    }
}
