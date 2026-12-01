using System;
using System.Collections.Generic;
using System.Linq;
using System.Security;
using System.Threading;
using System.Threading.Tasks;
using DSInternals.Win32.WebAuthn.FIDO;
using DSInternals.Win32.WebAuthn.Interop;
using Microsoft.Win32.SafeHandles;
using Windows.Win32.Foundation;

namespace DSInternals.Win32.WebAuthn
{
    /// <summary>Provides credential, PIN, configuration, and large blob management for a selected authenticator.</summary>
    /// <remarks>
    /// Dispose this object to release the selection. Operations and disposal are serialized.
    /// Authenticate explicitly before PIN-gated operations. No operation retries PINs or reselects a device.
    /// Asynchronous management operations retain the synchronous session's serialization and event-based cancellation behavior.
    /// Caller-owned input arrays must not be modified until the operation completes, including asynchronous operations.
    /// Caller-owned PINs must not be modified or disposed until the operation completes.
    /// These undocumented APIs are not guaranteed to remain compatible with future Windows updates.
    /// </remarks>
    public sealed class AuthenticatorManagementSession : IDisposable
    {
        /// <summary>Serializes native context refreshes, snapshot copies, and disposal.</summary>
        private readonly Lock _sync = new();

        /// <summary>The selected native context owned for the entire session lifetime.</summary>
        private readonly ManagementContextSafeHandle _context;

        /// <summary>Takes ownership of a selected context, validating its layout and resolving the context snapshot.</summary>
        /// <param name="context">Owned context transferred from a successful selection.</param>
        internal AuthenticatorManagementSession(ManagementContextSafeHandle context)
        {
            _context = context;
            // Validate the layout and resolve the context snapshot now, while the context is freshly valid and
            // exclusively owned. ToManaged throws on an unknown layout, which rejects the session; the snapshot copies
            // values and retains no native pointers, so it stays usable after disposal.
            Context = context.ToManaged();
        }

        /// <summary>The selected authenticator's management context: identity, capabilities, configuration, and storage.</summary>
        /// <remarks>
        /// Resolved once at construction into a pointer-free snapshot that remains available after disposal. It reflects
        /// the selection-time state, not a fresh device query; reopen a session to observe state after an uncertain mutation.
        /// </remarks>
        public ManagementContext Context { get; }

        /// <summary>Selects an authenticator and transfers context ownership to a session.</summary>
        /// <param name="transports">Provider-selection mask passed to Windows for validation.</param>
        /// <param name="cancellationToken">Signals the native selection cancellation event.</param>
        /// <returns>A session owning the selected context.</returns>
        public static AuthenticatorManagementSession Create(
            AuthenticatorTransport transports = AuthenticatorTransport.NoRestrictions,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!WebAuthnApi.IsAuthenticatorManagementSupported)
            {
                throw new NotSupportedException("Authenticator management is not supported on this OS.");
            }
            // Retain ownership here until selection succeeds and the session constructor (which validates the layout and
            // snapshots the selected device) takes over.
            ManagementContextSafeHandle? context = null;
            try
            {
                var selectedContext = RunWithCancellation(cancel =>
                {
                    ApiHelper.Validate(NativeMethods.CtapManageSelect(cancel, transports, out context));
                    return context;
                }, cancellationToken);
                var session = new AuthenticatorManagementSession(selectedContext);
                // Ownership now belongs to the session; prevent finally from disposing its context.
                context = null;
                return session;
            }
            finally
            {
                // Release any context returned before a selection, validation, or cancellation failure.
                context?.Dispose();
            }
        }

        /// <summary>Submits a PIN exactly once to unlock PIN-gated management operations.</summary>
        /// <remarks>Invalid-password results with a reported PIN diagnostic return that diagnostic and native retry count. Other native failures still throw.</remarks>
        /// <param name="pin">Caller-owned PIN; copied to temporary writable memory and never retained.</param>
        /// <param name="cancellationToken">Signals native cancellation.</param>
        /// <returns>The PIN diagnostic and remaining retry count; zero retries can also mean unreported.</returns>
        public (PinAuthenticationStatus Status, uint Retries) AuthenticatePin(SecureString pin, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(pin);
            return Run(cancel =>
            {
                var result = NativeMethods.CtapManageAuthenticatePin(cancel, _context, pin, out PinAuthenticationStatus status, out uint retries);
                ValidatePinResult(result, status);
                return (status, retries);
            }, cancellationToken);
        }

