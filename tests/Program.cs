// Installs into and removes from a pretend game folder and checks every step.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using ModInstaller.Core;

static class Program
{
    static int _bad;
    static void Check(string what, bool ok) { Console.WriteLine((ok ? "ok   " : "FAIL ") + what); if (!ok) _bad++; }
    static string Fails(Action a) { try { a(); return null; } catch (SetupException e) { return e.Message; } }

    // "into <folder>" installs everything into a copy of the game, "outof <folder>" removes everything: for trying it with the real game.
    static int Main(string[] args)
    {
        if (args.Length == 1 && args[0] == "find") { Console.WriteLine(GameFinder.Find() ?? "not found"); return 0; }
        if (args.Length == 2)
        {
            var real = new Setup(Assembly.GetExecutingAssembly().GetManifestResourceStream("payload.zip")) { Game = args[1] };
            if (args[0] == "into") real.Install(real.Catalog.mods, (p, t) => { }); else real.Uninstall(real.Catalog.mods, true, (p, t) => { });
            Console.WriteLine("loader " + real.LoaderState() + ", " + string.Join(", ", real.Catalog.mods.Select(m => m.name + " " + real.ModState(m, out _)))); return 0;
        }
        var root = Path.Combine(Path.GetTempPath(), "JumpSpaceModInstaller-test-" + Guid.NewGuid().ToString("N"));
        try { Run(root); } finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
        Console.WriteLine(_bad == 0 ? "ALL PASS" : _bad + " FAILED");
        return _bad;
    }

