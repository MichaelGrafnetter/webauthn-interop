using System;
using System.Collections.Generic;
using System.Linq;
using HidSharp;

namespace DSInternals.Win32.WebAuthn.Hid
{
    /// <summary>
    /// Enumerates connected USB FIDO2 (CTAPHID) authenticators and reads their identity from HID descriptors.
    /// </summary>
    /// <remarks>
    /// Built on HidSharp. FIDO2 authenticators are identified by the FIDO HID usage page (0xF1D0) and CTAPHID usage
    /// (0x01). Identity (product, manufacturer, serial) comes from the USB string descriptors via touchless queries;
    /// no CTAP operation is performed and no vendor-specific serial command is sent. A descriptor a device does not
    /// publish is reported as null; notably, some models (such as YubiKeys) suppress the USB serial descriptor.
    /// </remarks>
    public static class HidFido2Enumerator
    {
        /// <summary>The combined FIDO HID usage: usage page 0xF1D0, usage 0x01.</summary>
        private const uint FidoUsage = 0xF1D00001;

        /// <summary>Enumerates the connected USB FIDO2 authenticators.</summary>
        /// <returns>One entry per FIDO2 HID interface found; empty when none are connected.</returns>
        public static IReadOnlyList<HidFido2Device> Enumerate()
        {
            var devices = new List<HidFido2Device>();
            foreach (HidDevice device in DeviceList.Local.GetHidDevices())
            {
                if (IsFidoCollection(device))
                {
                    devices.Add(ToManaged(device));
                }
            }
            return devices;
        }

        /// <summary>Reads the identity of the HID device at the given interface path.</summary>
        /// <param name="devicePath">A HID device interface path, such as a management session's device path.</param>
        /// <returns>The device identity, or null when no HID device has that path.</returns>
        public static HidFido2Device? GetDevice(string devicePath)
        {
            HidDevice? device = DeviceList.Local.GetHidDevices()
                .FirstOrDefault(candidate => string.Equals(candidate.DevicePath, devicePath, StringComparison.OrdinalIgnoreCase));
            return device is null ? null : ToManaged(device);
        }

        /// <summary>Returns whether the device's top-level collection is the FIDO CTAPHID usage.</summary>
        private static bool IsFidoCollection(HidDevice device)
        {
            try
            {
                return device.GetReportDescriptor().DeviceItems
                    .Any(item => item.Usages.GetAllValues().Contains(FidoUsage));
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>Projects a HidSharp device into the managed identity record.</summary>
        private static HidFido2Device ToManaged(HidDevice device) => new()
        {
            DevicePath = device.DevicePath,
            VendorId = (ushort)device.VendorID,
            ProductId = (ushort)device.ProductID,
            ProductName = ReadDescriptor(device.GetProductName),
            Manufacturer = ReadDescriptor(device.GetManufacturer),
            SerialNumber = ReadDescriptor(device.GetSerialNumber)
        };

        /// <summary>Reads a USB string descriptor, mapping missing or empty values and failures to null.</summary>
        private static string? ReadDescriptor(Func<string> getter)
        {
            try
            {
                string value = getter();
                return string.IsNullOrEmpty(value) ? null : value;
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}
