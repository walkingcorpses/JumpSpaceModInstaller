// What the window shows and what its buttons do. The work itself is in Core\Setup.cs.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ModInstaller.Core;

namespace ModInstaller
{
    // One line of the list. Mod is null for MelonLoader.
    public sealed class Row
    {
        public Mod Mod; public State State;
        public string Name { get; set; }
        public string Status { get; set; }
        public bool Ticked { get; set; }
        public bool Free { get; set; }                 // may the person change the tick
        public Brush Colour { get; set; }
        public Brush StatusColour { get; set; }
    }

    public partial class MainWindow : Window
    {
        const string MelonLoaderPage = "https://github.com/LavaGang/MelonLoader";
        readonly Setup _setup;
        List<Row> _rows = new List<Row>();
        Row _shown;
        bool _busy, _sure; // _sure: the warning about other people's mods was shown and the button was pressed again

        public MainWindow(Setup setup)
        {
            _setup = setup;
            InitializeComponent();
            // On a small screen the whole window shrinks.
            double fit = Math.Min(1, Math.Min(SystemParameters.WorkArea.Width / Width, SystemParameters.WorkArea.Height / Height));
            Width *= fit; Height *= fit;
            Version.Text = "Installer " + setup.Catalog.installer + "  ·  © 2026 walkingcorpses";
            FillCredits();
            Fresh();
        }

        Brush Paint(string name) => (Brush)FindResource(name);
        bool Removing => UninstallTab.IsChecked == true;

        // ---- the list ----

        // Reads the state of the game folder again and rebuilds the list.
        void Fresh(string message = null, string colour = "Text")
        {
            bool found = GameFinder.IsGame(_setup.Game);
            GameTitle.Text = found ? "GAME FOUND" : "GAME NOT FOUND";
            GameTitle.Foreground = Paint(found ? "Green" : "Red");
            GamePath.Text = found ? _setup.Game : "Choose the folder that holds \"Jump Space.exe\"";
            GamePath.ToolTip = GamePath.Text;
            ListTitle.Text = Removing ? "CHOOSE WHAT TO REMOVE" : "CHOOSE YOUR MODS";
            // Ticks set by hand stay set when the list is rebuilt.
            var ticked = new HashSet<string>(_rows.Where(r => r.Ticked && r.Free).Select(r => r.Name));
            _rows = found || !Removing ? (Removing ? RemoveRows() : InstallRows(found)).ToList() : new List<Row>();
            foreach (var r in _rows) if (r.Free && ticked.Contains(r.Name)) r.Ticked = true;
            List.ItemsSource = _rows;
            Empty.Visibility = _rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            Empty.Text = found ? "Nothing is installed." : "Choose the game folder first.";
            _sure = false;
            Say(message ?? (Removing ? "Saved settings, mission reports and your music are kept. Other people's mods are never touched." : "MelonLoader starts the mods, so it is always installed. By installing you accept the licences shown under Credits."), colour);
            Buttons();
            Show(_rows.FirstOrDefault(r => r.Name == _shown?.Name) ?? _rows.FirstOrDefault());
        }

        IEnumerable<Row> InstallRows(bool found)
        {
            string there = found ? _setup.LoaderVersion() : null, ours = _setup.Catalog.loader;
            var state = found ? _setup.LoaderState() : State.Missing;
            var text = state == State.Missing ? ours + " · required" : state == State.Ready ? ours + " · installed" : state == State.Newer ? Short(there) + " · installed, newer than " + ours + ", stays"
                : MelonInfo.Compare(there, ours) < 0 ? Short(there) + " installed · will be updated to " + ours : ours + " installed · not set up for this game, will be repaired";
            yield return Line(null, "MelonLoader", state, text, true, false);
            foreach (var mod in _setup.Catalog.mods)
            {
                string version = null; var s = found ? _setup.ModState(mod, out version) : State.Missing;
                // A mod that is already there is ticked and greyed out. An old version of it is updated along the way.
                var line = s == State.Missing ? mod.version : s == State.Ready ? version + " · installed" : s == State.Older ? version + " installed · will be updated to " + mod.version : version + " · installed, newer than " + mod.version + ", stays";
                yield return Line(mod, mod.name, s, line, s != State.Missing, s == State.Missing);
            }
        }

        IEnumerable<Row> RemoveRows()
        {
            foreach (var mod in _setup.Catalog.mods)
                if (_setup.ModState(mod, out var version) != State.Missing) yield return Line(mod, mod.name, State.Missing, version, false, true);
            if (_setup.LoaderState() != State.Missing) yield return Line(null, "MelonLoader", State.Missing, Short(_setup.LoaderVersion()) + " · every mod needs it", false, true);
        }

