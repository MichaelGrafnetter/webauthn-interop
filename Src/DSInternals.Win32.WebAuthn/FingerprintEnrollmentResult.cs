using DSInternals.Win32.WebAuthn.FIDO;

namespace DSInternals.Win32.WebAuthn
{
    /// <summary>Reports the outcome of a single fingerprint enrollment sample.</summary>
    /// <remarks>
    /// Enrollment proceeds one sample per call: begin a new enrollment, then capture additional samples until
    /// <see cref="IsComplete"/> is true. A non-<see cref="FingerprintEnrollmentSampleStatus.Good"/> status indicates
    /// the sample should be retaken; it does not end the enrollment.
    /// </remarks>
    public sealed record FingerprintEnrollmentResult
    {
        /// <summary>The quality feedback for the sample just submitted; <see cref="FingerprintEnrollmentSampleStatus.None"/> when unset.</summary>
        public FingerprintEnrollmentSampleStatus LastSampleStatus { get; init; } = FingerprintEnrollmentSampleStatus.None;

        /// <summary>The number of additional good samples still required to finish enrollment.</summary>
        public uint RemainingSamples { get; init; }

        /// <summary>Whether enrollment finished with this sample.</summary>
        public bool IsComplete { get; init; }
    }
}
