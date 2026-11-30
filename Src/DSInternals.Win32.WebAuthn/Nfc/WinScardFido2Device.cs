namespace DSInternals.Win32.WebAuthn.Nfc
{
    /// <summary>Identity read from a FIDO2 authenticator presented to a PC/SC (NFC or contact) smart-card reader.</summary>
    /// <remarks>
    /// The serial number is obtained with vendor-specific APDUs after selecting the vendor's applet, so it is only
    /// populated for recognized vendors and when a card is present on the reader.
    /// </remarks>
    public sealed record WinScardFido2Device
    {
        /// <summary>The PC/SC reader name (for example "ACS ACR1252 Dual Reader PICC 0").</summary>
        public required string ReaderName { get; init; }

        /// <summary>The card's answer-to-reset, or null when it could not be read.</summary>
        public byte[]? Atr { get; init; }

        /// <summary>The authenticator serial number, or null when no card is present or the vendor is unrecognized.</summary>
        public string? SerialNumber { get; init; }

        /// <summary>The vendor whose applet produced <see cref="SerialNumber"/> (for example "Yubico"), or null.</summary>
        public string? SerialSource { get; init; }

        /// <summary>Returns the reader name with the serial number when one was recovered.</summary>
        public override string ToString() =>
            SerialNumber is null ? ReaderName : $"{ReaderName} (S/N {SerialNumber} via {SerialSource})";
    }
}
