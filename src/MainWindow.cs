using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using Microsoft.Win32;

namespace Fenstermass {
    internal sealed class MainWindow {
        internal readonly Window View;
        readonly ListBox targets;
        readonly TextBox search, widthBox, heightBox;
        readonly TextBlock status, previewLabel;
        readonly RadioButton full, hd, custom;
        readonly Button apply;
        readonly Grid stage;
        readonly Border preview;
        readonly Grid ruler;
        readonly TextBlock ratio;
        List<Target> windows;
        ulong? taskbarGroup;
        bool settingPreset, busy;
        int customWidth = 1440, customHeight = 900;

        internal MainWindow(List<Target> initialWindows) {
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("MainWindow.xaml"))
                View = (Window)XamlReader.Load(stream);
            View.Icon = Theme.LoadImage();
            Theme.Apply(View);
            View.SourceInitialized += delegate { Theme.Apply(View); };
            View.Width = Math.Min(View.Width, SystemParameters.WorkArea.Width);
            View.Height = Math.Min(View.Height, SystemParameters.WorkArea.Height);
            targets = Find<ListBox>("Targets");
            search = Find<TextBox>("Search");
            widthBox = Find<TextBox>("WidthInput");
            heightBox = Find<TextBox>("HeightInput");
            status = Find<TextBlock>("Status");
            previewLabel = Find<TextBlock>("MiniLabel");
            full = Find<RadioButton>("FullHD");
            hd = Find<RadioButton>("HD");
            custom = Find<RadioButton>("Custom");
            apply = Find<Button>("Apply");
            stage = Find<Grid>("StageGrid");
            preview = Find<Border>("MiniWindow");
            ruler = Find<Grid>("Ruler");
            ratio = Find<TextBlock>("Ratio");
            windows = initialWindows;

            targets.SelectionChanged += delegate { UpdateStatus(); };
            search.TextChanged += delegate { Filter(false); };
            Find<Button>("Refresh").Click += delegate { Refresh(); };
            custom.Checked += delegate {
                if (settingPreset) return;
                SetFields(customWidth, customHeight);
                widthBox.Focus(); widthBox.SelectAll();
            };
            full.Checked += delegate { SetFields(1920, 1080); };
            hd.Checked += delegate { SetFields(1280, 720); };
            widthBox.TextChanged += OnEdit;
            heightBox.TextChanged += OnEdit;
            stage.SizeChanged += delegate { DrawPreview(); };
            View.SizeChanged += delegate { AdaptLayout(); };
            View.PreviewKeyDown += OnKeyDown;
            apply.Click += delegate { ApplySize(); };
            SystemEvents.UserPreferenceChanged += OnPreferenceChanged;
            View.Closed += delegate { SystemEvents.UserPreferenceChanged -= OnPreferenceChanged; };
            Filter(true);
            full.IsChecked = true;
        }

        T Find<T>(string name) where T : class { return (T)View.FindName(name); }