        Row Line(Mod mod, string name, State state, string status, bool ticked, bool free) => new Row
        {
            Mod = mod, Name = name, State = state, Status = status, Ticked = ticked, Free = free,
            Colour = Paint(free ? "Text" : "Soft"), StatusColour = Paint(state == State.Older ? "Yellow" : state == State.Missing ? "Soft" : "Green")
        };

        static string Short(string version) => version != null && version.Split('.').Length == 4 && version.EndsWith(".0") ? version.Substring(0, version.Length - 2) : version;

        void Buttons()
        {
            bool found = GameFinder.IsGame(_setup.Game);
            var work = _rows.Where(r => r.Ticked && (Removing || r.State == State.Missing || r.State == State.Older)).ToList();
            Go.Content = Removing ? (_sure ? "REMOVE ANYWAY" : "UNINSTALL") : work.Count > 0 && work.All(r => r.State == State.Older) ? "UPDATE" : "INSTALL";
            Go.IsEnabled = found && !_busy && work.Count > 0;
            All.Visibility = _rows.Any(r => r.Free && !r.Ticked) ? Visibility.Visible : Visibility.Hidden;
            InstallTab.IsEnabled = UninstallTab.IsEnabled = CreditsTab.IsEnabled = Browse.IsEnabled = List.IsEnabled = CloseButton.IsEnabled = !_busy;
        }

        void Ticked(object sender, RoutedEventArgs e) { _sure = false; Buttons(); }

        void TickAll(object sender, RoutedEventArgs e)
        {
            foreach (var r in _rows) r.Ticked = true;
            _sure = false; List.Items.Refresh(); Buttons();
        }

        // ---- the right side ----

        void ShowRow(object sender, RoutedEventArgs e) => Show((Row)((FrameworkElement)sender).DataContext);

        void Show(Row row)
        {
            _shown = row;
            var mod = row?.Mod;
            Picture.Source = mod == null ? null : Decode(_setup.Bytes(mod.picture));
            PicturePane.Visibility = mod == null ? Visibility.Hidden : Visibility.Visible;
            Stage.Visibility = mod == null ? Visibility.Visible : Visibility.Hidden;
            DetailName.Text = mod?.name ?? "MelonLoader";
            DetailText.Text = mod?.text ?? "The mod loader by Lava Gang. It is what makes mods possible in this game. This installer sets it up so that it works with Jump Space right away.";
            DetailKeys.Text = mod?.keys ?? "";
            DetailKeys.Visibility = mod == null ? Visibility.Collapsed : Visibility.Visible;
            DetailLink.Content = mod == null ? "MelonLoader on GitHub" : "Mod page on Nexus Mods";
            DetailLink.Tag = mod?.url ?? MelonLoaderPage;
        }

        static BitmapImage Decode(byte[] bytes)
        {
            var b = new BitmapImage();
            b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.StreamSource = new MemoryStream(bytes); b.EndInit(); b.Freeze();
            return b;
        }

        // ---- the work ----

        async void Start(object sender, RoutedEventArgs e) => await Work();

        // Installs or removes what is ticked. Separate from the click, so that the tests can wait for it.
        public async Task Work()
        {
            bool removing = Removing;
            var mods = _rows.Where(r => r.Ticked && r.Mod != null).Select(r => r.Mod).ToList();
            bool loader = _rows.Any(r => r.Ticked && r.Mod == null), first = !removing && _setup.LoaderState() != State.Ready && _setup.LoaderState() != State.Newer;
            if (removing && loader && !_sure)
            {
                var left = _setup.NeedLoader(mods);
                if (left.Count > 0)
                {
                    _sure = true; Buttons();
                    Say("These stay in the folder but stop working without MelonLoader: " + string.Join(", ", left) + ".", "Yellow");
                    return;
                }
            }
            _busy = true; Buttons(); Bar(0);
            var progress = new Progress<(double part, string text)>(p => { if (_busy) { Bar(p.part); Say(p.text); } });
            string message, colour = "Green"; bool admin = false;
            try
            {
                void Tell(double part, string text) => ((IProgress<(double, string)>)progress).Report((part, text));
                await Task.Run(() => { if (removing) _setup.Uninstall(mods, loader, Tell); else _setup.Install(mods, Tell); });
                message = removing ? "Removed." : first ? "Done. Start the game from Steam. The first start needs internet and takes a few minutes: a text window shows MelonLoader preparing itself." : "Done. Start the game from Steam.";
            }
            catch (Exception x)
            {
                colour = "Red"; admin = x is UnauthorizedAccessException;
                message = x is SetupException ? x.Message : admin ? "Windows does not allow changes in the game folder." : "It did not work: " + x.Message + " Nothing else was changed after this point.";
            }
            _busy = false; Bar(-1);
            // What was ticked is done; after a failure the ticks stay for another try.
            if (colour == "Green") foreach (var r in _rows) if (r.Free) r.Ticked = false;
            Fresh(message, colour);
            AsAdmin.Visibility = admin ? Visibility.Visible : Visibility.Collapsed;
        }

