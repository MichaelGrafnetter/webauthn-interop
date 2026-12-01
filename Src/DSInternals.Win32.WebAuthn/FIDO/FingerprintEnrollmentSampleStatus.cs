using System.Diagnostics.CodeAnalysis;

namespace DSInternals.Win32.WebAuthn.FIDO
{
    /// <summary>Describes the quality feedback for the most recent fingerprint enrollment sample.</summary>
    /// <remarks>
    /// The non-negative values are the CTAP2 lastEnrollSampleStatus codes returned by the authenticatorBioEnrollment
    /// enrollCaptureNextSample response. <see cref="None"/> is a Windows management sentinel used when no sample status
    /// was reported, for example before the first sample or after a non-sample failure.
    /// </remarks>
    /// <seealso href="https://fidoalliance.org/specs/fido-v2.2-rd-20230321/fido-client-to-authenticator-protocol-v2.2-rd-20230321.html#lastEnrollSampleStatus">CTAP2 lastEnrollSampleStatus</seealso>
    public enum FingerprintEnrollmentSampleStatus
    {
        /// <summary>No sample status was reported.</summary>
        None = -1,

        /// <summary>Good fingerprint capture.</summary>
        Good = 0x00,

        /// <summary>Fingerprint was too high.</summary>
        TooHigh = 0x01,

        /// <summary>Fingerprint was too low.</summary>
        TooLow = 0x02,

        /// <summary>Fingerprint was too far left.</summary>
        TooLeft = 0x03,

        /// <summary>Fingerprint was too far right.</summary>
        TooRight = 0x04,

        /// <summary>Fingerprint moved too fast.</summary>
        TooFast = 0x05,

        /// <summary>Fingerprint moved too slow.</summary>
        TooSlow = 0x06,

        /// <summary>Fingerprint was of poor quality.</summary>
        PoorQuality = 0x07,

        /// <summary>Fingerprint was too skewed.</summary>
        TooSkewed = 0x08,

        /// <summary>Fingerprint capture was too short.</summary>
        TooShort = 0x09,

        /// <summary>The captured sample could not be merged with previous samples.</summary>
        MergeFailure = 0x0A,

        /// <summary>The fingerprint already exists.</summary>
        Exists = 0x0B,

        /// <summary>No user activity was detected.</summary>
        NoUserActivity = 0x0D,

        /// <summary>No user presence transition was detected.</summary>
        NoUserPresenceTransition = 0x0E
    }
}