        /// <summary>Enumerates copied resident credential display records on the selected authenticator.</summary>
        /// <param name="cancellationToken">Signals native cancellation.</param>
        /// <returns>Independent credential display records, or an empty list when none exist.</returns>
        public IReadOnlyList<DiscoverableCredentialDetails> GetCredentials(CancellationToken cancellationToken = default) =>
            Run(cancel =>
            {
                ManagementCredentialListSafeHandle? list = null;
                try
                {
                    ApiHelper.Validate(NativeMethods.CtapManageGetDisplayCredentials(cancel, _context, out list));
                    return list.ToManaged();
                }
                finally
                {
                    list?.Dispose();
                }
            }, cancellationToken);

        /// <summary>Irreversibly deletes an exact credential ID. Authenticate explicitly first.</summary>
        /// <param name="credentialId">Opaque credential ID bytes, not an enumeration index.</param>
        /// <param name="cancellationToken">Signals native cancellation.</param>
        public void DeleteCredential(byte[] credentialId, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(credentialId);
            if (credentialId.Length == 0)
            {
                throw new ArgumentOutOfRangeException(nameof(credentialId), "Credential IDs must not be empty.");
            }
            Run(cancel => ApiHelper.Validate(NativeMethods.CtapManageDeleteCredential(cancel, _context, credentialId)), cancellationToken);
        }

        /// <summary>Installs an initial PIN. This does not replace an existing PIN.</summary>
        /// <remarks>Invalid-password results with a reported PIN diagnostic return that diagnostic. Other native failures still throw.</remarks>
        /// <param name="newPin">Caller-owned new PIN; at least four code points and at most 63 UTF-8 bytes.</param>
        /// <param name="cancellationToken">Signals native cancellation.</param>
        /// <returns>The PIN diagnostic reported by the operation.</returns>
        public PinAuthenticationStatus SetPin(SecureString newPin, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(newPin);
            return Run(cancel =>
            {
                var result = NativeMethods.CtapManageSetPin(cancel, _context, newPin, out PinAuthenticationStatus status);
                ValidatePinResult(result, status);
                return status;
            }, cancellationToken);
        }

        /// <summary>Changes a PIN directly without first submitting a separate authentication attempt.</summary>
        /// <remarks>Invalid-password results with a reported PIN diagnostic return that diagnostic and native retry count. Other native failures still throw.</remarks>
        /// <param name="currentPin">Caller-owned current PIN.</param>
        /// <param name="newPin">Caller-owned replacement PIN.</param>
        /// <param name="cancellationToken">Signals native cancellation.</param>
        /// <returns>The PIN diagnostic and remaining retry count; zero retries can also mean unreported.</returns>
        public (PinAuthenticationStatus Status, uint Retries) ChangePin(SecureString currentPin, SecureString newPin, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(currentPin);
            ArgumentNullException.ThrowIfNull(newPin);
            return Run(cancel =>
            {
                var result = NativeMethods.CtapManageChangePin(cancel, _context, currentPin, newPin, out PinAuthenticationStatus status, out uint retries);
                ValidatePinResult(result, status);
                return (status, retries);
            }, cancellationToken);
        }

        /// <summary>Preserves PIN diagnostics for invalid-password results while propagating unrelated native failures.</summary>
        /// <param name="result">Native PIN operation HRESULT.</param>
        /// <param name="status">PIN diagnostic returned alongside the HRESULT.</param>
        /// <remarks>Invalid-password results require a reported PIN diagnostic; unspecified diagnostics do not suppress failures.</remarks>
        internal static void ValidatePinResult(HRESULT result, PinAuthenticationStatus status)
        {
            if (result == Windows.Win32.PInvoke.HRESULT_FROM_WIN32(WIN32_ERROR.ERROR_INVALID_PASSWORD) &&
                status != PinAuthenticationStatus.Unspecified)
            {
                return;
            }
            ApiHelper.Validate(result);
        }

