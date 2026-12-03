using System;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Interop;
using Forms = System.Windows.Forms;

namespace Fenstermass {
    internal static class Program {
        const string Channel = "Fenstermass.Desktop.Commands.2.1";
        const int Show = 0, Exit = 4;
        static readonly IntPtr MessageParent = new IntPtr(-3);
        static readonly uint Command = RegisterWindowMessage(Channel);
        [DllImport("user32",CharSet=CharSet.Unicode)] static extern uint RegisterWindowMessage(string name);
        [DllImport("user32",CharSet=CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string cls,string title);
        [DllImport("user32")] static extern bool PostMessage(IntPtr window,uint message,IntPtr action,IntPtr group);
        [DllImport("user32")] static extern bool AllowSetForegroundWindow(uint pid);

        static bool Send(int action,ulong group) {
            for (int attempt=0; attempt<80; attempt++) {
                IntPtr window = FindWindowEx(MessageParent,IntPtr.Zero,null,Channel);
                if (window != IntPtr.Zero) {
                    uint pid; Windows.GetWindowThreadProcessId(window,out pid);
                    AllowSetForegroundWindow(pid);
                    if (!PostMessage(window,Command,new IntPtr(action),new IntPtr(unchecked((long)group)))) return false;
                    if (action == Exit) {
                        try { using (var running = Process.GetProcessById((int)pid)) return running.WaitForExit(15000); }
                        catch (ArgumentException) { }
                    }
                    return true;
                }
                Thread.Sleep(50);
            }
            return false;
        }

        [STAThread] static int Main(string[] args) {
            ulong group = 0;
            int action = Show;
            if (args.Length == 1 && args[0] == "--exit") action = Exit;
            else if (args.Length == 3 && args[0] == "--taskbar" &&
                UInt64.TryParse(args[1],NumberStyles.AllowHexSpecifier,CultureInfo.InvariantCulture,out group)) {
                switch (args[2]) {
                    case "1080p": action = 1; break;
                    case "720p": action = 2; break;
                    case "custom": action = 3; break;
                    default: return 2;
                }
            } else if (args.Length != 0) return 2;
            bool first;
            using (var instance = new Mutex(true,@"Local\Fenstermass.Desktop.2",out first)) {
                if (!first) {
                    if (!Send(action,group)) return 1;
                    if (action == Exit && !MenuService.Clean()) return 1;
                    return 0;
                }
                if (action == Exit) return MenuService.Clean() ? 0 : 1;
                try { return Run(action,group); }
                catch (Exception e) { MessageBox.Show(e.Message,"Fenstermaß",MessageBoxButton.OK,MessageBoxImage.Error); return 1; }
            }
        }
        static int Run(int initialAction,ulong initialGroup) {
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            var main = new MainWindow(Windows.List());
            app.MainWindow = main.View;
            bool quitting = false;
            Action quit = delegate { quitting = true; app.Shutdown(); };
            main.View.Closing += delegate(object sender,System.ComponentModel.CancelEventArgs e) {
                if (!quitting) { e.Cancel = true; main.View.Hide(); }
            };
            app.SessionEnding += delegate { quitting = true; };
            Action<int,ulong> dispatch = delegate(int action,ulong group) {
                if (action == Exit) quit();
                else if (action == Show) main.Open();
                else if (action >= 1 && action <= 3) main.FromTaskbar(group,action);
            };
            var parameters = new HwndSourceParameters(Channel) { ParentWindow = MessageParent, WindowStyle = 0 };
            using (var receiver = new HwndSource(parameters))
            using (var icon = Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location))
            using (var menu = new Forms.ContextMenuStrip())
            using (var tray = new Forms.NotifyIcon { Icon=icon, Text="Fenstermaß", ContextMenuStrip=menu })
            using (var menus = new MenuService()) {
                receiver.AddHook(delegate(IntPtr window,int msg,IntPtr wp,IntPtr lp,ref bool handled) {
                    if ((uint)msg == Command) {
                        handled = true;
                        app.Dispatcher.BeginInvoke(new Action(delegate { dispatch((int)wp,unchecked((ulong)lp.ToInt64())); }));
                    }
                    return IntPtr.Zero;
                });
                menu.Items.Add("Fenstermaß öffnen",null,delegate { main.Open(); });
                menu.Items.Add(new Forms.ToolStripSeparator());
                menu.Items.Add("Beenden",null,delegate { quit(); });
                tray.MouseClick += delegate(object sender,Forms.MouseEventArgs e) { if (e.Button == Forms.MouseButtons.Left) main.Open(); };
                tray.Visible = true;
                app.Startup += delegate { dispatch(initialAction,initialGroup); };
                return app.Run();
            }
        }
    }
}
