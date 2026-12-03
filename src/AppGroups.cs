using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace Fenstermass {
    // Explorer's window resolver also handles Chrome profiles and packaged apps.
    [ComImport, Guid("DE25675A-72DE-44B4-9373-05170450C140"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IWindowAppResolver {
        [PreserveSig] int GetAppIDForShortcut(IntPtr shortcut, out IntPtr id);
        [PreserveSig] int GetAppIDForShortcutObject(IntPtr shortcut, IntPtr item, out IntPtr id);
        [PreserveSig] int GetAppIDForWindow(IntPtr window, out IntPtr id, IntPtr shortcut, IntPtr preventPinning, IntPtr explicitId);
    }

    internal sealed class AppGroups : IDisposable {
        readonly IWindowAppResolver resolver = (IWindowAppResolver)Activator.CreateInstance(
            Type.GetTypeFromCLSID(new Guid("660B90C8-73A9-4B58-8CAE-355B7F55341B")));

        internal ulong? ForWindow(IntPtr window) {
            IntPtr raw;
            int hr = resolver.GetAppIDForWindow(window, out raw, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
            if (raw == IntPtr.Zero) return null;
            try {
                string id = Marshal.PtrToStringUni(raw);
                if (hr < 0 || String.IsNullOrEmpty(id)) return null;
                ulong hash = UInt64.MaxValue;
                foreach (byte value in Encoding.Unicode.GetBytes(id.ToUpperInvariant())) {
                    hash ^= value;
                    for (int bit = 0; bit < 8; bit++)
                        hash = (hash >> 1) ^ ((hash & 1) == 1 ? 0x92C64265D32139A4UL : 0);
                }
                return hash;
            } finally { Marshal.FreeCoTaskMem(raw); }
        }

        internal HashSet<ulong> Visible() {
            var groups = new HashSet<ulong>();
            Windows.EachTarget(delegate(IntPtr window, uint pid, string title) {
                ulong? key = ForWindow(window);
                if (key.HasValue) groups.Add(key.Value);
            });
            return groups;
        }

        public void Dispose() { Marshal.ReleaseComObject(resolver); }
    }
}
