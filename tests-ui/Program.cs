// Clicks through the real window. The window stays outside the screen and takes no focus.
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using ModInstaller;
using ModInstaller.Core;

static class Program
{
    static int _bad; static string _out; static MainWindow _w;
    static void Check(string what, bool ok) { Console.WriteLine((ok ? "ok   " : "FAIL ") + what); if (!ok) _bad++; }

    [STAThread]
    static int Main(string[] args)
    {
        _out = Directory.CreateDirectory(args.Length > 0 ? args[0] : Path.Combine(Path.GetTempPath(), "installer-pictures")).FullName;
        var game = Path.Combine(Path.GetTempPath(), "installer-ui-" + Guid.NewGuid().ToString("N"), "steamapps", "common", "JumpSpace");
        Directory.CreateDirectory(game); File.WriteAllText(Path.Combine(game, "Jump Space.exe"), "x"); File.WriteAllText(Path.Combine(game, "GameAssembly.dll"), "x");
        var app = new App(); app.InitializeComponent(); app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
        Exception error = null;
        Dispatcher.CurrentDispatcher.InvokeAsync(async () => { try { await Run(game); } catch (Exception e) { error = e; } Dispatcher.CurrentDispatcher.InvokeShutdown(); });
        Dispatcher.Run();
        Directory.Delete(Path.GetFullPath(Path.Combine(game, "..", "..", "..")), true);
        if (error != null) { Console.WriteLine(error); _bad++; }
        Console.WriteLine(_bad == 0 ? "ALL PASS" : _bad + " FAILED");
        return _bad;
    }

    static T Get<T>(string name) where T : class => _w.FindName(name) as T;
    static Row[] Rows => Get<ItemsControl>("List").Items.Cast<Row>().ToArray();
    static Row Find(string name) => Rows.Single(r => r.Name == name);
    static CheckBox Box(string name)
    {
        CheckBox Look(DependencyObject o) { for (int i = 0; i < VisualTreeHelper.GetChildrenCount(o); i++) { var c = VisualTreeHelper.GetChild(o, i); if (c is CheckBox b && ((Row)b.DataContext).Name == name) return b; if (Look(c) is CheckBox d) return d; } return null; }
        _w.UpdateLayout(); return Look(Get<ItemsControl>("List"));
    }
    // A press like a real one: a greyed-out box or button does not answer.
    static void Press(ButtonBase b) { if (b.IsEnabled) typeof(ButtonBase).GetMethod("OnClick", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(b, null); }
    static string Go => (string)Get<Button>("Go").Content;
    static bool GoOn => Get<Button>("Go").IsEnabled;
    static string Message => Get<TextBlock>("Message").Text;

    static async Task Photo(string name)
    {
        var path = Get<TextBlock>("GamePath"); if (path.Text.Contains("installer-ui-")) path.Text = @"C:\Program Files (x86)\Steam\steamapps\common\JumpSpace"; // the pretend folder has an ugly name
        await Task.Delay(500); _w.UpdateLayout();
        var root = (FrameworkElement)_w.Content; var b = new RenderTargetBitmap((int)(root.ActualWidth * 1.5), (int)(root.ActualHeight * 1.5), 144, 144, PixelFormats.Pbgra32); b.Render(root);
        var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(b)); using (var f = File.Create(Path.Combine(_out, name + ".png"))) e.Save(f);
    }

