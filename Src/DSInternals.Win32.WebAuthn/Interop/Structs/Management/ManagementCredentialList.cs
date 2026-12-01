using System;
using System.Runtime.InteropServices;

namespace DSInternals.Win32.WebAuthn.Interop
{
    /// <summary>Contains the count and pointer array of a private display-credential list.</summary>
    /// <remarks>A Windows allocation layout, not the CTAP2 credential enumeration response map.</remarks>
    [StructLayout(LayoutKind.Sequential)]
    internal sealed class ManagementCredentialList
    {
        /// <summary>Number of record pointers, not inline records.</summary>
        private uint _count;

        /// <summary>Pointer array; every record belongs to the outer list allocation.</summary>
        private IntPtr _records;

        /// <summary>This class is instantiated only by marshaling.</summary>
        private ManagementCredentialList() { }

        /// <summary>Marshals the versioned display records into the newest layout, validating the native bounds.</summary>
        /// <returns>The display records, or an empty array when the list is empty.</returns>
        public ManagementCredentialDetailsOut[] Items
        {
            get
            {
                int count = checked((int)_count);
                if (count == 0)
                {
                    return [];
                }
                if (_records == IntPtr.Zero)
                {
                    throw new InvalidOperationException("The management API returned an invalid credential array.");
                }

                var managedArray = new ManagementCredentialDetailsOut[count];
                for (int i = 0; i < count; i++)
                {
                    IntPtr recordPointer = Marshal.ReadIntPtr(_records, checked(i * IntPtr.Size));
                    if (recordPointer == IntPtr.Zero)
                    {
                        throw new InvalidOperationException("The management API returned a null credential record.");
                    }

                    // The record begins with a DWORD version. Marshal has no ReadUInt32, so read the 32 bits and
                    // reinterpret them as the unsigned version the native layout uses.
                    uint rawVersion = unchecked((uint)Marshal.ReadInt32(recordPointer));
                    int sourceStructSize = (ManagementCredentialVersion)rawVersion switch
                    {
                        ManagementCredentialVersion.Version1 or ManagementCredentialVersion.Version2 => Marshal.SizeOf<ManagementCredentialV1>(),
                        ManagementCredentialVersion.Version3 => Marshal.SizeOf<ManagementCredentialV3>(),
                        ManagementCredentialVersion.Version4 => Marshal.SizeOf<ManagementCredentialDetailsOut>(),
                        _ => throw new NotSupportedException($"Private display credential version {rawVersion} is unsupported.")
                    };

                    // Records are incremental, so an older (smaller) record is zero-extended into the newest layout.
                    managedArray[i] = VersionedStructMarshaler.PtrToStructure<ManagementCredentialDetailsOut>(recordPointer, sourceStructSize)!;
                }

                return managedArray;
            }
        }
    }
}
