using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Formats.Asn1;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using PCSC;
using PCSC.Iso7816;

namespace DSInternals.Win32.WebAuthn.Nfc
{
    /// <summary>
    /// Enumerates PC/SC readers and reads the serial number of a presented FIDO2 authenticator.
    /// </summary>
    /// <remarks>
    /// Built on PCSC / PCSC.Iso7816. Serial extraction runs most-specific first: the Yubico management applet
    /// (GetDeviceInfo TLV) and the Token2 OTP applet (vendor command), then the GlobalPlatform CUID derived from the
    /// card's CPLC (which is what HID Crescendo Manager shows as the serial and is available on most JavaCard/GP-based
    /// authenticators), and finally the reader-level ISO 14443 UID as a universal fallback. A reader with no card, or a
    /// card none of these recognise, yields an entry with a null serial.
    /// </remarks>
    public sealed class WinScardFido2Enumerator
    {
        /// <summary>AID of the Yubico management applet, whose GetDeviceInfo command exposes the device serial.</summary>
        private static readonly byte[] YubicoManagementAid = { 0xA0, 0x00, 0x00, 0x05, 0x27, 0x47, 0x11, 0x17 };

        /// <summary>INS byte of the Yubico GetDeviceInfo (ReadConfig) command.</summary>
        private const byte YubicoReadConfigIns = 0x1D;

        /// <summary>AID of the Token2 OTP applet, whose vendor command returns the device serial.</summary>
        private static readonly byte[] Token2OtpAid = { 0xF0, 0x00, 0x00, 0x01, 0x4F, 0x74, 0x70, 0x01 };

        /// <summary>Payload of the Token2 serial command: tag 0xD1, length 0x10 (16), then sixteen zero value bytes.</summary>
        private static readonly byte[] Token2SerialCommandData =
        {
            0xD1, 0x10, // tag 0xD1, value length = 16 bytes
            0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
            0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00 // sixteen zero value bytes
        };

        /// <summary>INS byte of the Token2 vendor serial command.</summary>
        private const byte Token2SerialIns = 0x33;

        /// <summary>ASN.1 tag number of the Token2 serial TLV: private class, primitive (encoded as 0xD1).</summary>
        private const int Token2AsnTagNumber = 0x11;

        /// <summary>P1 byte of the GlobalPlatform GET DATA command selecting the CPLC object (tag 0x9F7F).</summary>
        private const byte CplcTagP1 = 0x9F;

        /// <summary>P2 byte of the GlobalPlatform GET DATA command selecting the CPLC object (tag 0x9F7F).</summary>
        private const byte CplcTagP2 = 0x7F;

        /// <summary>ASN.1 tag number of the CPLC object: context-specific and primitive, i.e. the GET DATA tag 0x9F7F.</summary>
        private const int CplcAsnTagNumber = 0x7F;

        /// <summary>Byte offset of the 2-byte IC Fabricator field within the CPLC record.</summary>
        private const int CplcFabricatorOffset = 0;

        /// <summary>Byte offset of the 2-byte IC Type field within the CPLC record.</summary>
        private const int CplcTypeOffset = 2;

        /// <summary>Byte offset of the 4-byte IC Serial Number field within the CPLC record.</summary>
        private const int CplcSerialOffset = 12;

        /// <summary>Byte offset of the 2-byte IC Batch Identifier field within the CPLC record.</summary>
        private const int CplcBatchOffset = 16;

        /// <summary>Smallest CPLC length that still covers every field used to assemble the GlobalPlatform CUID.</summary>
        private const int CplcMinimumLength = 18;

        /// <summary>Logger for diagnostics about context establishment and reader discovery.</summary>
        private readonly ILogger _logger;

        /// <summary>Initialises the enumerator with an optional logger.</summary>
        /// <param name="logger">Logger for diagnostics; when null, diagnostics are discarded.</param>
        public WinScardFido2Enumerator(ILogger? logger = null)
        {
            _logger = logger ?? NullLogger.Instance;
        }

