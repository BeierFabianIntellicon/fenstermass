using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;

namespace Fenstermass {
    internal sealed class MenuService : IDisposable {
        readonly ManualResetEvent stopping = new ManualResetEvent(false);
        readonly Thread worker;
        readonly Dictionary<ulong, DateTime> checkedAt = new Dictionary<ulong, DateTime>();

        internal MenuService() {
            worker = new Thread(Run) { IsBackground = true, Name = "Fenstermaß Taskleistenmenüs" };
            worker.SetApartmentState(ApartmentState.STA);
            worker.Start();
        }
        static bool Recoverable(Exception e) {
            return e is IOException || e is UnauthorizedAccessException || e is COMException ||
                e is Win32Exception || e is InvalidDataException || e is NotSupportedException;
        }
        static IEnumerable<ulong> Recorded() {
            if (!Directory.Exists(MenuFiles.Cache)) yield break;
            foreach (string file in Directory.GetFiles(MenuFiles.Cache,"*.entry")) {
                string key = Path.GetFileNameWithoutExtension(file);
                ulong group;
                if (UInt64.TryParse(key,NumberStyles.AllowHexSpecifier,CultureInfo.InvariantCulture,out group) &&
                    key == group.ToString("x")) yield return group;
            }
        }
        static void Remove(ulong group) {
            MenuFiles.Update(group,MenuFiles.GetCategory(group),false);
            File.Delete(MenuFiles.CacheFor(group));
        }
        static bool CleanOnce() {
            bool success = true;
            foreach (ulong group in Recorded()) {
                try { Remove(group); }
                catch (Exception e) { if (!Recoverable(e)) throw; Trace.WriteLine(e.Message); success = false; }
            }
            return success;
        }
        internal static bool Clean() {
            for (int attempt=0; attempt<4; attempt++) {
                if (CleanOnce()) return true;
                Thread.Sleep(250);
            }
            return CleanOnce();
        }
        void Sync(AppGroups resolver, HashSet<ulong> known) {
            var visible = resolver.Visible();
            foreach (ulong group in known.Except(visible).ToArray()) {
                try { Remove(group); known.Remove(group); checkedAt.Remove(group); }
                catch (Exception e) { if (!Recoverable(e)) throw; Trace.WriteLine(e.Message); }
            }
            foreach (ulong group in visible) {
                if (stopping.WaitOne(0)) break;
                try {
                    string path = MenuFiles.PathFor(group);
                    DateTime stamp = File.GetLastWriteTimeUtc(path);
                    DateTime previous;
                    if (checkedAt.TryGetValue(group,out previous) && previous == stamp) continue;
                    byte[] category = MenuFiles.GetCategory(group);
                    known.Add(group);
                    MenuFiles.Update(group,category,true);
                    checkedAt[group] = stamp;
                } catch (Exception e) { if (!Recoverable(e)) throw; Trace.WriteLine(e.Message); }
            }
        }
        void Run() {
            try {
                var known = new HashSet<ulong>(Recorded());
                using (var resolver = new AppGroups()) {
                    do { Sync(resolver,known); } while (!stopping.WaitOne(2000));
                }
            } catch (Exception e) { Trace.WriteLine(e); }
            finally {
                try { Clean(); } catch (Exception e) { Trace.WriteLine(e); }
            }
        }
        public void Dispose() { stopping.Set(); worker.Join(); stopping.Dispose(); }
    }
}