        void Say(string text, string colour = "Text") { Message.Text = text; Message.Foreground = Paint(colour); AsAdmin.Visibility = Visibility.Collapsed; }
        void Bar(double part) { Track.Visibility = part < 0 ? Visibility.Collapsed : Visibility.Visible; Fill.Width = Math.Max(0, part) * Track.Width; }

        // ---- buttons ----

        void TabChanged(object sender, RoutedEventArgs e)
        {
            if (ModsPage == null || CreditsPage == null) return; // still being built
            CreditsPage.Visibility = CreditsTab.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
            ModsPage.Visibility = CreditsTab.IsChecked == true ? Visibility.Collapsed : Visibility.Visible;
            _rows = new List<Row>(); // ticks for installing are not ticks for removing
            if (CreditsTab.IsChecked != true) Fresh();
        }

        void ChooseFolder(object sender, RoutedEventArgs e)
        {
            using (var d = new System.Windows.Forms.FolderBrowserDialog { Description = "Choose the Jump Space folder (Steam: right-click the game > Manage > Browse local files)", SelectedPath = _setup.Game ?? "", ShowNewFolderButton = false })
            {
                if (d.ShowDialog() != System.Windows.Forms.DialogResult.OK) return;
                if (GameFinder.IsGame(d.SelectedPath)) { _setup.Game = d.SelectedPath; Fresh(); }
                else Say("There is no \"Jump Space.exe\" in " + d.SelectedPath + ".", "Red");
            }
        }

        void RestartAsAdmin(object sender, RoutedEventArgs e)
        {
            try { Process.Start(new ProcessStartInfo(Assembly.GetExecutingAssembly().Location, "--game \"" + _setup.Game.TrimEnd('\\') + "\"") { Verb = "runas", UseShellExecute = true }); Close(); }
            catch (System.ComponentModel.Win32Exception) { } // the person said no to Windows' question
        }

        static void Open(string address) => Process.Start(new ProcessStartInfo(address) { UseShellExecute = true });
        void OpenDetail(object sender, RoutedEventArgs e) => Open((string)DetailLink.Tag);
        void Drag(object sender, MouseButtonEventArgs e) { if (e.LeftButton == MouseButtonState.Pressed) DragMove(); }
        void Minimize(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
        void CloseWindow(object sender, RoutedEventArgs e) => Close();
        protected override void OnClosing(System.ComponentModel.CancelEventArgs e) { e.Cancel = _busy; base.OnClosing(e); } // never stop halfway

        void FillCredits()
        {
            void Entry(string name, string text, string address)
            {
                Credits.Children.Add(new TextBlock { Text = name, FontSize = 20, Margin = new Thickness(0, 0, 0, 2) });
                Credits.Children.Add(new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, Foreground = Paint("Soft"), Margin = new Thickness(0, 0, 0, 5) });
                var link = new Button { Style = (Style)FindResource("Link"), Content = address.Substring(8), Margin = new Thickness(0, 0, 0, 20) };
                link.Click += (s, e) => Open(address);
                Credits.Children.Add(link);
            }
            Entry("MelonLoader " + _setup.Catalog.loader, "by Lava Gang. The mod loader that makes all of this work. Apache License 2.0. Included as released by its makers.", MelonLoaderPage);
            Entry("Cpp2IL", "by Samboy063. Lets MelonLoader read this game. MIT License. A newer build than the one MelonLoader downloads.", "https://github.com/SamboyCoding/Cpp2IL");
            Entry("NVorbis", "by Andrew Ward. Plays OGG files in Holo Jukebox. MIT License.", "https://github.com/NVorbis/NVorbis");
            Entry(".NET 6 Runtime", "by Microsoft, under the Microsoft .NET Library licence terms. Put in MelonLoader's folder only.", "https://github.com/dotnet/runtime");
            Entry("Jump Space", "is made by Keepsake Games. This installer and the mods are unofficial fan work.", "https://store.steampowered.com/app/" + GameFinder.AppId);
            Licences.Text = string.Join("\n\n\n", new[] { "MelonLoader-NOTICE", "MelonLoader", "Cpp2IL", "dotnet", "NVorbis" }.Select(n => "=== " + n + " ===\n\n" + _setup.Text("licences/" + n + ".txt").Trim()));
        }
    }
}