        /// <summary>Updates minimum PIN length, authorized RP IDs, and/or a future PIN-change requirement.</summary>
        /// <param name="minimumPinLength">4 to 63 Unicode code points; null preserves the existing policy.</param>
        /// <param name="forcePinChange">True requests a change; false cannot clear an existing requirement.</param>
        /// <param name="relyingPartyIds">Authorized RP IDs; null/empty preserves the existing list, not clears it.</param>
        /// <param name="cancellationToken">Signals native cancellation.</param>
        public void SetPinPolicy(uint? minimumPinLength = null, bool forcePinChange = false,
            string[]? relyingPartyIds = null, CancellationToken cancellationToken = default)
        {
            if (minimumPinLength.HasValue &&
                (minimumPinLength < NativeMethods.MinimumPinCodePoints || minimumPinLength > NativeMethods.MaximumPinUtf8Bytes))
            {
                throw new ArgumentOutOfRangeException(nameof(minimumPinLength));
            }
            string[] rpIds = relyingPartyIds ?? [];
            if (rpIds.Any(id => string.IsNullOrWhiteSpace(id) || id.Contains('\0', StringComparison.Ordinal)))
            {
                throw new ArgumentException("RP IDs must be non-empty and contain no NUL.", nameof(relyingPartyIds));
            }
            if (!minimumPinLength.HasValue && rpIds.Length == 0 && !forcePinChange)
            {
                throw new ArgumentException("Specify a minimum PIN length, RP IDs, or force PIN change.");
            }
            // The Windows API uses zero to preserve the current minimum PIN length.
            Run(cancel => ApiHelper.Validate(NativeMethods.CtapManageSetMinPinLength(cancel, _context, minimumPinLength ?? 0, rpIds, forcePinChange)),
                cancellationToken);
        }

        /// <summary>Sets the state of Always Require User Verification.</summary>
        /// <param name="enabled">True to require user verification even when the relying party does not request it; false to disable Always Require User Verification.</param>
        /// <param name="cancellationToken">Signals native cancellation.</param>
        public void SetAlwaysUv(bool enabled, CancellationToken cancellationToken = default) =>
            Run(cancel => ApiHelper.Validate(NativeMethods.CtapManageSetAlwaysUv(cancel, _context, enabled)), cancellationToken);

        /// <summary>Enables enterprise attestation; this API does not provide a disable operation.</summary>
        /// <param name="cancellationToken">Signals native cancellation.</param>
        public void EnableEnterpriseAttestation(CancellationToken cancellationToken = default) =>
            Run(cancel => ApiHelper.Validate(NativeMethods.CtapManageEnableEnterpriseAttestation(cancel, _context)), cancellationToken);

        /// <summary>Copies the complete serialized large-blob store without validating its size or integrity.</summary>
        /// <param name="cancellationToken">Signals native cancellation.</param>
        /// <returns>The complete store including its 16-byte checksum, without decryption, or null if Windows returns no data.</returns>
        public byte[]? GetLargeBlobs(CancellationToken cancellationToken = default) =>
            Run(cancel =>
            {
                ApiHelper.Validate(NativeMethods.CtapManageGetLargeBlobs(cancel, _context, out byte[]? data));
                return data;
            }, cancellationToken);

        /// <summary>Replaces the entire serialized large-blob store. Authenticate explicitly first.</summary>
        /// <param name="data">Serialized large-blob store; the caller is responsible for its schema and integrity.</param>
        /// <param name="cancellationToken">Signals native cancellation.</param>
        public void SetLargeBlobs(byte[] data, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(data);
            Run(cancel => ApiHelper.Validate(NativeMethods.CtapManageSetLargeBlobs(cancel, _context, data)), cancellationToken);
        }

