using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Fenstermass {
    internal sealed class Target {
        internal IntPtr Handle;
        internal uint ProcessId;
        public string Title { get; set; }
        public string App { get; set; }
        public ImageSource Icon { get; set; }
        public override string ToString() { return App + " – " + Title; }

        [DllImport("user32", CharSet=CharSet.Unicode)]
        static extern IntPtr SendMessageTimeout(IntPtr hwnd, uint message, IntPtr param, IntPtr dpi, uint flags, uint timeout, out IntPtr result);
        [DllImport("user32", EntryPoint="GetClassLongPtrW")]
        static extern IntPtr GetClassLongPtr(IntPtr hwnd, int index);

        static ImageSource FromHandle(IntPtr handle) {
            var image = Imaging.CreateBitmapSourceFromHIcon(handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            image.Freeze();
            return image;
        }

        internal static Target Read(IntPtr handle, uint pid, string title) {
            var target = new Target { Handle = handle, ProcessId = pid, Title = title, App = title };
            string path = null;
            try {
                using (var process = Process.GetProcessById((int)pid)) {
                    target.App = process.ProcessName;
                    path = process.MainModule.FileName;
                }
                string description = FileVersionInfo.GetVersionInfo(path).FileDescription;
                if (!String.IsNullOrWhiteSpace(description)) target.App = description;
            } catch (Win32Exception) { } catch (InvalidOperationException) { } catch (ArgumentException) { } catch (IOException) { }
            try {
                IntPtr icon;
                SendMessageTimeout(handle, 0x7F, new IntPtr(1), IntPtr.Zero, 2, 45, out icon);
                if (icon == IntPtr.Zero) icon = GetClassLongPtr(handle, -14);
                if (icon != IntPtr.Zero) target.Icon = FromHandle(icon);
                else if (path != null) {
                    using (var fileIcon = System.Drawing.Icon.ExtractAssociatedIcon(path)) {
                        if (fileIcon != null) target.Icon = FromHandle(fileIcon.Handle);
                    }
                }
            } catch (Win32Exception) { } catch (ArgumentException) { } catch (IOException) { } catch (COMException) { }
            if (target.Icon == null)
                target.Icon = FromHandle(SystemIcons.Application.Handle);
            return target;
        }
    }
}
