using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace DSInternals.Win32.WebAuthn.Interop.Tests
{
    /// <summary>Owns synthetic native allocations used to exercise credential list marshaling.</summary>
    internal sealed class ManagementInteropNativeCredentialList : ManagementCredentialListSafeHandle
    {
        /// <summary>Tracks every allocation that must be released with the synthetic native list.</summary>
        private readonly List<IntPtr> _allocations = new List<IntPtr>();

        /// <summary>Creates a fixture around an already allocated native list header.</summary>
        /// <param name="pointer">Pointer to the native list header to own.</param>
        private ManagementInteropNativeCredentialList(IntPtr pointer)
        {
            Pointer = pointer;
            _allocations.Add(pointer);
            SetHandle(pointer);
        }

        /// <summary>Gets the pointer passed to the production marshaler.</summary>
        internal IntPtr Pointer { get; }

        /// <summary>Gets the number of times the synthetic native list was released.</summary>
        internal int ReleaseCount { get; private set; }

        /// <summary>Builds one credential record with the specified private ABI version and ID.</summary>
        /// <param name="version">Display record version from one through four, or another value for rejection tests.</param>
        /// <param name="id">Credential ID bytes, or null to create a nonempty null-pointer field.</param>
        /// <returns>An owned native list suitable for marshaler tests.</returns>
        internal static ManagementInteropNativeCredentialList Create(uint version, byte[]? id)
        {
            int recordSize = version switch
            {
                3 => Marshal.SizeOf<ManagementCredentialV3>(),
                4 => Marshal.SizeOf<ManagementCredentialDetailsOut>(),
                _ => Marshal.SizeOf<ManagementCredentialV1>()
            };
            var result = new ManagementInteropNativeCredentialList(
                Marshal.AllocHGlobal(Marshal.SizeOf<ManagementCredentialList>()));
            IntPtr record = result.Alloc(recordSize);

            var writer = new RecordWriter(record);
            writer.UInt32(version);
            writer.Pointer(result.AllocString("example.com"));
            writer.Pointer(result.AllocString("alice"));
            writer.Pointer(result.AllocString("Alice Example"));
            writer.UInt32(id == null ? 1u : checked((uint)id.Length));
            writer.Pointer(id == null ? IntPtr.Zero : result.AllocBytes(id));
            writer.UInt32(7); // IsResidentCredential
            writer.UInt32(9); // IsCredentialProtectionOptional
            // Only write trailing fields that the allocated record size (set by the version switch above) actually
            // reserves; an out-of-range version is sized as a v1 record, so it must not write v3/v4 tails.
            if (version is 3 or 4)
            {
                byte[] largeBlobKey = { 0xAA, 0xBB, 0xCC, 0xDD };
                writer.UInt32(checked((uint)largeBlobKey.Length));
                writer.Pointer(result.AllocBytes(largeBlobKey));
            }
            if (version == 4)
            {
                byte[] userId = { 0x01, 0x02, 0x03, 0x04, 0x05 };
                writer.Int32(-7); // CoseAlgorithm (ES256)
                writer.Pointer(result.AllocString("ES256"));
                writer.UInt32(checked((uint)userId.Length));
                writer.Pointer(result.AllocBytes(userId));
            }

            result.WriteHeader(1, record);
            return result;
        }

        /// <summary>Builds a list header with caller-controlled count and record-array pointer.</summary>
        /// <param name="count">Reported native item count.</param>
        /// <param name="records">Native array pointer, including null or sentinel pointers for invalid cases.</param>
        /// <returns>An owned native list header.</returns>
        internal static ManagementInteropNativeCredentialList CreateEmpty(uint count, IntPtr records)
        {
            var result = new ManagementInteropNativeCredentialList(
                Marshal.AllocHGlobal(Marshal.SizeOf<ManagementCredentialList>()));
            Marshal.WriteInt32(result.Pointer, 0, unchecked((int)count));
            Marshal.WriteIntPtr(result.Pointer, IntPtr.Size, records);
            return result;
        }

        /// <summary>Builds one v1 record with caller-controlled credential length and ID pointer.</summary>
        /// <param name="length">Reported credential-ID length.</param>
        /// <param name="id">Credential-ID pointer, including null or sentinel values.</param>
        /// <returns>An owned list that exposes the supplied bounds to the marshaler.</returns>
        internal static ManagementInteropNativeCredentialList CreateWithCredentialLength(uint length, IntPtr id)
        {
            var result = new ManagementInteropNativeCredentialList(
                Marshal.AllocHGlobal(Marshal.SizeOf<ManagementCredentialList>()));
            IntPtr record = result.Alloc(Marshal.SizeOf<ManagementCredentialV1>());
            var writer = new RecordWriter(record);
            writer.UInt32(1);
            writer.Pointer(IntPtr.Zero);
            writer.Pointer(IntPtr.Zero);
            writer.Pointer(IntPtr.Zero);
            writer.UInt32(length);
            writer.Pointer(id);
            result.WriteHeader(1, record);
            return result;
        }

        /// <summary>Writes the native list header with the supplied count and single record pointer.</summary>
        /// <param name="count">Reported native item count.</param>
        /// <param name="record">The single record pointer stored in a fresh pointer array.</param>
        private void WriteHeader(uint count, IntPtr record)
        {
            IntPtr records = Alloc(IntPtr.Size);
            Marshal.WriteIntPtr(records, record);
            Marshal.WriteInt32(Pointer, 0, unchecked((int)count));
            Marshal.WriteIntPtr(Pointer, IntPtr.Size, records);
        }

        /// <summary>Allocates and tracks an unmanaged block for fixture data.</summary>
        /// <param name="size">Number of bytes to allocate.</param>
        /// <returns>The allocated unmanaged address.</returns>
        private IntPtr Alloc(int size)
        {
            IntPtr pointer = Marshal.AllocHGlobal(size);
            _allocations.Add(pointer);
            return pointer;
        }

        /// <summary>Allocates and tracks a null-terminated UTF-16 string.</summary>
        /// <param name="value">String value stored in native memory.</param>
        /// <returns>The unmanaged string address.</returns>
        private IntPtr AllocString(string value)
        {
            IntPtr pointer = Marshal.StringToHGlobalUni(value);
            _allocations.Add(pointer);
            return pointer;
        }

        /// <summary>Allocates and tracks a copy of credential bytes.</summary>
        /// <param name="value">Bytes to copy to unmanaged memory.</param>
        /// <returns>The unmanaged byte-buffer address.</returns>
        private IntPtr AllocBytes(byte[] value)
        {
            IntPtr pointer = Marshal.AllocHGlobal(value.Length);
            Marshal.Copy(value, 0, pointer, value.Length);
            _allocations.Add(pointer);
            return pointer;
        }

        /// <summary>Releases every unmanaged allocation exactly once.</summary>
        /// <returns>True after releasing all fixture allocations.</returns>
        protected override bool ReleaseHandle()
        {
            ReleaseCount++;
            foreach (IntPtr allocation in _allocations)
            {
                Marshal.FreeHGlobal(allocation);
            }
            return true;
        }

        /// <summary>Writes native record fields at naturally aligned, pointer-size-aware offsets.</summary>
        private struct RecordWriter(IntPtr record)
        {
            private int _offset;

            /// <summary>Writes a four-byte unsigned field at its aligned offset.</summary>
            internal void UInt32(uint value) => Int32(unchecked((int)value));

            /// <summary>Writes a four-byte signed field at its aligned offset.</summary>
            internal void Int32(int value)
            {
                _offset = Align(_offset, sizeof(int));
                Marshal.WriteInt32(record, _offset, value);
                _offset += sizeof(int);
            }

            /// <summary>Writes a pointer-sized field at its aligned offset.</summary>
            internal void Pointer(IntPtr value)
            {
                _offset = Align(_offset, IntPtr.Size);
                Marshal.WriteIntPtr(record, _offset, value);
                _offset += IntPtr.Size;
            }

            /// <summary>Rounds an offset up to the requested alignment.</summary>
            private static int Align(int offset, int alignment) => (offset + alignment - 1) & ~(alignment - 1);
        }
    }
}
