using System;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace Fenstermass {
    // Shell links form one self-contained category. Keep the vendor's categories
    // opaque, so pinned destinations, document paths and tasks need no decoding.
    internal static class MenuFiles {
        internal static readonly string Cache = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Fenstermass", "Taskleistenmenues");
        internal static string PathFor(ulong group) {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Recent), "CustomDestinations", group.ToString("x") + ".customDestinations-ms");
        }
        internal static string CacheFor(ulong group) { return Path.Combine(Cache, group.ToString("x") + ".entry"); }
        internal static byte[] GetCategory(ulong group) {
            string path = CacheFor(group);
            if (File.Exists(path)) {
                var existing = File.ReadAllBytes(path);
                byte[] name = Encoding.Unicode.GetBytes(MenuLinks.Category);
                if (existing.Length < 64 || existing.Length > 262144 || BitConverter.ToInt32(existing, 0) != 0 ||
                    BitConverter.ToUInt16(existing, 4) != MenuLinks.Category.Length || !Matches(existing,6,name) ||
                    BitConverter.ToInt32(existing,6+name.Length) != 3 || BitConverter.ToUInt32(existing,existing.Length-4) != MenuLinks.Footer)
                    throw new InvalidDataException("Unbekannte Menüregistrierung.");
                return existing;
            }
            Directory.CreateDirectory(Cache);
            byte[] category = MenuLinks.CategoryBytes(group);
            string temporary = Path.Combine(Cache, Guid.NewGuid().ToString("N") + ".tmp");
            try { File.WriteAllBytes(temporary, category); File.Move(temporary, path); }
            finally { File.Delete(temporary); }
            return category;
        }

        static readonly byte[] Recent = { 1,0,0,0, 2,0,0,0, 0xab,0xfb,0xbf,0xba };
        static bool Matches(byte[] source, int offset, byte[] pattern) {
            if (source.Length - offset < pattern.Length) return false;
            for (int i=0; i<pattern.Length; i++) if (source[offset+i] != pattern[i]) return false;
            return true;
        }
        // null means remove the file, the original reference means no change.
        internal static byte[] Edit(byte[] original, byte[] category, bool add) {
            if (original == null) {
                if (!add) return null;
                using (var buffer = new MemoryStream())
                using (var writer = new BinaryWriter(buffer)) {
                    writer.Write(2); writer.Write(2); writer.Write(0);
                    writer.Write(Recent); writer.Write(category);
                    return buffer.ToArray();
                }
            }
            if (original.Length < 12 || BitConverter.ToInt32(original,0) != 2) return original;
            int count = BitConverter.ToInt32(original,4);
            if (count < 0 || count > 10000 || BitConverter.ToInt32(original,8) != 0 ||
                (count == 0 ? original.Length != 12 : original.Length < 20 || BitConverter.ToUInt32(original,original.Length-4) != MenuLinks.Footer))
                return original;
            if (count == 2 && original.Length == 12+Recent.Length+category.Length &&
                Matches(original,12,Recent) && Matches(original,12+Recent.Length,category))
                return add ? original : null;
            bool present = count > 0 && Matches(original,12,category);
            if (present == add) return original;
            int originalOffset = present ? 12 + category.Length : 12;
            using (var buffer = new MemoryStream())
            using (var writer = new BinaryWriter(buffer)) {
                writer.Write(2); writer.Write(present ? count-1 : count+1); writer.Write(0);
                if (add) writer.Write(category);
                writer.Write(original,originalOffset,original.Length-originalOffset);
                return buffer.ToArray();
            }
        }

        [DllImport("ktmw32",CharSet=CharSet.Unicode,SetLastError=true)]
        static extern SafeFileHandle CreateTransaction(IntPtr security, IntPtr uow, uint options, uint isolation, uint flags, uint timeout, string description);
        [DllImport("ktmw32",SetLastError=true)] static extern bool CommitTransaction(SafeFileHandle tx);
        [DllImport("kernel32",CharSet=CharSet.Unicode,SetLastError=true)]
        static extern SafeFileHandle CreateFileTransacted(string path,uint access,uint share,IntPtr security,uint disposition,uint flags,IntPtr template,SafeFileHandle tx,IntPtr miniVersion,IntPtr extended);
        [DllImport("kernel32",CharSet=CharSet.Unicode,SetLastError=true)]
        static extern bool DeleteFileTransacted(string path,SafeFileHandle tx);
        [StructLayout(LayoutKind.Sequential)] struct FileAttributesInfo {
            public uint Attributes; public System.Runtime.InteropServices.ComTypes.FILETIME Created, Accessed, Written;
            public uint Volume, SizeHigh, SizeLow, Links, IndexHigh, IndexLow;
        }
        [DllImport("kernel32",SetLastError=true)]
        static extern bool GetFileInformationByHandle(SafeFileHandle file,out FileAttributesInfo info);

        internal static void Update(ulong group, byte[] category, bool add) {
            string path = PathFor(group);
            if (add) Directory.CreateDirectory(Path.GetDirectoryName(path));
            // TxF keeps the shell's concurrent rebuilds and a process crash from
            // turning a read/modify/write into a lost update or a partial list.
            using (var tx = CreateTransaction(IntPtr.Zero,IntPtr.Zero,0,0,0,5000,"Fenstermaß")) {
                if (tx.IsInvalid) throw new Win32Exception(Marshal.GetLastWin32Error());
                bool remove;
                using (var handle = CreateFileTransacted(path,0xc0000000,1,IntPtr.Zero,add ? 4u : 3u,0x00200000,IntPtr.Zero,tx,IntPtr.Zero,IntPtr.Zero)) {
                    int error = Marshal.GetLastWin32Error();
                    if (handle.IsInvalid) {
                        if (!add && (error == 2 || error == 3)) return;
                        throw new Win32Exception(error);
                    }
                    bool existed = !add || error == 183;
                    FileAttributesInfo attributes;
                    if (!GetFileInformationByHandle(handle,out attributes)) throw new Win32Exception(Marshal.GetLastWin32Error());
                    if ((attributes.Attributes & (uint)FileAttributes.ReparsePoint) != 0 || attributes.Links > 1) return;
                    using (var file = new FileStream(handle,FileAccess.ReadWrite)) {
                        if (file.Length > 16*1024*1024) return;
                        byte[] original = null;
                        if (existed) {
                            using (var reader = new BinaryReader(file,Encoding.UTF8,true))
                                original = reader.ReadBytes(checked((int)file.Length));
                        }
                        byte[] changed = Edit(original,category,add);
                        if (Object.ReferenceEquals(changed,original)) return;
                        remove = changed == null;
                        if (!remove) {
                            file.Position=0; file.Write(changed,0,changed.Length); file.SetLength(changed.Length); file.Flush();
                        }
                    }
                }
                if (remove && !DeleteFileTransacted(path,tx)) throw new Win32Exception(Marshal.GetLastWin32Error());
                if (!CommitTransaction(tx)) throw new Win32Exception(Marshal.GetLastWin32Error());
            }
        }
    }
}
