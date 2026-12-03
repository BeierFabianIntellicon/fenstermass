using System;
using System.Diagnostics;
using System.Threading;
using System.Windows;

namespace Fenstermass {
    internal static class Program {
        [STAThread] static void Main() {
            bool first;
            using (var instance = new Mutex(true, @"Local\Fenstermass.Desktop.2", out first)) {
                if (!first) {
                    using (var current = Process.GetCurrentProcess()) {
                        foreach (var other in Process.GetProcessesByName(current.ProcessName)) {
                            using (other) {
                                if (other.Id == current.Id || other.SessionId != current.SessionId) continue;
                                IntPtr hwnd = other.MainWindowHandle;
                                if (hwnd == IntPtr.Zero) continue;
                                if (Windows.IsIconic(hwnd)) Windows.ShowWindowAsync(hwnd, 9);
                                Windows.SetForegroundWindow(hwnd);
                                break;
                            }
                        }
                    }
                    return;
                }
                var app = new Application();
                try { app.Run(new MainWindow(Windows.List()).View); }
                catch (Exception e) { MessageBox.Show(e.Message, "Fenstermaß", MessageBoxButton.OK, MessageBoxImage.Error); }
            }
        }
    }
}