    static async Task Run(string game)
    {
        var setup = new Setup(typeof(MainWindow).Assembly.GetManifestResourceStream("payload.zip"));
        _w = new MainWindow(setup) { WindowStartupLocation = WindowStartupLocation.Manual, Left = -6000, Top = 100, ShowActivated = false, ShowInTaskbar = false };
        _w.Show(); await Task.Delay(300);
        Check("no game: nothing can be installed", !GoOn && Get<TextBlock>("GameTitle").Text == "GAME NOT FOUND"); await Photo("1-no-game");
        _w.Close();

        setup.Game = game; string mods = Path.Combine(game, "Mods");
        _w = new MainWindow(setup) { WindowStartupLocation = WindowStartupLocation.Manual, Left = -6000, Top = 100, ShowActivated = false, ShowInTaskbar = false };
        _w.Show(); await Task.Delay(1500);
        var loader = Box("MelonLoader");
        Check("MelonLoader is ticked and greyed out", loader.IsChecked == true && !loader.IsEnabled); Press(loader); Check("and cannot be unticked", loader.IsChecked == true && Find("MelonLoader").Ticked);
        Check("mods are free and unticked", !Find("Holo Glass HUD").Ticked && Box("Holo Glass HUD").IsEnabled && GoOn && Go == "INSTALL");
        await Photo("2-start");
        Press(Box("Holo Glass HUD")); Check("a mod can be ticked", Find("Holo Glass HUD").Ticked);
        await _w.Work();
        Check("only the ticked mod is installed", File.Exists(Path.Combine(mods, "HoloHud.dll")) && !File.Exists(Path.Combine(mods, "MissionReport.dll")) && setup.LoaderState() == State.Ready);
        var hud = Box("Holo Glass HUD");
        Check("the installed mod is ticked and greyed out", hud.IsChecked == true && !hud.IsEnabled); Press(hud); Check("and stays so", Find("Holo Glass HUD").Ticked);
        Check("the other one is free; nothing to do", Box("Mission Report").IsEnabled && !Find("Mission Report").Ticked && !GoOn && Message.StartsWith("Done"));
        await Photo("3-installed");

        // An older version: ticked, greyed out, and the button says UPDATE.
        var dll = File.ReadAllBytes(Path.Combine(mods, "HoloHud.dll")); int at = System.Text.Encoding.GetEncoding(28591).GetString(dll).IndexOf("\u000eHolo Glass HUD") + 16;
        System.Text.Encoding.ASCII.GetBytes("0.6.2").CopyTo(dll, at); File.WriteAllBytes(Path.Combine(mods, "HoloHud.dll"), dll);
        Get<RadioButton>("UninstallTab").IsChecked = true; Get<RadioButton>("InstallTab").IsChecked = true;
        Check("old version: ticked, greyed out, UPDATE", Find("Holo Glass HUD").Ticked && !Box("Holo Glass HUD").IsEnabled && GoOn && Go == "UPDATE"); await Photo("4-update");
        Press(Box("Mission Report")); Check("with a new mod too: INSTALL", Go == "INSTALL");
        await _w.Work(); Check("updated and added", setup.ModState(setup.Catalog.mods[0], out var v) == State.Ready && v == "1.0.0" && File.Exists(Path.Combine(mods, "MissionReport.dll")));

        // Removing, with a mod by somebody else in the folder.
        File.WriteAllText(Path.Combine(mods, "SomebodyElse.dll"), "x");
        Get<RadioButton>("UninstallTab").IsChecked = true; Check("uninstall lists what is there, unticked", Rows.Length == 3 && Rows.All(r => !r.Ticked && r.Free) && !GoOn && Go == "UNINSTALL");
        Press(Box("Mission Report")); await Photo("5-uninstall"); await _w.Work();
        Check("only that mod is gone", !File.Exists(Path.Combine(mods, "MissionReport.dll")) && File.Exists(Path.Combine(mods, "HoloHud.dll")) && Rows.Length == 2);
        Press(Box("MelonLoader")); await _w.Work();
        Check("warning first, nothing removed", Go == "REMOVE ANYWAY" && Message.Contains("SomebodyElse") && Message.Contains("HoloHud") && setup.LoaderState() == State.Ready); await Photo("6-warning");
        Press(Get<Button>("All")); Check("tick all; another choice asks again", Go == "UNINSTALL" && Rows.All(r => r.Ticked) && Box("Holo Glass HUD").IsChecked == true); await _w.Work(); await _w.Work();
        Check("everything of ours is gone, theirs stays", setup.LoaderState() == State.Missing && !File.Exists(Path.Combine(mods, "HoloHud.dll")) && File.Exists(Path.Combine(mods, "SomebodyElse.dll")) && Rows.Length == 0);
        Get<RadioButton>("CreditsTab").IsChecked = true; Check("licence texts are there", Get<TextBlock>("Licences").Text.Contains("Apache License") && Get<TextBlock>("Licences").Text.Contains("Sam Byass")); await Photo("7-credits");
        Get<RadioButton>("InstallTab").IsChecked = true;
        typeof(MainWindow).GetMethod("Show", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic, null, new[] { typeof(Row) }, null).Invoke(_w, new object[] { Find("Mission Report") }); await Photo("8-mod-picture");

        // A locked file: the message says so and the window stays usable.
        Directory.CreateDirectory(Path.Combine(game, "MelonLoader")); 
        using (File.Open(Path.Combine(game, "winhttp.dll"), FileMode.Create, FileAccess.ReadWrite, FileShare.None)) { await _w.Work(); }
        Check("a failure is shown in red words and can be tried again", !Message.StartsWith("Done") && GoOn); await _w.Work(); Check("the second try works", Message.StartsWith("Done"));
        _w.Close();
    }
}
