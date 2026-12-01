# <a id="DSInternals_Win32_WebAuthn_DiscoverableCredentialDetails"></a> Class DiscoverableCredentialDetails

Namespace: [DSInternals.Win32.WebAuthn](DSInternals.Win32.WebAuthn.md)  
Assembly: DSInternals.Win32.WebAuthn.dll  

Describes a discoverable credential's identifier, relying party, and user account.

```csharp
public sealed class DiscoverableCredentialDetails
```

#### Inheritance

[object](https://learn.microsoft.com/dotnet/api/system.object) ← 
[DiscoverableCredentialDetails](DSInternals.Win32.WebAuthn.DiscoverableCredentialDetails.md)

#### Inherited Members

[object.Equals\(object?\)](https://learn.microsoft.com/dotnet/api/system.object.equals\#system\-object\-equals\(system\-object\)), 
[object.Equals\(object?, object?\)](https://learn.microsoft.com/dotnet/api/system.object.equals\#system\-object\-equals\(system\-object\-system\-object\)), 
[object.GetHashCode\(\)](https://learn.microsoft.com/dotnet/api/system.object.gethashcode), 
[object.GetType\(\)](https://learn.microsoft.com/dotnet/api/system.object.gettype), 
[object.ReferenceEquals\(object?, object?\)](https://learn.microsoft.com/dotnet/api/system.object.referenceequals), 
[object.ToString\(\)](https://learn.microsoft.com/dotnet/api/system.object.tostring)

## Remarks

The relying party display name and credential backup flags are not supplied by the private display API.
The user handle, large-blob key, and COSE algorithm are populated only when the authenticator and the
Windows build report them through the version-4 display record; otherwise they are null.

## Properties

### <a id="DSInternals_Win32_WebAuthn_DiscoverableCredentialDetails_CoseAlgorithm"></a> CoseAlgorithm

The credential public key's COSE algorithm, or null when the display record did not supply one.

```csharp
public Algorithm? CoseAlgorithm { get; init; }
```

#### Property Value

 [Algorithm](DSInternals.Win32.WebAuthn.COSE.Algorithm.md)?

#### Remarks

Only the version-4 display record carries the algorithm (for example <xref href="DSInternals.Win32.WebAuthn.COSE.Algorithm.ES256" data-throw-if-not-resolved="false"></xref>).

### <a id="DSInternals_Win32_WebAuthn_DiscoverableCredentialDetails_CoseAlgorithmName"></a> CoseAlgorithmName

A human-readable name for <xref href="DSInternals.Win32.WebAuthn.DiscoverableCredentialDetails.CoseAlgorithm" data-throw-if-not-resolved="false"></xref> as produced by Windows, or null when unavailable.

```csharp
public string? CoseAlgorithmName { get; init; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)?

### <a id="DSInternals_Win32_WebAuthn_DiscoverableCredentialDetails_CredentialId"></a> CredentialId

The opaque credential identifier.

```csharp
public required byte[] CredentialId { get; init; }
```

#### Property Value

 [byte](https://learn.microsoft.com/dotnet/api/system.byte)\[\]

### <a id="DSInternals_Win32_WebAuthn_DiscoverableCredentialDetails_IsCredentialProtectionOptional"></a> IsCredentialProtectionOptional

Whether the credential's CTAP2 credProtect policy is the permissive userVerificationOptional level (1) or absent, rather than a level that hides the credential until user verification.

```csharp
public bool IsCredentialProtectionOptional { get; init; }
```

#### Property Value

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

#### Remarks

credProtect governs when the <em>authenticator reveals the credential</em> during a username-less (discoverable)
request; it does not say whether a relying party requires user verification to sign in. Windows derives this
boolean (the raw level is not exposed by the display API): it is <a href="https://learn.microsoft.com/dotnet/csharp/language-reference/builtin-types/bool">true</a> for credProtect level 1
(userVerificationOptional) or an absent extension — the credential is surfaced during discovery without user
verification — and <a href="https://learn.microsoft.com/dotnet/csharp/language-reference/builtin-types/bool">false</a> for the more restrictive levels 2 (userVerificationOptionalWithCredentialIDList)
and 3 (userVerificationRequired), where the credential is only returned in a discoverable request after user
verification. See <xref href="DSInternals.Win32.WebAuthn.Interop.ManagementCredentialDetailsOut.IsCredentialProtectionOptional" data-throw-if-not-resolved="false"></xref>.

### <a id="DSInternals_Win32_WebAuthn_DiscoverableCredentialDetails_IsResidentCredential"></a> IsResidentCredential

Whether Windows marked the record as a resident (discoverable) credential.

```csharp
public bool IsResidentCredential { get; init; }
```

#### Property Value

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

#### Remarks

The display API only enumerates resident credentials, so Windows sets this for every record; it is exposed
for completeness. See <xref href="DSInternals.Win32.WebAuthn.Interop.ManagementCredentialDetailsOut.IsResidentCredential" data-throw-if-not-resolved="false"></xref>.

### <a id="DSInternals_Win32_WebAuthn_DiscoverableCredentialDetails_LargeBlobKey"></a> LargeBlobKey

The credential's large-blob key bytes, or null when none were reported.

```csharp
public byte[]? LargeBlobKey { get; init; }
```

#### Property Value

 [byte](https://learn.microsoft.com/dotnet/api/system.byte)\[\]?

#### Remarks

Supplied only by the version-3 and version-4 display records.

### <a id="DSInternals_Win32_WebAuthn_DiscoverableCredentialDetails_RelyingPartyId"></a> RelyingPartyId

The relying party identifier, if supplied.

```csharp
public string? RelyingPartyId { get; init; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)?

### <a id="DSInternals_Win32_WebAuthn_DiscoverableCredentialDetails_UserDisplayName"></a> UserDisplayName

The account display name, if supplied.

```csharp
public string? UserDisplayName { get; init; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)?

### <a id="DSInternals_Win32_WebAuthn_DiscoverableCredentialDetails_UserId"></a> UserId

The WebAuthn user handle (user ID) bytes, or null when the display record did not supply one.

```csharp
public byte[]? UserId { get; init; }
```

#### Property Value

 [byte](https://learn.microsoft.com/dotnet/api/system.byte)\[\]?

#### Remarks

Only the version-4 display record carries the user handle.

### <a id="DSInternals_Win32_WebAuthn_DiscoverableCredentialDetails_UserName"></a> UserName

The account name, if supplied.

```csharp
public string? UserName { get; init; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)?

