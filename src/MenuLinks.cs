using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;

namespace Fenstermass {
    internal static class MenuLinks {
        internal const string Category = "Fenstergröße";
        internal const uint Footer = 0xbabffbab;
        [ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IShellLink {
            void GetPath(IntPtr p, int n, IntPtr data, uint flags);
            void GetIDList(out IntPtr p); void SetIDList(IntPtr p);
            void GetDescription(IntPtr p, int n); void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string s);
            void GetWorkingDirectory(IntPtr p, int n); void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string s);
            void GetArguments(IntPtr p, int n); void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string s);
            void GetHotkey(out short key); void SetHotkey(short key);
            void GetShowCmd(out int show); void SetShowCmd(int show);
            void GetIconLocation(IntPtr p, int n, out int index); void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string s, int index);
            void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string s, uint reserved);
            void Resolve(IntPtr window, uint flags); void SetPath([MarshalAs(UnmanagedType.LPWStr)] string s);
        }
        [StructLayout(LayoutKind.Sequential)] struct PropertyKey { public Guid Format; public uint Id; }
        [StructLayout(LayoutKind.Explicit, Size=24)] struct PropVariant {
            [FieldOffset(0)] public ushort Type; [FieldOffset(8)] public IntPtr Text;
        }
        [ComImport, Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IPropertyStore {
            void GetCount(out int n); void GetAt(int i, out PropertyKey key);
            void GetValue(ref PropertyKey key, out PropVariant value);
            void SetValue(ref PropertyKey key, ref PropVariant value); void Commit();
        }
        [ComImport, Guid("00000109-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IPersistStream { }
        [DllImport("ole32", PreserveSig=false)] static extern void CreateStreamOnHGlobal(IntPtr memory, bool free, out IStream stream);
        [DllImport("ole32", PreserveSig=false)] static extern void OleSaveToStream(IPersistStream obj, IStream stream);

        static byte[] Link(ulong group, string action, string title) {
            string exe = Assembly.GetExecutingAssembly().Location;
            object shell = Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("00021401-0000-0000-C000-000000000046")));
            IStream stream = null;
            try {
                var link = (IShellLink)shell;
                link.SetPath(exe);
                link.SetArguments("--taskbar " + group.ToString("x") + " " + action);
                link.SetIconLocation(exe, 0);
                link.SetDescription(title);
                var key = new PropertyKey { Format = new Guid("f29f85e0-4ff9-1068-ab91-08002b27b3d9"), Id = 2 };
                var value = new PropVariant { Type = 31, Text = Marshal.StringToCoTaskMemUni(title) };
                try {
                    var store = (IPropertyStore)shell;
                    store.SetValue(ref key, ref value); store.Commit();
                } finally { Marshal.FreeCoTaskMem(value.Text); }
                CreateStreamOnHGlobal(IntPtr.Zero, true, out stream);
                OleSaveToStream((IPersistStream)shell, stream);
                System.Runtime.InteropServices.ComTypes.STATSTG info;
                stream.Stat(out info, 1);
                var bytes = new byte[checked((int)info.cbSize)];
                stream.Seek(0, 0, IntPtr.Zero); stream.Read(bytes, bytes.Length, IntPtr.Zero);
                return bytes;
            } finally {
                if (stream != null) Marshal.ReleaseComObject(stream);
                Marshal.ReleaseComObject(shell);
            }
        }
        internal static byte[] CategoryBytes(ulong group) {
            using (var memory = new MemoryStream())
            using (var writer = new BinaryWriter(memory)) {
                writer.Write(0); writer.Write((ushort)Category.Length);
                writer.Write(Encoding.Unicode.GetBytes(Category)); writer.Write(3);
                writer.Write(Link(group, "1080p", "1080p  ·  1920 × 1080"));
                writer.Write(Link(group, "720p", "720p  ·  1280 × 720"));
                writer.Write(Link(group, "custom", "Eigene Größe …"));
                writer.Write(Footer);
                return memory.ToArray();
            }
        }
    }
}
