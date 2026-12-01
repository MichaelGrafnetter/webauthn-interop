namespace DSInternals.Win32.WebAuthn
{
    /// <summary>
    /// Parses a Yubico device-configuration (GetDeviceInfo) response. The YubiKey management application returns the
    /// same length-prefixed TLV structure over every transport (CCID GetDeviceInfo, OTP, and the FIDO CTAPHID vendor
    /// command), so both the NFC and HID serial readers share this parser; only the way the bytes are fetched differs.
    /// </summary>
    internal static class YubicoDeviceInfo
    {
        /// <summary>TLV tag of the serial number; its value is a big-endian unsigned integer.</summary>
        private const byte SerialTag = 0x02;

        /// <summary>Reads the serial number from a Yubico device-configuration response.</summary>
        /// <param name="deviceConfig">The response payload: an optional length prefix followed by TLV entries.</param>
        /// <returns>The serial number, or null when the serial tag is absent or zero.</returns>
        public static uint? TryReadSerialNumber(byte[] deviceConfig)
        {
            // The payload optionally begins with a byte giving the length of the remaining TLV data; skip it when present.
            int index = (deviceConfig.Length >= 1 && deviceConfig[0] == deviceConfig.Length - 1) ? 1 : 0;
            while (index + 1 < deviceConfig.Length)
            {
                byte tag = deviceConfig[index];
                int length = deviceConfig[index + 1];
                int valueStart = index + 2;
                if (valueStart + length > deviceConfig.Length)
                {
                    break;
                }
                if (tag == SerialTag)
                {
                    uint serial = 0;
                    for (int k = 0; k < length; k++)
                    {
                        serial = (serial << 8) | deviceConfig[valueStart + k];
                    }
                    return serial == 0 ? null : serial;
                }
                index = valueStart + length;
            }
            return null;
        }
    }
}
