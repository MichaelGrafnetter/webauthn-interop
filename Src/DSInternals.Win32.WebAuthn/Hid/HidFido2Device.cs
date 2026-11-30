namespace DSInternals.Win32.WebAuthn.Hid
{
    /// <summary>Identity information read from a USB FIDO2 (CTAPHID) authenticator's HID descriptors.</summary>
    /// <remarks>
    /// All fields come from the device's USB descriptors via touchless HID control queries, so no user presence is
    /// required. A field is null when the authenticator does not publish that descriptor; notably, some models (such
    /// as YubiKeys) suppress the USB serial-number descriptor, so <see cref="SerialNumber"/> is null for them even
    /// though a serial exists.
    /// </remarks>
    public sealed record HidFido2Device
    {
        /// <summary>The HID device interface path (for example a \\?\hid#vid_1050&amp;... path).</summary>
        public required string DevicePath { get; init; }

        /// <summary>The USB vendor identifier.</summary>
        public ushort VendorId { get; init; }

        /// <summary>The USB product identifier.</summary>
        public ushort ProductId { get; init; }

        /// <summary>The product string (for example "Solo 4.1.5" or "YubiKey FIDO"), or null when unavailable.</summary>
        public string? ProductName { get; init; }

        /// <summary>The manufacturer string (for example "SoloKeys" or "Yubico"), or null when unavailable.</summary>
        public string? Manufacturer { get; init; }

        /// <summary>The USB serial-number string, or null when the authenticator does not publish one.</summary>
        public string? SerialNumber { get; init; }

        /// <summary>Returns the most descriptive available identity for the device.</summary>
        public override string ToString()
        {
            string model = ProductName ?? $"VID_{VendorId:X4}&PID_{ProductId:X4}";
            return SerialNumber is null ? model : $"{model} (S/N {SerialNumber})";
        }
    }
}
