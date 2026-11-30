/*
 * webauthn_undocumented.h
 *
 * Declarations for the UNDOCUMENTED exports of webauthn.dll
 * (the private FIDO2 security-key management API and the passkey-sync API).
 *
 * This header is for interoperability/documentation only.
 */

#ifndef WEBAUTHN_UNDOCUMENTED_H
#define WEBAUTHN_UNDOCUMENTED_H

#include <windows.h>
#include <guiddef.h>

#ifdef __cplusplus
extern "C" {
#endif

/* ==========================================================================
 * PART 1 - Private CTAP2 authenticator management API (security keys)
 * ========================================================================== */

/*
 * Provider-selection / transport mask. Returned by WebAuthNCtapGetSupportedTransports
 * and accepted by WebAuthNCtapManageSelect (0 = let Windows choose).
 * Derived from the internal _MapProviderTypeToTransport() string table.
 */
typedef enum _WEBAUTHN_CTAP_TRANSPORT {
    WEBAUTHN_CTAP_TRANSPORT_NONE     = 0x00000000, /* "no restriction" when passed to Select */
    WEBAUTHN_CTAP_TRANSPORT_HID      = 0x00000001, /* "Hid"      */
    WEBAUTHN_CTAP_TRANSPORT_NFC      = 0x00000002, /* "Nfc"      */
    WEBAUTHN_CTAP_TRANSPORT_BLE      = 0x00000004, /* "Ble"      */
    WEBAUTHN_CTAP_TRANSPORT_PLATFORM = 0x00000010, /* "Platform" */
    WEBAUTHN_CTAP_TRANSPORT_HYBRID   = 0x00000020  /* "Hybrid"   */
} WEBAUTHN_CTAP_TRANSPORT;

/* Tri-state used across the management context ABI (NOT a CBOR bool). */
typedef enum _WEBAUTHN_CTAP_REPORTED_BOOLEAN {
    WEBAUTHN_CTAP_REPORTED_FALSE      = -1,
    WEBAUTHN_CTAP_REPORTED_UNREPORTED =  0,
    WEBAUTHN_CTAP_REPORTED_TRUE       =  1
} WEBAUTHN_CTAP_REPORTED_BOOLEAN;

/* Context.PinState */
typedef enum _WEBAUTHN_CTAP_PIN_STATE {
    WEBAUTHN_CTAP_PIN_STATE_UNAVAILABLE =  0,
    WEBAUTHN_CTAP_PIN_STATE_UNSET       = -1,
    WEBAUTHN_CTAP_PIN_STATE_SET         =  1,
    WEBAUTHN_CTAP_PIN_STATE_BLOCKED     =  2
} WEBAUTHN_CTAP_PIN_STATE;

/* Context.FingerprintState */
typedef enum _WEBAUTHN_CTAP_FINGERPRINT_STATE {
    WEBAUTHN_CTAP_FINGERPRINT_STATE_UNAVAILABLE  =  0,
    WEBAUTHN_CTAP_FINGERPRINT_STATE_EMPTY        = -1,
    WEBAUTHN_CTAP_FINGERPRINT_STATE_ENROLLED     =  1,
    WEBAUTHN_CTAP_FINGERPRINT_STATE_PIN_REQUIRED = -2
} WEBAUTHN_CTAP_FINGERPRINT_STATE;

/* Context.CredentialManagementState */
typedef enum _WEBAUTHN_CTAP_CREDMGMT_STATE {
    WEBAUTHN_CTAP_CREDMGMT_STATE_UNAVAILABLE  =  0,
    WEBAUTHN_CTAP_CREDMGMT_STATE_AVAILABLE    =  1,
    WEBAUTHN_CTAP_CREDMGMT_STATE_PIN_REQUIRED = -2
} WEBAUTHN_CTAP_CREDMGMT_STATE;

/* Context.FingerprintKind - CTAP2 fingerprintKind for the nonzero values. */
typedef enum _WEBAUTHN_CTAP_FINGERPRINT_KIND {
    WEBAUTHN_CTAP_FINGERPRINT_KIND_UNAVAILABLE = 0,
    WEBAUTHN_CTAP_FINGERPRINT_KIND_TOUCH       = 1,
    WEBAUTHN_CTAP_FINGERPRINT_KIND_SWIPE       = 2
} WEBAUTHN_CTAP_FINGERPRINT_KIND;

/* Windows PIN diagnostic returned beside the HRESULT by the PIN operations. */
typedef enum _WEBAUTHN_CTAP_PIN_AUTH_STATUS {
    WEBAUTHN_CTAP_PIN_AUTH_UNSPECIFIED              = 0,
    WEBAUTHN_CTAP_PIN_AUTH_PIN_REQUIRED             = 1,
    WEBAUTHN_CTAP_PIN_AUTH_PIN_NOT_SET              = 2,
    WEBAUTHN_CTAP_PIN_AUTH_PIN_VERIFICATION_FAILED  = 3,
    WEBAUTHN_CTAP_PIN_AUTH_PIN_POLICY_VIOLATION     = 4,
    WEBAUTHN_CTAP_PIN_AUTH_PIN_BLOCKED              = 5,
    WEBAUTHN_CTAP_PIN_AUTH_POWER_CYCLE_REQUIRED     = 6
} WEBAUTHN_CTAP_PIN_AUTH_STATUS;

/* CTAP2 lastEnrollSampleStatus returned by WebAuthNCtapManageEnrollFingerprint
 * (out "lastSampleStatus"); -1 = none reported. */
typedef enum _WEBAUTHN_CTAP_ENROLL_SAMPLE_STATUS {
    WEBAUTHN_CTAP_ENROLL_SAMPLE_NONE                        = -1,
    WEBAUTHN_CTAP_ENROLL_SAMPLE_GOOD                        = 0x00,
    WEBAUTHN_CTAP_ENROLL_SAMPLE_TOO_HIGH                    = 0x01,
    WEBAUTHN_CTAP_ENROLL_SAMPLE_TOO_LOW                     = 0x02,
    WEBAUTHN_CTAP_ENROLL_SAMPLE_TOO_LEFT                    = 0x03,
    WEBAUTHN_CTAP_ENROLL_SAMPLE_TOO_RIGHT                   = 0x04,
    WEBAUTHN_CTAP_ENROLL_SAMPLE_TOO_FAST                    = 0x05,
    WEBAUTHN_CTAP_ENROLL_SAMPLE_TOO_SLOW                    = 0x06,
    WEBAUTHN_CTAP_ENROLL_SAMPLE_POOR_QUALITY                = 0x07,
    WEBAUTHN_CTAP_ENROLL_SAMPLE_TOO_SKEWED                  = 0x08,
    WEBAUTHN_CTAP_ENROLL_SAMPLE_TOO_SHORT                   = 0x09,
    WEBAUTHN_CTAP_ENROLL_SAMPLE_MERGE_FAILURE               = 0x0A,
    WEBAUTHN_CTAP_ENROLL_SAMPLE_EXISTS                      = 0x0B,
    WEBAUTHN_CTAP_ENROLL_SAMPLE_NO_USER_ACTIVITY           = 0x0D,
    WEBAUTHN_CTAP_ENROLL_SAMPLE_NO_USER_PRESENCE_TRANSITION = 0x0E
} WEBAUTHN_CTAP_ENROLL_SAMPLE_STATUS;

/* Opaque inner context owned by the outer management context (real PDB name). */
typedef struct _WEBAUTHN_CTAP_MANAGE_INTERNAL_CONTEXT WEBAUTHN_CTAP_MANAGE_INTERNAL_CONTEXT;

/*
 * The versioned management context handle returned by WebAuthNCtapManageSelect and
 * passed to every other WebAuthNCtapManage* call. Reconstructed; 0x58 bytes (x64).
 * Version 1 is the first 0x2C bytes; version 2 (current) adds the policy tail.
 */
typedef struct _WEBAUTHN_CTAP_MANAGE_CONTEXT {
    /* ---- Version 1 ---- */
    DWORD                                   Version;                          /* 0x00: 1 or 2 */
    WEBAUTHN_CTAP_MANAGE_INTERNAL_CONTEXT*  InternalContext;                  /* 0x08: borrowed */
    WEBAUTHN_CTAP_TRANSPORT                 Transport;                        /* 0x10: selected provider's transport */
    WEBAUTHN_CTAP_PIN_STATE                 PinState;                         /* 0x14 */
    DWORD                                   PinRetries;                       /* 0x18: 0 may also mean unreported */
    WEBAUTHN_CTAP_FINGERPRINT_STATE         FingerprintState;                 /* 0x1C */
    WEBAUTHN_CTAP_FINGERPRINT_KIND          FingerprintKind;                  /* 0x20 */
    DWORD                                   MaxFingerprintCaptureSamples;     /* 0x24: CTAP maxCaptureSamplesRequiredForEnroll */
    WEBAUTHN_CTAP_CREDMGMT_STATE            CredentialManagementState;        /* 0x28 */
    /* ---- Version 2 (policy tail; present when Version >= 2) ---- */
    BOOL                                    AuthenticatorConfigSupported;     /* 0x2C */
    WEBAUTHN_CTAP_REPORTED_BOOLEAN          EnterpriseAttestationEnabled;     /* 0x30 */
    WEBAUTHN_CTAP_REPORTED_BOOLEAN          AlwaysUvEnabled;                  /* 0x34 */
    DWORD                                   MinimumPinLength;                 /* 0x38: code points; 0 = unreported */
    WEBAUTHN_CTAP_REPORTED_BOOLEAN          ForcePinChange;                   /* 0x3C */
    BOOL                                    SetMinPinLengthSupported;         /* 0x40 */
    DWORD                                   MaximumRpIds;                     /* 0x44: RP IDs accepted by SetMinPinLength */
    DWORD                                   MaximumSerializedLargeBlobBytes;  /* 0x48: incl. checksum; 0 = unreported */
    DWORD                                   MaximumMessageSize;               /* 0x4C: CTAP maxMsgSize; 0 = unreported */
    BOOL                                    RemainingCredentialsPresent;      /* 0x50 */
    DWORD                                   RemainingDiscoverableCredentials; /* 0x54: valid iff RemainingCredentialsPresent */
} WEBAUTHN_CTAP_MANAGE_CONTEXT;

/*
 * One resident-credential display record. Reconstructed. The record Version equals
 * 3 when the "SecurityKeyMgmt" feature flag is OFF and 4 when ON (current builds use
 * 4). Versions 1/2 are older-build layouts sharing the V1 prefix. All pointers are
 * borrowed and owned by the list; free the list with WebAuthNCtapManageFreeDisplayCredentials.
 */
typedef struct _WEBAUTHN_CTAP_MANAGE_CREDENTIAL_DETAILS {
    /* ---- shared prefix (all versions) ---- */
    DWORD   Version;                /* 0x00 */
    PCWSTR  RelyingPartyId;         /* 0x08 */
    PCWSTR  UserName;               /* 0x10 */
    PCWSTR  UserDisplayName;        /* 0x18 */
    DWORD   CredentialIdLength;     /* 0x20 */
    PBYTE   CredentialId;           /* 0x28 */
    DWORD   IsResidentCredential;   /* 0x30: always 1; Settings UI reads it as a bool (reconstructed) */
    DWORD   IsCredentialProtectionOptional; /* 0x34: 1 unless credProtect (resp. key 0x0A) is 2 or 3 (reconstructed) */
    /* ---- Version 3+ ---- */
    DWORD   LargeBlobKeyLength;     /* 0x38: 0 if none */
    PBYTE   LargeBlobKey;           /* 0x40: credential-record blob after the public key */
    /* ---- Version 4 ---- */
    INT32   CoseAlgorithm;          /* 0x48: e.g. -7 (ES256); 0 if not decoded */
    PCWSTR  CoseAlgorithmName;      /* 0x50: human-readable (Cose::AlgToHumanReadableString) */
    DWORD   UserIdLength;           /* 0x58: 0 if none */
    PBYTE   UserId;                 /* 0x60: WebAuthn user handle */
} WEBAUTHN_CTAP_MANAGE_CREDENTIAL_DETAILS;

/* Header of the display-credential list (reconstructed). */
typedef struct _WEBAUTHN_CTAP_MANAGE_CREDENTIAL_DETAILS_LIST {
    DWORD                                     Count;    /* 0x00 */
    WEBAUTHN_CTAP_MANAGE_CREDENTIAL_DETAILS** Records;  /* 0x08: array of Count record pointers */
} WEBAUTHN_CTAP_MANAGE_CREDENTIAL_DETAILS_LIST;

/* -------- Functions (all require the CryptSvc caller authorization) -------- */

/* Broker-wide supported transport mask; does not select a device.
 * pTransactionId may be NULL to let Windows generate one. */
HRESULT WINAPI WebAuthNCtapGetSupportedTransports(
    _Out_ WEBAUTHN_CTAP_TRANSPORT* pTransports,
    _In_opt_ const GUID* pTransactionId);

/* Select an authenticator and allocate an owned management context.
 * The context must be released with WebAuthNCtapManageClose even on failure. */
HRESULT WINAPI WebAuthNCtapManageSelect(
    _In_ HANDLE hCancellationEvent,
    _In_ WEBAUTHN_CTAP_TRANSPORT Transports,
    _In_opt_ const GUID* pTransactionId,
    _Outptr_ WEBAUTHN_CTAP_MANAGE_CONTEXT** ppContext);

/* Release a management context and all interior allocations. */
void WINAPI WebAuthNCtapManageClose(
    _In_ WEBAUTHN_CTAP_MANAGE_CONTEXT* pContext);

/* Authenticate a PIN once (does not retry). pwszPin is a writable UTF-16 buffer the
 * callee may erase. pStatus receives the Windows PIN diagnostic; pRetries the
 * remaining attempts. An ERROR_INVALID_PASSWORD HRESULT with a reported status is
 * expected on a wrong PIN. */
HRESULT WINAPI WebAuthNCtapManageAuthenticatePin(
    _In_ HANDLE hCancellationEvent,
    _In_ WEBAUTHN_CTAP_MANAGE_CONTEXT* pContext,
    _Inout_ PWSTR pwszPin,
    _Out_ WEBAUTHN_CTAP_PIN_AUTH_STATUS* pStatus,
    _Out_ DWORD* pRetries);

/* Install an initial PIN (fails if one already exists). */
HRESULT WINAPI WebAuthNCtapManageSetPin(
    _In_ HANDLE hCancellationEvent,
    _In_ WEBAUTHN_CTAP_MANAGE_CONTEXT* pContext,
    _Inout_ PWSTR pwszNewPin,
    _Out_ WEBAUTHN_CTAP_PIN_AUTH_STATUS* pStatus);

/* Change an existing PIN in one step (no separate authenticate call). */
HRESULT WINAPI WebAuthNCtapManageChangePin(
    _In_ HANDLE hCancellationEvent,
    _In_ WEBAUTHN_CTAP_MANAGE_CONTEXT* pContext,
    _Inout_ PWSTR pwszCurrentPin,
    _Inout_ PWSTR pwszNewPin,
    _Out_ WEBAUTHN_CTAP_PIN_AUTH_STATUS* pStatus,
    _Out_ DWORD* pRetries);

/* Enumerate resident (discoverable) credentials for display.
 * Free *ppList with WebAuthNCtapManageFreeDisplayCredentials. */
HRESULT WINAPI WebAuthNCtapManageGetDisplayCredentials(
    _In_ HANDLE hCancellationEvent,
    _In_ WEBAUTHN_CTAP_MANAGE_CONTEXT* pContext,
    _Outptr_ WEBAUTHN_CTAP_MANAGE_CREDENTIAL_DETAILS_LIST** ppList);

void WINAPI WebAuthNCtapManageFreeDisplayCredentials(
    _In_ WEBAUTHN_CTAP_MANAGE_CREDENTIAL_DETAILS_LIST* pList);

/* Delete the resident credential with the exact opaque credential id. */
HRESULT WINAPI WebAuthNCtapManageDeleteCredential(
    _In_ HANDLE hCancellationEvent,
    _In_ WEBAUTHN_CTAP_MANAGE_CONTEXT* pContext,
    _In_ DWORD CredentialIdLength,
    _In_reads_bytes_(CredentialIdLength) const BYTE* pbCredentialId);

/* authenticatorConfig: toggleAlwaysUv. setting is a REPORTED_BOOLEAN. */
HRESULT WINAPI WebAuthNCtapManageSetAlwaysUv(
    _In_ HANDLE hCancellationEvent,
    _In_ WEBAUTHN_CTAP_MANAGE_CONTEXT* pContext,
    _In_ WEBAUTHN_CTAP_REPORTED_BOOLEAN Setting);

/* authenticatorConfig: enableEnterpriseAttestation (no disable counterpart). */
HRESULT WINAPI WebAuthNCtapManageEnableEnterpriseAttestation(
    _In_ HANDLE hCancellationEvent,
    _In_ WEBAUTHN_CTAP_MANAGE_CONTEXT* pContext);

/* authenticatorConfig: setMinPINLength / RP-ID disclosure / force PIN change.
 * MinimumPinLength 0 preserves the current value; RpIdCount 0 preserves the list;
 * rgpwszRpIds is a borrowed PCWSTR array; fForceChange TRUE requests a PIN change. */
HRESULT WINAPI WebAuthNCtapManageSetMinPinLength(
    _In_ HANDLE hCancellationEvent,
    _In_ WEBAUTHN_CTAP_MANAGE_CONTEXT* pContext,
    _In_ DWORD MinimumPinLength,
    _In_ DWORD RpIdCount,
    _In_reads_opt_(RpIdCount) PCWSTR* rgpwszRpIds,
    _In_ BOOL fForceChange);

/* Read the full serialized large-blob store (COM task memory; incl. checksum). */
HRESULT WINAPI WebAuthNCtapManageGetLargeBlobs(
    _In_ HANDLE hCancellationEvent,
    _In_ WEBAUTHN_CTAP_MANAGE_CONTEXT* pContext,
    _Out_ DWORD* pcbData,
    _Outptr_result_bytebuffer_(*pcbData) PBYTE* ppbData);

/* Replace the full serialized large-blob store (Windows handles fragmentation). */
HRESULT WINAPI WebAuthNCtapManageSetLargeBlobs(
    _In_ HANDLE hCancellationEvent,
    _In_ WEBAUTHN_CTAP_MANAGE_CONTEXT* pContext,
    _In_ DWORD cbData,
    _In_reads_bytes_(cbData) const BYTE* pbData);

/* Submit one fingerprint enrollment sample (authenticatorBioEnrollment).
 * fBeginNewEnrollment TRUE = enrollBegin, FALSE = enrollCaptureNextSample.
 * TimeoutMilliseconds 0 = native default (20000). pLastSampleStatus receives the
 * CTAP lastEnrollSampleStatus (or -1); pRemainingSamples the remaining good samples.
 * Enrollment is complete when the call succeeds and *pRemainingSamples == 0. */
HRESULT WINAPI WebAuthNCtapManageEnrollFingerprint(
    _In_ HANDLE hCancellationEvent,
    _In_ WEBAUTHN_CTAP_MANAGE_CONTEXT* pContext,
    _In_ BOOL fBeginNewEnrollment,
    _In_ DWORD TimeoutMilliseconds,
    _Out_ INT32* pLastSampleStatus,
    _Out_ DWORD* pRemainingSamples);

/* Cancel the enrollment in progress (uses the template id stored in the context). */
HRESULT WINAPI WebAuthNCtapManageCancelEnrollFingerprint(
    _In_ HANDLE hCancellationEvent,
    _In_ WEBAUTHN_CTAP_MANAGE_CONTEXT* pContext);

/* Remove ALL enrolled fingerprint templates. */
HRESULT WINAPI WebAuthNCtapManageRemoveFingerprints(
    _In_ HANDLE hCancellationEvent,
    _In_ WEBAUTHN_CTAP_MANAGE_CONTEXT* pContext);

/* Factory-reset the authenticator (authenticatorReset). Re-selects the device and
 * retries HID reselection up to 3x (Sleep 500ms) to allow remove/reinsert. */
HRESULT WINAPI WebAuthNCtapManageResetDevice(
    _In_ HANDLE hCancellationEvent,
    _In_ WEBAUTHN_CTAP_MANAGE_CONTEXT* pContext);


/* ==========================================================================
 * PART 2 - Private passkey SYNC API (Microsoft-account-backed Windows Hello
 *          passkeys, trusted-device roster, one-time setup/recovery).
 *
 * Distinct subsystem (webauthnsyncclient.cpp / webauthnngc.cpp / webauthnots.cpp).
 * Backed by COM objects (ISyncedPasskeyAuthenticatorLowPriv, IMCloudOpsOffline),
 * ALPC-RPC into CryptSvc, the per-user registry, and the Microsoft-account cloud
 * recovery blob (NgcMCloud::RecoveryBlob). Struct layouts here are PARTIAL.
 * ========================================================================== */

/* Cloud sync state value (GetSyncStatus / IsSyncEnabled). */
typedef enum _WEBAUTHN_SYNC_STATE_VALUE {
    WEBAUTHN_SYNC_STATE_OFF     = 0,
    WEBAUTHN_SYNC_STATE_ON      = 1,
    WEBAUTHN_SYNC_STATE_PENDING = 2
} WEBAUTHN_SYNC_STATE_VALUE;

typedef struct _WEBAUTHN_SYNC_STATE WEBAUTHN_SYNC_STATE;              /* [PDB] partial */
typedef struct _WEBAUTHN_TRUSTED_DEVICE_LIST WEBAUTHN_TRUSTED_DEVICE_LIST; /* [PDB] partial */
typedef enum _WEBAUTHN_OTS_STATE { WEBAUTHN_OTS_STATE_INPROGRESS = 0,
                                   WEBAUTHN_OTS_STATE_DONE = 2 } WEBAUTHN_OTS_STATE; /* [PDB] partial */

/* Capability probes. On 26H2 these return constants: first-party = FALSE, third-party = TRUE. */
HRESULT WINAPI WebAuthNSyncIsFirstPartyProviderSupported(_Out_ BOOL* pfSupported);
HRESULT WINAPI WebAuthNSyncIsThirdPartyProviderSupported(_Out_ BOOL* pfSupported);

/* Is cloud passkey sync enabled for the signed-in account? Optional second out
 * receives a secondary provider-state value. */
HRESULT WINAPI WebAuthNSyncIsSyncEnabled(_Out_opt_ DWORD* pfEnabled, _Out_opt_ DWORD* pState, _Reserved_ void* pReserved);

/* Enable (nonzero) or disable (0) cloud sync. On disable, falls back to local-device save. */
HRESULT WINAPI WebAuthNSyncToggleSync(_In_ int fEnable, _In_opt_ void* pReserved1, _In_opt_ void* pReserved2);

/* Allocate/free the cloud sync status blob. */
HRESULT WINAPI WebAuthNSyncGetSyncStatus(_Outptr_ WEBAUTHN_SYNC_STATE** ppState, _In_opt_ void* pReserved1, _In_opt_ void* pReserved2);
void    WINAPI WebAuthNSyncFreeSyncStatus(_In_ WEBAUTHN_SYNC_STATE* pState);

/* Enumerate / free the user's trusted devices (built from the MS-account recovery blob). */
HRESULT WINAPI WebAuthNSyncGetTrustedDeviceList(_Outptr_ WEBAUTHN_TRUSTED_DEVICE_LIST** ppList, _In_opt_ void* pReserved1, _In_opt_ void* pReserved2);
void    WINAPI WebAuthNSyncFreeTrustedDeviceList(_In_ WEBAUTHN_TRUSTED_DEVICE_LIST* pList);

/* Trusted-device roster mutations (RPC into CryptSvc). */
HRESULT WINAPI WebAuthNSyncAddTrustedDevice(_In_ void* pDevice1, _In_ void* pDevice2, _Out_opt_ long* pResult);
HRESULT WINAPI WebAuthNSyncRemoveTrustedDevice(_In_ void* pDevice, _In_ DWORD DeviceId);
HRESULT WINAPI WebAuthNSyncRenameTrustedDevice(_In_ void* pDevice, _In_ DWORD DeviceId, _In_ PCWSTR pwszNewName);

/* Reset the account's synced-passkey store, then re-enable local-device save. */
HRESULT WINAPI WebAuthNSyncResetAccount(_In_ const IID* pAccount, _In_opt_ void* pReserved1, _In_opt_ void* pReserved2);

/* Local-device ("save passkeys on this device") toggle, stored in the user registry
 * (LocalToggleStatus / LocalToggleEnabledByUser). */
HRESULT WINAPI WebAuthNSyncCheckEnableSaveLocalDevice(void);
HRESULT WINAPI WebAuthNSyncIsSaveLocalDeviceEnabled(_Out_ DWORD* pfEnabled, _Out_ int* pfActive);
HRESULT WINAPI WebAuthNSyncToggleSaveLocalDevice(_In_ int fEnable);

/* One-Time Setup / recovery wizard driver. Action selects the step:
 * 1=save to MS account, 2=save to MS account (skip future), 3=save another way,
 * 4=recover passkeys, 5=recover+verify, 6=complete, 7=verification failed,
 * 8=canceled, 9=skipped. */
HRESULT WINAPI WebAuthNSyncOTSApi(_In_opt_ HWND hWnd, _In_ DWORD Flags, _In_ int Action, _Inout_ WEBAUTHN_OTS_STATE* pState);

/* Stubs on current builds (return E_NOTIMPL / E_NOINTERFACE). */
HRESULT WINAPI WebAuthNSyncRunSettingsOTS(void);
HRESULT WINAPI WebAuthNSyncInvalidateCredentialCache(void);

#ifdef __cplusplus
}
#endif

#endif /* WEBAUTHN_UNDOCUMENTED_H */
