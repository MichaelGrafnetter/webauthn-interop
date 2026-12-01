using System;
using System.Buffers.Binary;
using System.Linq;
using System.Security.Cryptography;
using HidSharp;

namespace DSInternals.Win32.WebAuthn.Hid
{
    /// <summary>
    /// Reads the serial number of a Yubico authenticator over its FIDO HID (CTAPHID) interface using the vendor
    /// device-configuration command. This is the only on-interface serial source for FIDO-only models such as the
    /// YubiKey Bio FIDO Edition, which expose no CCID or OTP interface.
    /// </summary>
    /// <remarks>
    /// Windows restricts raw read/write access to FIDO HID devices (usage page 0xF1D0) to elevated (administrator)
    /// processes, so this returns null unless the caller runs elevated. Yubico Authenticator meets the same
    /// restriction by performing the I/O in its LocalSystem "ykman-svc" service. The read is touchless: the
    /// device-configuration command needs no user presence. The command is Yubico-specific, so it is attempted only
    /// for Yubico devices.
    /// </remarks>
    public static class YubiKeyFidoSerialReader
    {
        /// <summary>USB vendor ID of Yubico authenticators.</summary>
        private const int YubicoVendorId = 0x1050;

        /// <summary>CTAPHID broadcast channel, used only to allocate a real channel during INIT.</summary>
        private const uint BroadcastChannel = 0xFFFFFFFF;

        /// <summary>CTAPHID INIT command, which allocates a channel and returns device info.</summary>
        private const byte CtapHidInit = 0x06;

        /// <summary>Yubico CTAPHID vendor command that returns the device configuration, including the serial.</summary>
        private const byte CtapHidYubicoDeviceConfig = 0x42;

        /// <summary>CTAPHID KEEPALIVE command the device sends while a request is still being processed.</summary>
        private const byte CtapHidKeepalive = 0xBB;

        /// <summary>High bit that marks a CTAPHID initialization packet (a continuation packet has it cleared).</summary>
        private const byte CtapHidInitPacketMarker = 0x80;

        /// <summary>Length in bytes of the CTAPHID initialization-packet header (channel, command, and payload length).</summary>
        private const int InitPacketHeaderLength = 7;

        /// <summary>Length in bytes of the CTAPHID continuation-packet header (channel and sequence).</summary>
        private const int ContinuationPacketHeaderLength = 5;

        /// <summary>Length of the random nonce sent in a CTAPHID INIT request and echoed in its response.</summary>
        private const int InitNonceLength = 8;

        /// <summary>Offset of the allocated channel within the CTAPHID INIT response payload (immediately after the nonce echo).</summary>
        private const int InitResponseChannelOffset = InitNonceLength;

        /// <summary>Milliseconds to wait for any single CTAPHID report before giving up on it.</summary>
        private const int ReadTimeoutMilliseconds = 500;

        /// <summary>Milliseconds to wait in total for a complete CTAPHID response, across keepalive frames.</summary>
        private const int OverallTimeoutMilliseconds = 2000;

        /// <summary>Reads the serial number of the Yubico FIDO authenticator at the given HID interface path.</summary>
        /// <param name="devicePath">A FIDO HID device interface path, such as one from <see cref="HidFido2Device.DevicePath"/>.</param>
        /// <returns>The serial number, or null when the device is not a reachable Yubico key or the caller is not elevated.</returns>
        public static uint? TryReadSerialNumber(string devicePath)
        {
            HidDevice? device = DeviceList.Local.GetHidDevices()
                .FirstOrDefault(candidate => string.Equals(candidate.DevicePath, devicePath, StringComparison.OrdinalIgnoreCase));
            return device is null ? null : TryReadSerialNumber(device);
        }

        /// <summary>Reads the serial number of a Yubico authenticator from an already-resolved HID device.</summary>
        /// <param name="device">The FIDO HID device to query.</param>
        /// <returns>The serial number, or null when the device is not a reachable Yubico key or the caller is not elevated.</returns>
        internal static uint? TryReadSerialNumber(HidDevice device)
        {
            // The device-configuration command is Yubico-specific; never send it to another vendor's authenticator.
            if (device.VendorID != YubicoVendorId)
            {
                return null;
            }

            try
            {
                // Opening a FIDO HID device for read/write requires elevation on Windows; TryOpen returns false otherwise.
                if (!device.TryOpen(out HidStream stream) || stream is null)
                {
                    return null;
                }

                using (stream)
                {
                    stream.ReadTimeout = ReadTimeoutMilliseconds;
                    stream.WriteTimeout = ReadTimeoutMilliseconds;

                    uint? channel = CtapHidInitialize(device, stream);
                    if (channel is null)
                    {
                        return null;
                    }

                    byte[]? config = CtapHidCall(device, stream, channel.Value, CtapHidYubicoDeviceConfig, Array.Empty<byte>());
                    return config is null ? null : YubicoDeviceInfo.TryReadSerialNumber(config);
                }
            }
            catch (Exception)
            {
                // Access denied (not elevated), device busy, or a transport/timeout error: report no serial.
                return null;
            }
        }

        /// <summary>Performs CTAPHID INIT to allocate a channel, verifying the echoed nonce.</summary>
        /// <param name="device">The FIDO HID device being queried.</param>
        /// <param name="stream">The open stream to the device.</param>
        /// <returns>The allocated channel identifier, or null when INIT fails.</returns>
        private static uint? CtapHidInitialize(HidDevice device, HidStream stream)
        {
            var nonce = new byte[InitNonceLength];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(nonce);
            }

