# <a id="DSInternals_Win32_WebAuthn_FIDO_FingerprintEnrollmentSampleStatus"></a> Enum FingerprintEnrollmentSampleStatus

Namespace: [DSInternals.Win32.WebAuthn.FIDO](DSInternals.Win32.WebAuthn.FIDO.md)  
Assembly: DSInternals.Win32.WebAuthn.dll  

Describes the quality feedback for the most recent fingerprint enrollment sample.

```csharp
public enum FingerprintEnrollmentSampleStatus
```

## Fields

`None = -1` 

No sample status was reported.



`Good = 0` 

Good fingerprint capture.



`TooHigh = 1` 

Fingerprint was too high.



`TooLow = 2` 

Fingerprint was too low.



`TooLeft = 3` 

Fingerprint was too far left.



`TooRight = 4` 

Fingerprint was too far right.



`TooFast = 5` 

Fingerprint moved too fast.



`TooSlow = 6` 

Fingerprint moved too slow.



`PoorQuality = 7` 

Fingerprint was of poor quality.



`TooSkewed = 8` 

Fingerprint was too skewed.



`TooShort = 9` 

Fingerprint capture was too short.



`MergeFailure = 10` 

The captured sample could not be merged with previous samples.



`Exists = 11` 

The fingerprint already exists.



`NoUserActivity = 13` 

No user activity was detected.



`NoUserPresenceTransition = 14` 

No user presence transition was detected.



## Remarks

The non-negative values are the CTAP2 lastEnrollSampleStatus codes returned by the authenticatorBioEnrollment
enrollCaptureNextSample response. <xref href="DSInternals.Win32.WebAuthn.FIDO.FingerprintEnrollmentSampleStatus.None" data-throw-if-not-resolved="false"></xref> is a Windows management sentinel used when no sample status
was reported, for example before the first sample or after a non-sample failure.

## See Also

[https://fidoalliance.org/specs/fido\-v2.2\-rd\-20230321/fido\-client\-to\-authenticator\-protocol\-v2.2\-rd\-20230321.html\#lastEnrollSampleStatus](https://fidoalliance.org/specs/fido\-v2.2\-rd\-20230321/fido\-client\-to\-authenticator\-protocol\-v2.2\-rd\-20230321.html\#lastEnrollSampleStatus)