        /// <summary>Enumerates every PC/SC reader and reads the serial of any recognised authenticator present.</summary>
        /// <returns>One entry per reader; <see cref="WinScardFido2Device.SerialNumber"/> is null without a card or a match.</returns>
        public IReadOnlyList<WinScardFido2Device> Enumerate()
        {
            var devices = new List<WinScardFido2Device>();

            ISCardContext context;
            try
            {
                context = ContextFactory.Instance.Establish(SCardScope.System);
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "PC/SC context establishment failed; the Smart Card service may not be running.");
                return devices;
            }

            using (context)
            {
                string[] readers;
                try
                {
                    readers = context.GetReaders();
                }
                catch (Exception ex)
                {
                    _logger.LogDebug(ex, "Failed to list PC/SC readers.");
                    return devices;
                }

                _logger.LogDebug("PC/SC readers found: {ReaderCount}.", readers?.Length ?? 0);
                foreach (string readerName in readers ?? Array.Empty<string>())
                {
                    devices.Add(ReadReader(context, readerName));
                }
            }

            return devices;
        }

        /// <summary>Connects to one reader and attempts to recover a serial number from a presented card.</summary>
        /// <param name="context">The established PC/SC context the reader belongs to.</param>
        /// <param name="readerName">The PC/SC name of the reader to connect to.</param>
        /// <returns>A device entry for the reader, with a null serial when no card or match is found.</returns>
        private WinScardFido2Device ReadReader(ISCardContext context, string readerName)
        {
            try
            {
                using var reader = new IsoReader(context, readerName, SCardShareMode.Shared,
                    SCardProtocol.T0 | SCardProtocol.T1, releaseContextOnDispose: false);
                (string? serial, string? source) = ReadSerial(reader);
                return new WinScardFido2Device { ReaderName = readerName, SerialNumber = serial, SerialSource = source };
            }
            catch (Exception ex)
            {
                // No card present, reader busy, or a transport error: report the reader without a serial.
                _logger.LogDebug(ex, "Reader '{ReaderName}' returned no serial.", readerName);
                return new WinScardFido2Device { ReaderName = readerName };
            }
        }

        /// <summary>Tries each serial source in order of specificity and returns the first that succeeds.</summary>
        /// <param name="reader">The ISO 7816 reader connected to the presented card.</param>
        /// <returns>The serial and the name of the source that produced it, or <c>(null, null)</c> when none matched.</returns>
        /// <remarks>
        /// Order: Yubico and Token2 vendor applets, then the GlobalPlatform CUID from CPLC (covers HID Crescendo and
        /// other JavaCard/GP authenticators), and finally the reader-level contactless UID as a universal fallback.
        /// </remarks>
        private static (string? Serial, string? Source) ReadSerial(IsoReader reader)
        {
            string? yubico = TryReadYubicoSerial(reader);
            if (yubico is not null)
            {
                return (yubico, "Yubico");
            }

            string? token2 = TryReadToken2Serial(reader);
            if (token2 is not null)
            {
                return (token2, "Token2");
            }

            string? globalPlatform = TryReadGlobalPlatformCuid(reader);
            if (globalPlatform is not null)
            {
                return (globalPlatform, "GlobalPlatform CUID");
            }

            string? uid = TryReadContactlessUid(reader);
            if (uid is not null)
            {
                return (uid, "ISO 14443 UID");
            }

            return (null, null);
        }

        /// <summary>Reads the serial from the Yubico management applet's GetDeviceInfo TLV (tag 0x02, big-endian).</summary>
        /// <param name="reader">The ISO 7816 reader connected to the presented card.</param>
        /// <returns>The decimal serial number, or null when the applet is absent or returns no serial.</returns>
        private static string? TryReadYubicoSerial(IsoReader reader)
        {
            if (!SelectApplet(reader, YubicoManagementAid))
            {
                return null;
            }

            var getInfo = new CommandApdu(IsoCase.Case2Short, reader.ActiveProtocol)
            {
                CLA = 0x00,
                INS = YubicoReadConfigIns,
                P1 = 0x00,
                P2 = 0x00,
                Le = 0x00 // request all available response bytes
            };
            Response response = reader.Transmit(getInfo);
            if (!IsSuccess(response))
            {
                return null;
            }

            // The CCID GetDeviceInfo response is the same device-configuration TLV the FIDO transport returns.
            return YubicoDeviceInfo.TryReadSerialNumber(response.GetData())?.ToString();
        }

