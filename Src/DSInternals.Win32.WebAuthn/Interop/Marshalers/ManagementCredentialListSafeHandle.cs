using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace DSInternals.Win32.WebAuthn.Interop
{
    /// <summary>Owns a private credential list released by WebAuthNCtapManageFreeDisplayCredentials.</summary>
    internal class ManagementCredentialListSafeHandle : SafeHandleZeroOrMinusOneIsInvalid
    {
        /// <summary>Creates an empty owning list handle for native enumeration output.</summary>
        public ManagementCredentialListSafeHandle() : base(true) { }

        /// <summary>Copies the versioned display records into independent managed credentials.</summary>
        /// <returns>Managed credential records whose identifiers and strings remain valid after disposal.</returns>
        internal IReadOnlyList<DiscoverableCredentialDetails> ToManaged() => this.Read(pointer =>
        {
            // PtrToStructure returns null only for a null pointer, and Read invokes this callback only after
            // rejecting an invalid (zero or -1) handle, so the result here is guaranteed non-null.
            ManagementCredentialDetailsOut[] records = Marshal.PtrToStructure<ManagementCredentialList>(pointer)!.Items;
            var results = new List<DiscoverableCredentialDetails>(records.Length);
            foreach (ManagementCredentialDetailsOut record in records)
            {
                results.Add(new DiscoverableCredentialDetails
                {
                    CredentialId = record.CredentialId ?? [],
                    RelyingPartyId = record.RelyingPartyId,
                    UserName = record.UserName,
                    UserDisplayName = record.DisplayName,
                    IsResidentCredential = record.IsResidentCredential,
                    IsCredentialProtectionOptional = record.IsCredentialProtectionOptional,
                    LargeBlobKey = record.LargeBlobKey,
                    // The display builder leaves the algorithm at its default value when it could not be decoded.
                    CoseAlgorithm = record.CoseAlgorithm != 0 ? record.CoseAlgorithm : null,
                    CoseAlgorithmName = record.CoseAlgorithmName,
                    UserId = record.UserId
                });
            }
            return results;
        });

        /// <summary>Releases the credential list and its interior records.</summary>
        /// <returns>True after freeing the credential list.</returns>
        protected override bool ReleaseHandle()
        {
            NativeMethods.CtapManageFreeDisplayCredentials(handle);
            return true;
        }
    }
}
