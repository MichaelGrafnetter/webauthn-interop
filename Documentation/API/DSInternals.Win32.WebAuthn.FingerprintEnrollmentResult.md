# <a id="DSInternals_Win32_WebAuthn_FingerprintEnrollmentResult"></a> Class FingerprintEnrollmentResult

Namespace: [DSInternals.Win32.WebAuthn](DSInternals.Win32.WebAuthn.md)  
Assembly: DSInternals.Win32.WebAuthn.dll  

Reports the outcome of a single fingerprint enrollment sample.

```csharp
public sealed record FingerprintEnrollmentResult : IEquatable<FingerprintEnrollmentResult>
```

#### Inheritance

[object](https://learn.microsoft.com/dotnet/api/system.object) ← 
[FingerprintEnrollmentResult](DSInternals.Win32.WebAuthn.FingerprintEnrollmentResult.md)

#### Implements

[IEquatable<FingerprintEnrollmentResult\>](https://learn.microsoft.com/dotnet/api/system.iequatable\-1)

#### Inherited Members

[object.Equals\(object?\)](https://learn.microsoft.com/dotnet/api/system.object.equals\#system\-object\-equals\(system\-object\)), 
[object.Equals\(object?, object?\)](https://learn.microsoft.com/dotnet/api/system.object.equals\#system\-object\-equals\(system\-object\-system\-object\)), 
[object.GetHashCode\(\)](https://learn.microsoft.com/dotnet/api/system.object.gethashcode), 
[object.GetType\(\)](https://learn.microsoft.com/dotnet/api/system.object.gettype), 
[object.ReferenceEquals\(object?, object?\)](https://learn.microsoft.com/dotnet/api/system.object.referenceequals), 
[object.ToString\(\)](https://learn.microsoft.com/dotnet/api/system.object.tostring)

## Remarks

Enrollment proceeds one sample per call: begin a new enrollment, then capture additional samples until
<xref href="DSInternals.Win32.WebAuthn.FingerprintEnrollmentResult.IsComplete" data-throw-if-not-resolved="false"></xref> is true. A non-<xref href="DSInternals.Win32.WebAuthn.FIDO.FingerprintEnrollmentSampleStatus.Good" data-throw-if-not-resolved="false"></xref> status indicates
the sample should be retaken; it does not end the enrollment.

## Properties

### <a id="DSInternals_Win32_WebAuthn_FingerprintEnrollmentResult_IsComplete"></a> IsComplete

Whether enrollment finished with this sample.

```csharp
public bool IsComplete { get; init; }
```

#### Property Value

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="DSInternals_Win32_WebAuthn_FingerprintEnrollmentResult_LastSampleStatus"></a> LastSampleStatus

The quality feedback for the sample just submitted; <xref href="DSInternals.Win32.WebAuthn.FIDO.FingerprintEnrollmentSampleStatus.None" data-throw-if-not-resolved="false"></xref> when unset.

```csharp
public FingerprintEnrollmentSampleStatus LastSampleStatus { get; init; }
```

#### Property Value

 [FingerprintEnrollmentSampleStatus](DSInternals.Win32.WebAuthn.FIDO.FingerprintEnrollmentSampleStatus.md)

### <a id="DSInternals_Win32_WebAuthn_FingerprintEnrollmentResult_RemainingSamples"></a> RemainingSamples

The number of additional good samples still required to finish enrollment.

```csharp
public uint RemainingSamples { get; init; }
```

#### Property Value

 [uint](https://learn.microsoft.com/dotnet/api/system.uint32)

