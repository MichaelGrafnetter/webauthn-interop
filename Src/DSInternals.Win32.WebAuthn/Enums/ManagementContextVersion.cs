namespace DSInternals.Win32.WebAuthn
{
    /// <summary>Private management context layout version reported by WebAuthNCtapManageSelect.</summary>
    /// <remarks>
    /// This is a private Windows context version, independent of the documented WebAuthn API versions. Version 1
    /// carries the authenticator identity and status; version 2 (current) appends the configuration-policy and
    /// storage-limit tail.
    /// </remarks>
    public enum ManagementContextVersion : uint
    {
        /// <summary>Authenticator identity and status only.</summary>
        Version1 = 1,

        /// <summary>Adds the configuration policy and storage limit tail.</summary>
        Version2 = 2,

        /// <summary>The newest layout understood by this library.</summary>
        Current = Version2
    }
}