        /// <summary>Reads the ASCII serial from the Token2 OTP applet's vendor command (tag 0xD1).</summary>
        /// <param name="reader">The ISO 7816 reader connected to the presented card.</param>
        /// <returns>The ASCII serial, or null when the applet is absent or returns no serial.</returns>
        private static string? TryReadToken2Serial(IsoReader reader)
        {
            if (!SelectApplet(reader, Token2OtpAid))
            {
                return null;
            }

            var command = new CommandApdu(IsoCase.Case4Short, reader.ActiveProtocol)
            {
                CLA = 0x80, // proprietary class
                INS = Token2SerialIns,
                P1 = 0x00,
                P2 = 0x00,
                Data = Token2SerialCommandData,
                Le = 0x00 // request all available response bytes
            };
            Response response = reader.Transmit(command);
            if (!IsSuccess(response))
            {
                return null;
            }

            try
            {
                // The serial is a single private-class primitive TLV (tag 0xD1); read its ASCII value.
                var asn = new AsnReader(response.GetData(), AsnEncodingRules.BER);
                byte[] value = asn.ReadOctetString(new Asn1Tag(TagClass.Private, Token2AsnTagNumber));
                string serial = Encoding.ASCII.GetString(value).Trim('\0').Trim();
                return serial.Length == 0 ? null : serial;
            }
            catch (AsnContentException)
            {
                return null;
            }
        }

        /// <summary>
        /// Reads the GlobalPlatform CUID from the card's CPLC: IC Fabricator, IC Type, IC Batch Identifier and IC Serial
        /// Number, concatenated and grouped as HID Crescendo Manager presents the serial (e.g. 4790-d600-3782-1478-2121).
        /// </summary>
        /// <param name="reader">The ISO 7816 reader connected to the presented card.</param>
        /// <returns>The grouped-hex CUID, or null when the card manager or CPLC is unavailable.</returns>
        private static string? TryReadGlobalPlatformCuid(IsoReader reader)
        {
            // Select the default Issuer Security Domain (card manager): SELECT by name with an empty AID.
            var selectCardManager = new CommandApdu(IsoCase.Case2Short, reader.ActiveProtocol)
            {
                CLA = 0x00,
                INS = 0xA4, // SELECT
                P1 = 0x04,  // select by DF name (AID)
                P2 = 0x00,  // first or only occurrence
                Le = 0x00
            };
            if (!TrySelect(reader, selectCardManager))
            {
                return null;
            }

            var getCplc = new CommandApdu(IsoCase.Case2Short, reader.ActiveProtocol)
            {
                CLA = 0x80, // proprietary class
                INS = 0xCA, // GET DATA
                P1 = CplcTagP1,
                P2 = CplcTagP2,
                Le = 0x00 // request all available response bytes
            };
            Response response;
            try
            {
                response = reader.Transmit(getCplc);
            }
            catch (Exception)
            {
                return null;
            }
            if (!IsSuccess(response))
            {
                return null;
            }

            byte[]? cplc = UnwrapCplc(response.GetData());
            if (cplc is null || cplc.Length < CplcMinimumLength)
            {
                return null;
            }

            // The GlobalPlatform CUID as HID Crescendo Manager shows it: IC Fabricator, IC Type, IC Batch Identifier,
            // and the two 2-byte halves of the IC Serial Number, each rendered as a lower-case 16-bit group.
            ReadOnlySpan<byte> bytes = cplc;
            return string.Format("{0:x4}-{1:x4}-{2:x4}-{3:x4}-{4:x4}",
                BinaryPrimitives.ReadUInt16BigEndian(bytes.Slice(CplcFabricatorOffset)),
                BinaryPrimitives.ReadUInt16BigEndian(bytes.Slice(CplcTypeOffset)),
                BinaryPrimitives.ReadUInt16BigEndian(bytes.Slice(CplcBatchOffset)),
                BinaryPrimitives.ReadUInt16BigEndian(bytes.Slice(CplcSerialOffset)),                  // IC Serial Number, high half
                BinaryPrimitives.ReadUInt16BigEndian(bytes.Slice(CplcSerialOffset + sizeof(ushort)))); // IC Serial Number, low half
        }