        /// <summary>Submits one fingerprint enrollment sample. Authenticate explicitly first.</summary>
        /// <remarks>
        /// Call with <paramref name="beginNewEnrollment"/> set to true to start an enrollment, then false for each
        /// subsequent sample until the returned <see cref="FingerprintEnrollmentResult.IsComplete"/> is true. A reported
        /// non-good sample status is feedback to retake the sample and does not throw; only unreported failures throw.
        /// </remarks>
        /// <param name="beginNewEnrollment">True starts a new enrollment; false captures the next sample of the one in progress.</param>
        /// <param name="timeout">Per-sample capture timeout; <see cref="TimeSpan.Zero"/> requests the native default (about 20 seconds).</param>
        /// <param name="cancellationToken">Signals native cancellation.</param>
        /// <returns>The sample feedback and the number of remaining samples.</returns>
        public FingerprintEnrollmentResult EnrollFingerprint(bool beginNewEnrollment, TimeSpan timeout = default,
            CancellationToken cancellationToken = default)
        {
            uint timeoutMilliseconds = ToTimeoutMilliseconds(timeout);
            return Run(cancel =>
            {
                var result = NativeMethods.CtapManageEnrollFingerprint(cancel, _context, beginNewEnrollment,
                    timeoutMilliseconds, out FingerprintEnrollmentSampleStatus status, out uint remaining);
                // A reported sample status carries actionable feedback even when the HRESULT marks a poor or duplicate
                // sample; only a failure with no reported status (None) is a genuine error.
                if (status == FingerprintEnrollmentSampleStatus.None)
                {
                    ApiHelper.Validate(result);
                }
                return new FingerprintEnrollmentResult
                {
                    LastSampleStatus = status,
                    RemainingSamples = remaining,
                    IsComplete = result.Value >= 0 && remaining == 0
                };
            }, cancellationToken);
        }

        /// <summary>Cancels the fingerprint enrollment in progress. Succeeds with no effect when none is in progress.</summary>
        /// <param name="cancellationToken">Signals native cancellation.</param>
        public void CancelFingerprintEnrollment(CancellationToken cancellationToken = default) =>
            Run(cancel => ApiHelper.Validate(NativeMethods.CtapManageCancelEnrollFingerprint(cancel, _context)), cancellationToken);

        /// <summary>Removes every enrolled fingerprint template from the selected authenticator. Authenticate explicitly first.</summary>
        /// <param name="cancellationToken">Signals native cancellation.</param>
        public void RemoveAllFingerprints(CancellationToken cancellationToken = default) =>
            Run(cancel => ApiHelper.Validate(NativeMethods.CtapManageRemoveFingerprints(cancel, _context)), cancellationToken);

        /// <summary>Factory-resets the selected authenticator, irreversibly erasing all credentials, PIN, and biometrics.</summary>
        /// <remarks>
        /// Most authenticators only accept a reset shortly after insertion, so the user may be prompted to remove and
        /// reinsert the device; Windows retries HID reselection. The session's context is refreshed to the reset state.
        /// </remarks>
        /// <param name="cancellationToken">Signals native cancellation.</param>
        public void ResetDevice(CancellationToken cancellationToken = default) =>
            Run(cancel => ApiHelper.Validate(NativeMethods.CtapManageResetDevice(cancel, _context)), cancellationToken);

        /// <summary>Asynchronously authenticates the PIN to unlock authenticator management operations.</summary>
        /// <remarks>Keep the caller-owned PIN alive until completion. Authentication is attempted once without automatic retries.</remarks>
        /// <param name="pin">Caller-owned PIN.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>A task producing the PIN diagnostic and remaining retry count; zero retries can also mean unreported.</returns>
        public Task<(PinAuthenticationStatus Status, uint Retries)> AuthenticatePinAsync(SecureString pin, CancellationToken cancellationToken = default) =>
            Task.Run(() => AuthenticatePin(pin, cancellationToken), cancellationToken);

        /// <summary>Asynchronously enumerates copied discoverable credentials.</summary>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>A task producing independent credential display records.</returns>
        public Task<IReadOnlyList<DiscoverableCredentialDetails>> GetCredentialsAsync(CancellationToken cancellationToken = default) =>
            Task.Run(() => GetCredentials(cancellationToken), cancellationToken);

        /// <summary>Asynchronously deletes an exact credential ID, without retries.</summary>
        /// <param name="credentialId">Opaque credential ID.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>A task completing after the native deletion attempt.</returns>
        public Task DeleteCredentialAsync(byte[] credentialId, CancellationToken cancellationToken = default) =>
            Task.Run(() => DeleteCredential(credentialId, cancellationToken), cancellationToken);

