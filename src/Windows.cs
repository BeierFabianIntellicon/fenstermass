using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace Fenstermass {
    internal static class Windows {
        [StructLayout(LayoutKind.Sequential)] internal struct Rect {
            public int Left, Top, Right, Bottom;
            public int Width { get { return Right - Left; } }
            public int Height { get { return Bottom - Top; } }
        }
        [StructLayout(LayoutKind.Sequential)] struct MonitorInfo { public int Size; public Rect Monitor, Work; public uint Flags; }
        internal delegate bool EnumProc(IntPtr h, IntPtr p);
        [DllImport("user32")] internal static extern bool EnumWindows(EnumProc cb, IntPtr arg);
        [DllImport("user32")] internal static extern bool IsWindowVisible(IntPtr hwnd);
        [DllImport("user32")] internal static extern bool IsWindow(IntPtr hwnd);
        [DllImport("user32")] internal static extern bool IsIconic(IntPtr hwnd);
        [DllImport("user32")] internal static extern bool IsZoomed(IntPtr hwnd);
        [DllImport("user32", CharSet=CharSet.Unicode)] internal static extern int GetWindowText(IntPtr hwnd,StringBuilder s,int n);

        [DllImport("user32",EntryPoint="GetWindowLongW")] static extern int GetWindowLong(IntPtr hwnd,int index);
        [DllImport("user32")] static extern IntPtr GetWindow(IntPtr hwnd,uint cmd);
        [DllImport("user32")] internal static extern uint GetWindowThreadProcessId(IntPtr hwnd,out uint pid);
        [DllImport("user32")] internal static extern bool GetWindowRect(IntPtr hwnd,out Rect rect);
        [DllImport("dwmapi",EntryPoint="DwmGetWindowAttribute")] static extern int DwmRect(IntPtr hwnd,int attribute,out Rect rect,int size);
        [DllImport("dwmapi",EntryPoint="DwmGetWindowAttribute")] static extern int DwmInt(IntPtr hwnd,int attribute,out int value,int size);
        [DllImport("user32")] static extern IntPtr MonitorFromWindow(IntPtr hwnd,uint flags);
        [DllImport("user32",CharSet=CharSet.Unicode)] static extern bool GetMonitorInfo(IntPtr monitor,ref MonitorInfo info);
        [DllImport("user32")] internal static extern bool ShowWindowAsync(IntPtr hwnd,int cmd);
        [DllImport("user32",SetLastError=true)] static extern bool SetWindowPos(IntPtr hwnd,IntPtr after,int x,int y,int width,int height,uint flags);
        [DllImport("user32")] internal static extern bool SetForegroundWindow(IntPtr hwnd);

        internal static List<Target> List() {
            var windows = new List<Target>();
            EachTarget(delegate(IntPtr window, uint pid, string title) { windows.Add(Target.Read(window, pid, title)); });
            return windows;
        }
        internal static void EachTarget(Action<IntPtr,uint,string> visit) {
            uint ownProcess;
            using (var self = System.Diagnostics.Process.GetCurrentProcess()) ownProcess = (uint)self.Id;
            EnumWindows(delegate(IntPtr handle, IntPtr unused) {
                if (!IsWindowVisible(handle)) return true;
                uint pid;
                GetWindowThreadProcessId(handle, out pid);
                if (pid == ownProcess) return true;
                int style = GetWindowLong(handle, -16);
                int extendedStyle = GetWindowLong(handle, -20);
                if ((style & 0x40000) == 0 || (extendedStyle & 0x80) != 0) return true;
                if (GetWindow(handle, 4) != IntPtr.Zero && (extendedStyle & 0x40000) == 0) return true;
                int cloaked;
                if (DwmInt(handle, 14, out cloaked, 4) == 0 && cloaked != 0) return true;
                var title = new StringBuilder(1024);
                if (GetWindowText(handle, title, title.Capacity) != 0)
                    visit(handle, pid, title.ToString());
                return true;
            }, IntPtr.Zero);
        }
        internal static Rect Frame(IntPtr h) {
            Rect r;
            if (DwmRect(h,9,out r,16)==0 && r.Width>0 && r.Height>0) return r;
            if (!GetWindowRect(h,out r)) throw new InvalidOperationException("Das Fenster wurde geschlossen.");
            return r;
        }
        static void Validate(Target target) {
            uint pid; GetWindowThreadProcessId(target.Handle,out pid);
            if (pid!=target.ProcessId || !IsWindow(target.Handle)) throw new InvalidOperationException("Das ausgewählte Fenster wurde geschlossen.");
        }
        internal static void Resize(Target target,int width,int height) {
            if (width<1 || height<1 || width>32767 || height>32767) throw new ArgumentOutOfRangeException("Fenstermaß");
            Validate(target);
            IntPtr h=target.Handle;
            if ((GetWindowLong(h,-16) & 0x40000)==0)
                throw new InvalidOperationException("Dieses Fenster hat eine feste Größe oder befindet sich im Vollbildmodus.");
            var monitor=new MonitorInfo { Size=Marshal.SizeOf(typeof(MonitorInfo)) };
            if (!GetMonitorInfo(MonitorFromWindow(h,2),ref monitor)) throw new InvalidOperationException("Der Monitor ist nicht verfügbar.");
            if (IsIconic(h) || IsZoomed(h)) {
                ShowWindowAsync(h,9);
                for(int i=0;i<32 && (IsIconic(h)||IsZoomed(h));i++) Thread.Sleep(25);
                if(IsIconic(h)||IsZoomed(h)) throw new InvalidOperationException("Windows konnte das Fenster nicht wiederherstellen.");
                Thread.Sleep(150);
            }
            Rect actual=Frame(h);
            int x=Math.Max(monitor.Work.Left,Math.Min(actual.Left,monitor.Work.Right-width));
            int y=Math.Max(monitor.Work.Top,Math.Min(actual.Top,monitor.Work.Bottom-height));
            for(int attempt=0;attempt<3;attempt++) {
                Validate(target);
                Rect outer; if (!GetWindowRect(h,out outer)) break;
                actual=Frame(h);
                if (!SetWindowPos(h,IntPtr.Zero,x+outer.Left-actual.Left,y+outer.Top-actual.Top,
                    width+outer.Width-actual.Width,height+outer.Height-actual.Height,0x4014))
                    throw new Win32Exception(Marshal.GetLastWin32Error());
                for(int tick=0;tick<6;tick++) {
                    Thread.Sleep(40); actual=Frame(h);
                    if(actual.Width==width && actual.Height==height) { SetForegroundWindow(h); return; }
                }
            }
            throw new InvalidOperationException(String.Format("Die Anwendung hat {0} × {1} Pixel zugelassen. Gewünscht waren {2} × {3}.",actual.Width,actual.Height,width,height));
        }
    }
}