        /// <summary>Reads the contactless card's ISO 14443 UID via the PC/SC reader pseudo-APDU (FF CA 00 00 00).</summary>
        /// <param name="reader">The ISO 7816 reader connected to the presented card.</param>
        /// <returns>The uppercase-hex UID, or null on a contact reader or a card that rejects the pseudo-APDU.</returns>
        private static string? TryReadContactlessUid(IsoReader reader)
        {
            var getUid = new CommandApdu(IsoCase.Case2Short, reader.ActiveProtocol)
            {
                CLA = 0xFF, // PC/SC pseudo-APDU class (handled by the reader, not the card)
                INS = 0xCA, // GET DATA
                P1 = 0x00,  // 0x00 = UID
                P2 = 0x00,
                Le = 0x00
            };
            try
            {
                Response response = reader.Transmit(getUid);
                if (!IsSuccess(response))
                {
                    return null;
                }
                byte[] data = response.GetData();
                return data.Length == 0 ? null : Convert.ToHexString(data);
            }
            catch (Exception)
            {
                // Contact-only readers and some cards reject the UID pseudo-APDU; report no serial.
                return null;
            }
        }

        /// <summary>Selects an applet by AID and reports whether the card accepted it.</summary>
        /// <param name="reader">The ISO 7816 reader connected to the presented card.</param>
        /// <param name="aid">The application identifier to select.</param>
        /// <returns>True when the card returned a success status word (0x9000).</returns>
        private static bool SelectApplet(IsoReader reader, byte[] aid)
        {
            var select = new CommandApdu(IsoCase.Case4Short, reader.ActiveProtocol)
            {
                CLA = 0x00,
                INS = 0xA4, // SELECT
                P1 = 0x04,  // select by DF name (AID)
                P2 = 0x00,  // first or only occurrence
                Data = aid,
                Le = 0x00
            };
            return TrySelect(reader, select);
        }

        /// <summary>Transmits a SELECT command, swallowing transport errors so one failed path does not abort the rest.</summary>
        /// <param name="reader">The ISO 7816 reader connected to the presented card.</param>
        /// <param name="select">The prepared SELECT command APDU.</param>
        /// <returns>True when the card returned a success status word (0x9000).</returns>
        private static bool TrySelect(IsoReader reader, CommandApdu select)
        {
            try
            {
                return IsSuccess(reader.Transmit(select));
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>Returns whether a response carries the success status word 0x9000.</summary>
        /// <param name="response">The response returned by the card.</param>
        /// <returns>True when SW1 is 0x90 and SW2 is 0x00.</returns>
        private static bool IsSuccess(Response response) => response.SW1 == 0x90 && response.SW2 == 0x00;

        /// <summary>Strips the enclosing context-specific 0x9F7F tag from a GET DATA CPLC response, returning the raw CPLC bytes.</summary>
        /// <param name="data">The response body returned by the CPLC GET DATA command.</param>
        /// <returns>The raw CPLC bytes, or null when the response is not a well-formed CPLC object.</returns>
        private static byte[]? UnwrapCplc(byte[] data)
        {
            try
            {
                var reader = new AsnReader(data, AsnEncodingRules.BER);
                return reader.ReadOctetString(new Asn1Tag(TagClass.ContextSpecific, CplcAsnTagNumber));
            }
            catch (AsnContentException)
            {
                return null;
            }
        }

    }
}