        void OnPreferenceChanged(object sender, UserPreferenceChangedEventArgs e) {
            View.Dispatcher.BeginInvoke(new Action(delegate { Theme.Apply(View); }));
        }
        void AdaptLayout() {
            Grid layout = Find<Grid>("Layout");
            var sidebar = Find<Border>("Sidebar");
            var editor = Find<ScrollViewer>("Editor");
            bool narrow = View.ActualWidth < 665;
            layout.ColumnDefinitions[0].Width = narrow ? new GridLength(1, GridUnitType.Star) : new GridLength(276);
            layout.ColumnDefinitions[1].Width = narrow ? new GridLength(0) : new GridLength(1, GridUnitType.Star);
            layout.RowDefinitions[0].Height = narrow ? new GridLength(170) : new GridLength(1, GridUnitType.Star);
            layout.RowDefinitions[1].Height = narrow ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
            Grid.SetRow(editor, narrow ? 1 : 0);
            Grid.SetColumn(editor, narrow ? 0 : 1);
            sidebar.BorderThickness = narrow ? new Thickness(0,0,0,1) : new Thickness(0,0,1,0);
        }
        void OnKeyDown(object sender, KeyEventArgs e) {
            if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control) {
                search.Focus(); search.SelectAll(); e.Handled = true;
            } else if (e.Key == Key.F5 && !busy) {
                Refresh(); e.Handled = true;
            } else if (e.Key == Key.Escape && !busy) {
                if (search.IsKeyboardFocused && search.Text.Length != 0) search.Clear();
                else View.Close();
                e.Handled = true;
            }
        }
        void Refresh() {
            if (busy) return;
            windows = ListGroup(taskbarGroup);
            Filter(false);
        }
        static List<Target> ListGroup(ulong? group) {
            var all = Windows.List();
            if (!group.HasValue) return all;
            using (var resolver = new AppGroups())
                return all.Where(w => resolver.ForWindow(w.Handle) == group).ToList();
        }
        internal void Open() {
            if (!View.IsVisible || taskbarGroup.HasValue) {
                if (taskbarGroup.HasValue) search.Clear();
                taskbarGroup = null; Refresh();
            }
            Reveal();
        }
        void Reveal() {
            View.Show();
            if (View.WindowState == WindowState.Minimized) View.WindowState = WindowState.Normal;
            View.Activate();
        }
        internal async void FromTaskbar(ulong group, int action) {
            if (busy) { Reveal(); return; }
            try {
                var matches = ListGroup(group);
                if (matches.Count == 1 && action != 3) {
                    int w = action == 1 ? 1920 : 1280, h = action == 1 ? 1080 : 720;
                    busy = true;
                    try { await Task.Run(delegate { Windows.Resize(matches[0],w,h); }); }
                    finally { busy = false; }
                    if (View.IsVisible) UpdateStatus();
                    return;
                }
                taskbarGroup = group;
                windows = matches; search.Clear(); Filter(true);
                if (action == 1) full.IsChecked = true;
                else if (action == 2) hd.IsChecked = true;
                else custom.IsChecked = true;
                Reveal();
                if (matches.Count == 0) Message("Für diesen Taskleisteneintrag ist kein skalierbares Fenster mehr geöffnet.",true);
                else if (action == 3) { widthBox.Focus(); widthBox.SelectAll(); }
                else targets.Focus();
            } catch (Exception e) { Reveal(); Message(e.Message,true); }
        }
        void Filter(bool selectFirst) {
            var selected = targets.SelectedItem as Target;
            string query = search.Text.Trim();
            var matches = windows.Where(w => w.Title.IndexOf(query, StringComparison.CurrentCultureIgnoreCase) >= 0 ||
                w.App.IndexOf(query, StringComparison.CurrentCultureIgnoreCase) >= 0).ToList();
            targets.ItemsSource = matches;
            targets.SelectedItem = selected == null ? null : matches.FirstOrDefault(w => w.Handle == selected.Handle && w.ProcessId == selected.ProcessId);
            if (selectFirst && matches.Count > 0) targets.SelectedIndex = 0;
            Find<TextBlock>("Empty").Visibility = matches.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            Find<TextBlock>("SearchHint").Visibility = query.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            UpdateStatus();
        }
        bool Size(out int width, out int height) {
            bool w = Int32.TryParse(widthBox.Text, NumberStyles.None, CultureInfo.InvariantCulture, out width);
            bool h = Int32.TryParse(heightBox.Text, NumberStyles.None, CultureInfo.InvariantCulture, out height);
            return w && h && width >= 1 && height >= 1 && width <= 32767 && height <= 32767;
        }
        void SetFields(int width, int height) {
            settingPreset = true;
            widthBox.Text = width.ToString(CultureInfo.InvariantCulture);
            heightBox.Text = height.ToString(CultureInfo.InvariantCulture);
            settingPreset = false;
            UpdateStatus();
        }
        void OnEdit(object sender, TextChangedEventArgs e) {
            if (settingPreset) return;
            settingPreset = true;
            custom.IsChecked = true;
            settingPreset = false;
            int width, height;
            if (Size(out width, out height)) { customWidth = width; customHeight = height; }
            UpdateStatus();
        }
        void DrawPreview() {
            int width, height;
            bool valid = Size(out width, out height);
            preview.Visibility = valid ? Visibility.Visible : Visibility.Hidden;
            ruler.Visibility = valid ? Visibility.Visible : Visibility.Hidden;
            if (!valid || stage.ActualWidth <= 0 || stage.ActualHeight <= 0) return;
            double scale = Math.Min((stage.ActualWidth - 38) / Math.Max(1920, width),
                                    (stage.ActualHeight - 50) / Math.Max(1080, height));
            preview.Width = Math.Max(3, width * scale);
            preview.Height = Math.Max(3, height * scale);
            previewLabel.Text = width + " × " + height;
            previewLabel.Visibility = preview.Width >= 118 && preview.Height >= 42 ? Visibility.Visible : Visibility.Collapsed;
            int a = width, b = height;
            while (b != 0) { int remainder = a % b; a = b; b = remainder; }
            ratio.Text = width/a < 100 && height/a < 100 ? (width/a) + " ∶ " + (height/a) :
                ((double)width/height).ToString("0.##", CultureInfo.CurrentCulture) + " ∶ 1";
            if (preview.Width < 60) ruler.Visibility = Visibility.Hidden;
        }
        void UpdateStatus() {
            int width, height;
            var target = targets.SelectedItem as Target;
            bool valid = Size(out width, out height);
            apply.IsEnabled = valid && target != null && !busy;
            DrawPreview();
            if (!valid) { Message("Breite und Höhe müssen zwischen 1 und 32767 Pixeln liegen.", true); return; }
            if (target == null) { Message("Ein Fenster auswählen.", false); return; }
            if (Windows.IsIconic(target.Handle)) { Message("Aktuelles Fenster ist minimiert.", false); return; }
            try {
                var frame = Windows.Frame(target.Handle);
                Message(String.Format("Aktuell {0} × {1} px", frame.Width, frame.Height), false);
            } catch (InvalidOperationException) {
                apply.IsEnabled = false;
                Message("Fenster geschlossen. Liste mit F5 aktualisieren.", true);
            }
        }
        void Message(string message, bool error) {
            status.SetResourceReference(TextBlock.ForegroundProperty, error ? "Error" : "Muted");
            status.Text = message;
        }
        async void ApplySize() {
            int width, height;
            var target = targets.SelectedItem as Target;
            if (busy || target == null || !Size(out width, out height)) return;
            busy = true;
            var layout = Find<Grid>("Layout");
            layout.IsEnabled = false;
            try {
                await Task.Run(delegate { Windows.Resize(target, width, height); });
                Message(String.Format("{0} × {1} px angewendet", width, height), false);
            } catch (Exception e) { Message(e.Message, true); }
            finally { busy = false; layout.IsEnabled = true; }
        }
    }
}