        /// <summary>Asynchronously configures an initial authenticator PIN.</summary>
        /// <remarks>Keep the caller-owned PIN alive until completion.</remarks>
        /// <param name="newPin">Caller-owned new PIN.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>A task producing the PIN diagnostic reported by the operation.</returns>
        public Task<PinAuthenticationStatus> SetPinAsync(SecureString newPin, CancellationToken cancellationToken = default) =>
            Task.Run(() => SetPin(newPin, cancellationToken), cancellationToken);

        /// <summary>Asynchronously changes the authenticator PIN.</summary>
        /// <remarks>Keep both caller-owned PINs alive until completion. The change is attempted once without automatic retries.</remarks>
        /// <param name="currentPin">Caller-owned current PIN.</param>
        /// <param name="newPin">Caller-owned replacement PIN.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>A task producing the PIN diagnostic and remaining retry count; zero retries can also mean unreported.</returns>
        public Task<(PinAuthenticationStatus Status, uint Retries)> ChangePinAsync(SecureString currentPin, SecureString newPin, CancellationToken cancellationToken = default) =>
            Task.Run(() => ChangePin(currentPin, newPin, cancellationToken), cancellationToken);

        /// <summary>Asynchronously updates PIN policy without retries.</summary>
        /// <param name="minimumPinLength">Null preserves the current minimum.</param>
        /// <param name="forcePinChange">Requests a PIN change without clearing an existing requirement.</param>
        /// <param name="relyingPartyIds">Null or empty preserves authorized RP IDs.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>A task completing after the PIN policy update attempt.</returns>
        public Task SetPinPolicyAsync(uint? minimumPinLength = null, bool forcePinChange = false,
            string[]? relyingPartyIds = null, CancellationToken cancellationToken = default) =>
            Task.Run(() => SetPinPolicy(minimumPinLength, forcePinChange, relyingPartyIds, cancellationToken), cancellationToken);

        /// <summary>Asynchronously sets the state of Always Require User Verification.</summary>
        /// <param name="enabled">The desired state.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>A task completing after the Always Require User Verification configuration attempt.</returns>
        public Task SetAlwaysUvAsync(bool enabled, CancellationToken cancellationToken = default) =>
            Task.Run(() => SetAlwaysUv(enabled, cancellationToken), cancellationToken);

        /// <summary>Asynchronously enables enterprise attestation.</summary>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>A task completing after the enterprise attestation configuration attempt.</returns>
        public Task EnableEnterpriseAttestationAsync(CancellationToken cancellationToken = default) =>
            Task.Run(() => EnableEnterpriseAttestation(cancellationToken), cancellationToken);

        /// <summary>Asynchronously reads the complete serialized large-blob store.</summary>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>A task producing the serialized store and its checksum, or null if Windows returns no data.</returns>
        public Task<byte[]?> GetLargeBlobsAsync(CancellationToken cancellationToken = default) =>
            Task.Run(() => GetLargeBlobs(cancellationToken), cancellationToken);

        /// <summary>Asynchronously replaces the complete serialized large-blob store.</summary>
        /// <param name="data">Serialized store including checksum.</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>A task completing after the whole-store replacement attempt.</returns>
        public Task SetLargeBlobsAsync(byte[] data, CancellationToken cancellationToken = default) =>
            Task.Run(() => SetLargeBlobs(data, cancellationToken), cancellationToken);

        /// <summary>Asynchronously submits one fingerprint enrollment sample.</summary>
        /// <param name="beginNewEnrollment">True starts a new enrollment; false captures the next sample.</param>
        /// <param name="timeout">Per-sample capture timeout; <see cref="TimeSpan.Zero"/> requests the native default (about 20 seconds).</param>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>A task producing the sample feedback and the number of remaining samples.</returns>
        public Task<FingerprintEnrollmentResult> EnrollFingerprintAsync(bool beginNewEnrollment, TimeSpan timeout = default,
            CancellationToken cancellationToken = default) =>
            Task.Run(() => EnrollFingerprint(beginNewEnrollment, timeout, cancellationToken), cancellationToken);