    static void Run(string root)
    {
        // Two Steam libraries; the game is in the second one, under the folder name Steam wrote down.
        string steam = Path.Combine(root, "Steam"), library = Path.Combine(root, "Other Library"), game = Path.Combine(library, "steamapps", "common", "JumpSpace");
        Directory.CreateDirectory(Path.Combine(steam, "steamapps")); Directory.CreateDirectory(game);
        string At(string p) => Path.Combine(game, p);
        void Put(string p, string text) { Directory.CreateDirectory(Path.GetDirectoryName(At(p))); File.WriteAllText(At(p), text); }
        File.WriteAllText(Path.Combine(steam, "steamapps", "libraryfolders.vdf"), "\"libraryfolders\" { \"0\" { \"path\"\t\t\"" + steam.Replace(@"\", @"\\") + "\" } \"1\" { \"path\"\t\t\"" + library.Replace(@"\", @"\\") + "\" } }");
        File.WriteAllText(Path.Combine(library, "steamapps", "appmanifest_1757300.acf"), "\"AppState\" { \"installdir\"\t\t\"JumpSpace\" }");
        Check("no game, nothing found", GameFinder.Find(new[] { steam }) == null);
        Put("Jump Space.exe", "x"); Put("GameAssembly.dll", "x"); Put("baselib.dll", "x");
        Check("game found in the second library", string.Equals(GameFinder.Find(new[] { steam }), game, StringComparison.OrdinalIgnoreCase));
        Check("odd folders are refused", !GameFinder.IsGame(null) && !GameFinder.IsGame("") && !GameFinder.IsGame("<|>") && !GameFinder.IsGame(steam));
        Check("versions compare by number", MelonInfo.Compare("1.10.0", "1.9.2") > 0 && MelonInfo.Compare("1.0", "1.0.0") == 0 && MelonInfo.Compare("0.6.2", "1.0.0") < 0);

        var setup = new Setup(Assembly.GetExecutingAssembly().GetManifestResourceStream("payload.zip")) { Game = game };
        var mods = setup.Catalog.mods; Mod hud = mods[0], report = mods[1];
        List<string> Files() => Directory.GetFiles(game, "*", SearchOption.AllDirectories).Select(f => f.Substring(game.Length + 1)).OrderBy(f => f).ToList();
        void Install(params Mod[] m) => setup.Install(m, (p, t) => { if (p < 0 || p > 1) throw new Exception("progress " + p); });
        void Uninstall(bool loader, params Mod[] m) => setup.Uninstall(m, loader, (p, t) => { });
        State Of(Mod m) => setup.ModState(m, out _);
        var clean = Files();

        setup.Game = steam; Check("a folder without the game is refused", Fails(() => Install(hud)) != null && Fails(() => Uninstall(true)) != null); setup.Game = game;
        Check("clean game: nothing installed", setup.LoaderState() == State.Missing && mods.All(m => Of(m) == State.Missing));

        Install(hud);
        Check("loader complete after install", setup.LoaderState() == State.Ready && File.Exists(At("winhttp.dll")) && File.Exists(At(@"MelonLoader\Dependencies\dotnet\host\fxr\6.0.36\hostfxr.dll")));
        Check("only the chosen mod is there", Of(hud) == State.Ready && Of(report) == State.Missing);
        Check("licences are installed", File.Exists(At(@"MelonLoader\Documentation\LICENSE.md")) && File.Exists(At(@"MelonLoader\Documentation\Cpp2IL-LICENSE.txt")) && File.Exists(At(@"MelonLoader\Dependencies\dotnet\LICENSE.txt")));
        Check("no half files left", !Files().Any(f => f.EndsWith(".part")));

        // A game that has run: settings with more lines, and files made by MelonLoader.
        var config = @"MelonLoader\Dependencies\Il2CppAssemblyGenerator\Config.cfg";
        Put(config, File.ReadAllText(At(config)) + "UnityVersion = \"6000.3.9\"\n"); Put(@"MelonLoader\Il2CppAssemblies\a.dll", "made");
        Install(hud, report);
        Check("second mod added, made files and settings kept", Of(report) == State.Ready && File.ReadAllText(At(config)).Contains("6000.3.9") && File.Exists(At(@"MelonLoader\Il2CppAssemblies\a.dll")));

        // Damage: the wrong Cpp2IL, as MelonLoader downloads it.
        Put(@"MelonLoader\Dependencies\Il2CppAssemblyGenerator\Cpp2IL\Cpp2IL.exe", "wrong"); Check("wrong Cpp2IL is noticed", setup.LoaderState() == State.Older);
        Install(); Check("and put right", setup.LoaderState() == State.Ready);

        // Older and newer copies, also under another file name.
        byte[] dll = setup.Bytes("mods/" + hud.file);
        byte[] As(string v) { var b = (byte[])dll.Clone(); int i = IndexOf(b, hud.name); System.Text.Encoding.ASCII.GetBytes(v).CopyTo(b, i + hud.name.Length + 1); return b; }
        File.WriteAllBytes(At(@"Mods\HoloHud.dll"), As("0.6.2")); File.WriteAllBytes(At(@"Mods\HoloHud (1).dll"), As("0.6.1"));
        Check("older version is seen", setup.ModState(hud, out var seen) == State.Older && seen == "0.6.2");
        Install(hud); Check("updated, second copy gone", Of(hud) == State.Ready && !File.Exists(At(@"Mods\HoloHud (1).dll")));
        File.WriteAllBytes(At(@"Mods\HoloHud.dll"), As("9.0.0")); Install(hud);
        Check("a newer version is never replaced", setup.ModState(hud, out seen) == State.Newer && seen == "9.0.0");

        // Removing.
        Put(@"Mods\SomebodyElse.dll", "other"); Put(@"UserData\MissionReport\run.json", "{}");
        Check("other mods are reported", setup.NeedLoader(new[] { hud, report }).SequenceEqual(new[] { "SomebodyElse" }) && setup.NeedLoader(new[] { hud }).Count == 2);
        Uninstall(false, hud); Check("one mod removed, the rest stays", Of(hud) == State.Missing && Of(report) == State.Ready && setup.LoaderState() == State.Ready);
        Put("version.dll", "a file of another tool");
        Uninstall(true, report);
        Check("loader gone; other mods, saved data and foreign files stay", setup.LoaderState() == State.Missing && !Directory.Exists(At("MelonLoader")) && !File.Exists(At("winhttp.dll"))
            && File.Exists(At(@"Mods\SomebodyElse.dll")) && File.Exists(At(@"UserData\MissionReport\run.json")) && File.Exists(At("version.dll")));

        File.Delete(At(@"Mods\SomebodyElse.dll")); File.Delete(At("version.dll")); Directory.Delete(At("UserData"), true);
        Install(hud, report); Uninstall(true, hud, report);
        Check("install and remove everything leaves the game as it was", Files().SequenceEqual(clean) && !Directory.Exists(At("Mods")));

        // An old MelonLoader started by version.dll is replaced as a whole, so two of them never load together.
        Put("version.dll", "MelonLoader bootstrap"); Put(@"MelonLoader\old.txt", "old"); Install();
        Check("old proxy file is removed", !File.Exists(At("version.dll")) && setup.LoaderState() == State.Ready);

        // A locked file stops the install with an error, and the old file is still whole.
        Install(hud);
        File.WriteAllBytes(At(@"Mods\HoloHud.dll"), As("0.6.2"));
        using (File.Open(At(@"Mods\HoloHud.dll"), FileMode.Open, FileAccess.Read, FileShare.Read))
        { bool threw = false; try { Install(hud); } catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { threw = true; } Check("locked file: error, old version still there", threw && Of(hud) == State.Older); }
    }

    // Place of a mod's name in its DLL: right after the byte with the name's length.
    static int IndexOf(byte[] b, string name)
    {
        var n = System.Text.Encoding.UTF8.GetBytes((char)name.Length + name);
        for (int i = 0; ; i++) { int k = 0; while (k < n.Length && b[i + k] == n[k]) k++; if (k == n.Length) return i + 1; }
    }
}
