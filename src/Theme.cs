using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace Fenstermass {
    internal static class Theme {
        [DllImport("dwmapi")]
        static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
        static readonly string[] Names = { "Canvas", "SidebarBrush", "Surface", "Ink", "Muted", "Line", "Hover", "Selected", "Focus", "Track", "Accent", "OnAccent", "Stage", "StageLine", "Dot", "MiniBody", "MiniTop", "MiniEdge", "MiniInk", "Error" };
        static readonly string[] Light = { "#FBFBFD","#F2F3F7","#FFFFFF","#1E2029","#585D6D","#CFD1DC","#E9EAF1","#E1E3F8","#5254AC","#EBECF2","#504BA5","#FFFFFF","#F0F1FB","#D8DBED","#BCC1DD","#F4F4FF","#D1D4F4","#7478B1","#3D4179","#9C2F35" };
        static readonly string[] Dark = { "#25262C","#1E2026","#32343C","#F1F1F6","#B6B8C6","#4A4D58","#343641","#363747","#ADB0FF","#202127","#BABBFF","#1D1D42","#292A39","#414359","#545670","#37394E","#4B4D6B","#9296D0","#E6E6FF","#FFA7A8" };

        internal static BitmapImage LoadImage() {
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("AppIcon.png")) {
                var img = new BitmapImage();
                img.BeginInit(); img.CacheOption = BitmapCacheOption.OnLoad; img.StreamSource = stream; img.EndInit();
                img.Freeze();
                return img;
            }
        }

        internal static void Apply(Window window) {
            bool dark = Object.Equals(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1), 0);
            ApplyPalette(window, dark, SystemParameters.HighContrast);
        }
        internal static void ApplyPalette(Window window, bool dark, bool highContrast) {
            var colors = dark ? Dark : Light;
            for (int i = 0; i < Names.Length; i++) {
                var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(colors[i]));
                brush.Freeze();
                window.Resources[Names[i]] = brush;
            }
            if (highContrast) {
                foreach (string key in new[] {"Canvas","SidebarBrush","Surface","Track","Stage","MiniBody","Hover"})
                    window.Resources[key] = SystemColors.WindowBrush;
                foreach (string key in new[] {"Ink","Muted","MiniInk","Line","StageLine","MiniEdge","Focus","Error"})
                    window.Resources[key] = SystemColors.WindowTextBrush;
                window.Resources["Selected"] = SystemColors.WindowBrush;
                window.Resources["Accent"] = SystemColors.HighlightBrush;
                window.Resources["OnAccent"] = SystemColors.HighlightTextBrush;
                window.Resources["Dot"] = Brushes.Transparent;
                window.Resources["MiniTop"] = SystemColors.ControlBrush;
            }
            IntPtr hwnd = new WindowInteropHelper(window).Handle;
            int enabled = dark && !highContrast ? 1 : 0;
            if (hwnd != IntPtr.Zero) DwmSetWindowAttribute(hwnd, 20, ref enabled, sizeof(int));
        }
    }
}