            byte[]? response = CtapHidCall(device, stream, BroadcastChannel, CtapHidInit, nonce);
            // The response payload is the nonce echo followed by the 4-byte allocated channel and version/capability bytes.
            if (response is null || response.Length < InitResponseChannelOffset + 4)
            {
                return null;
            }
            for (int i = 0; i < InitNonceLength; i++)
            {
                if (response[i] != nonce[i])
                {
                    return null; // a response to someone else's INIT
                }
            }
            return BinaryPrimitives.ReadUInt32BigEndian(response.AsSpan(InitResponseChannelOffset));
        }

        /// <summary>Sends one CTAPHID request and returns the response payload.</summary>
        /// <param name="device">The FIDO HID device being queried.</param>
        /// <param name="stream">The open stream to the device.</param>
        /// <param name="channel">The channel to use (the broadcast channel for INIT).</param>
        /// <param name="command">The CTAPHID command byte (without the initialization-packet marker).</param>
        /// <param name="payload">The request payload (at most one initialization packet's worth here).</param>
        /// <returns>The response payload, or null on error or timeout.</returns>
        private static byte[]? CtapHidCall(HidDevice device, HidStream stream, uint channel, byte command, byte[] payload)
        {
            WriteInitPacket(device, stream, channel, command, payload);
            return ReadResponse(device, stream, channel, command);
        }

        /// <summary>Writes a single CTAPHID initialization packet (the only packet needed for these short requests).</summary>
        /// <param name="device">The FIDO HID device being queried.</param>
        /// <param name="stream">The open stream to the device.</param>
        /// <param name="channel">The channel to send on.</param>
        /// <param name="command">The CTAPHID command byte (without the initialization-packet marker).</param>
        /// <param name="payload">The request payload, at most 57 bytes.</param>
        private static void WriteInitPacket(HidDevice device, HidStream stream, uint channel, byte command, byte[] payload)
        {
            var report = new byte[device.GetMaxOutputReportLength()];
            // report[0] stays 0: FIDO uses an unnumbered HID report whose id HidSharp carries as the first buffer byte.
            Span<byte> packet = report.AsSpan(1);
            BinaryPrimitives.WriteUInt32BigEndian(packet, channel);                             // channel id (4 bytes)
            packet[sizeof(uint)] = (byte)(CtapHidInitPacketMarker | command);                   // command, with the init-packet marker
            BinaryPrimitives.WriteUInt16BigEndian(packet.Slice(sizeof(uint) + 1), (ushort)payload.Length); // BCNT: payload length
            payload.AsSpan().CopyTo(packet.Slice(InitPacketHeaderLength));                      // payload after the 7-byte header
            stream.Write(report);
        }

        /// <summary>Reads a CTAPHID response for the given channel/command, skipping keepalives and joining continuation packets.</summary>
        /// <param name="device">The FIDO HID device being queried.</param>
        /// <param name="stream">The open stream to the device.</param>
        /// <param name="channel">The channel the response must arrive on.</param>
        /// <param name="command">The CTAPHID command byte (without the initialization-packet marker) the response must carry.</param>
        /// <returns>The joined response payload, or null on an error frame or timeout.</returns>
        private static byte[]? ReadResponse(HidDevice device, HidStream stream, uint channel, byte command)
        {
            byte expectedCommand = (byte)(CtapHidInitPacketMarker | command);
            byte keepaliveCommand = (byte)(CtapHidInitPacketMarker | CtapHidKeepalive);
            DateTime deadline = DateTime.UtcNow.AddMilliseconds(OverallTimeoutMilliseconds);
            var report = new byte[device.GetMaxInputReportLength()];

            while (DateTime.UtcNow < deadline)
            {
                if (!TryRead(stream, report))
                {
                    return null;
                }

                const int packet = 1; // skip the leading report-id byte
                if (BinaryPrimitives.ReadUInt32BigEndian(report.AsSpan(packet)) != channel)
                {
                    continue; // a frame for another channel
                }
                byte responseCommand = report[packet + 4];
                if (responseCommand == keepaliveCommand)
                {
                    continue; // device is still working; keep waiting
                }
                if (responseCommand != expectedCommand)
                {
                    return null; // an error frame (e.g. 0xBF) or an unexpected command
                }

                int payloadLength = BinaryPrimitives.ReadUInt16BigEndian(report.AsSpan(packet + sizeof(uint) + 1));
                var payload = new byte[payloadLength];
                int available = report.Length - (packet + InitPacketHeaderLength);
                int copied = Math.Min(payloadLength, available);
                Array.Copy(report, packet + InitPacketHeaderLength, payload, 0, copied);

                while (copied < payloadLength && DateTime.UtcNow < deadline)
                {
                    if (!TryRead(stream, report))
                    {
                        return null;
                    }
                    if (BinaryPrimitives.ReadUInt32BigEndian(report.AsSpan(packet)) != channel)
                    {
                        continue; // not our channel
                    }
                    if ((report[packet + 4] & CtapHidInitPacketMarker) != 0)
                    {
                        return null; // expected a continuation packet, got an initialization packet
                    }
                    int chunkAvailable = report.Length - (packet + ContinuationPacketHeaderLength);
                    int chunk = Math.Min(payloadLength - copied, chunkAvailable);
                    Array.Copy(report, packet + ContinuationPacketHeaderLength, payload, copied, chunk);
                    copied += chunk;
                }

                return copied >= payloadLength ? payload : null;
            }

            return null; // timed out waiting for the response
        }

        /// <summary>Reads one HID input report, treating a read timeout as "no data".</summary>
        /// <param name="stream">The open stream to read from.</param>
        /// <param name="buffer">The buffer to receive the report.</param>
        /// <returns>True when at least one byte was read.</returns>
        private static bool TryRead(HidStream stream, byte[] buffer)
        {
            try
            {
                return stream.Read(buffer) > 0;
            }
            catch (TimeoutException)
            {
                return false;
            }
        }

    }
}