        /// <summary>Asynchronously cancels the fingerprint enrollment in progress.</summary>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>A task completing after the cancellation attempt.</returns>
        public Task CancelFingerprintEnrollmentAsync(CancellationToken cancellationToken = default) =>
            Task.Run(() => CancelFingerprintEnrollment(cancellationToken), cancellationToken);

        /// <summary>Asynchronously removes every enrolled fingerprint template.</summary>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>A task completing after the removal attempt.</returns>
        public Task RemoveAllFingerprintsAsync(CancellationToken cancellationToken = default) =>
            Task.Run(() => RemoveAllFingerprints(cancellationToken), cancellationToken);

        /// <summary>Asynchronously factory-resets the selected authenticator.</summary>
        /// <param name="cancellationToken">Cancels the operation.</param>
        /// <returns>A task completing after the reset attempt.</returns>
        public Task ResetDeviceAsync(CancellationToken cancellationToken = default) =>
            Task.Run(() => ResetDevice(cancellationToken), cancellationToken);

        /// <summary>Returns the selected authenticator's identity, or the type name when it could not be recovered.</summary>
        public override string ToString() =>
            Context.ProviderType is not null || Context.ProviderName is not null || Context.DevicePath is not null
                ? Context.ToString()
                : nameof(AuthenticatorManagementSession);

        /// <summary>Releases the selected native context after any in-progress operation finishes.</summary>
        public void Dispose()
        {
            lock (_sync)
            {
                _context.Dispose();
            }
        }

        /// <summary>Converts a per-sample timeout to the native millisecond encoding, where zero requests the authenticator default.</summary>
        /// <param name="timeout">A non-negative timeout no larger than <see cref="uint.MaxValue"/> milliseconds.</param>
        /// <returns>The timeout in whole milliseconds.</returns>
        private static uint ToTimeoutMilliseconds(TimeSpan timeout)
        {
            double milliseconds = timeout.TotalMilliseconds;
            if (milliseconds < 0 || milliseconds > uint.MaxValue)
            {
                throw new ArgumentOutOfRangeException(nameof(timeout),
                    "The timeout must be non-negative and no larger than UInt32.MaxValue milliseconds.");
            }
            return (uint)milliseconds;
        }

        /// <summary>Serializes an operation while retaining a token-signaled native cancellation event.</summary>
        /// <typeparam name="T">The operation's managed result type.</typeparam>
        /// <param name="operation">Synchronous native work using the borrowed cancellation event.</param>
        /// <param name="token">Cancellation checked before dispatch and after completion.</param>
        /// <returns>The operation's managed result when not canceled.</returns>
        private T Run<T>(Func<SafeWaitHandle, T> operation, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            lock (_sync)
            {
                ObjectDisposedException.ThrowIf(_context.IsClosed, this);
                return RunWithCancellation(operation, token);
            }
        }

        /// <summary>Serializes a result-less operation while retaining a token-signaled native cancellation event.</summary>
        /// <param name="operation">Synchronous native work using the borrowed cancellation event.</param>
        /// <param name="token">Cancellation checked before dispatch and after completion.</param>
        private void Run(Action<SafeWaitHandle> operation, CancellationToken token) =>
            Run<object?>(cancel =>
            {
                operation(cancel);
                return null;
            }, token);

        /// <summary>Runs native work with a token-signaled cancellation event.</summary>
        /// <typeparam name="T">The operation's managed result type.</typeparam>
        /// <param name="operation">Synchronous native work using the borrowed cancellation event.</param>
        /// <param name="token">Cancellation checked before dispatch and after completion.</param>
        /// <returns>The operation's managed result when not canceled.</returns>
        private static T RunWithCancellation<T>(Func<SafeWaitHandle, T> operation, CancellationToken token)
        {
            using var cancellation = new EventWaitHandle(false, EventResetMode.ManualReset);
            using var registration = token.Register(() => cancellation.Set());
            token.ThrowIfCancellationRequested();
            T result = operation(cancellation.SafeWaitHandle);
            return result;
        }
    }
}
