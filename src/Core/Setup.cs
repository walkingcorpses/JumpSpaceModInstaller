// Installs and removes MelonLoader and the mods. Knows nothing about the window.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace ModInstaller.Core
{
    public sealed class Mod { public string name, file, version, text, keys, url, picture; }
    public sealed class Catalog { public string installer, loader, cpp2il; public Mod[] mods; }

    public enum State { Missing, Older, Ready, Newer }

    // A failure with a text meant for the person at the screen.
    public sealed class SetupException : Exception { public SetupException(string text) : base(text) { } }

    public sealed class Setup
    {
        const string Loader = "MelonLoader", Proxy = "winhttp.dll", OldProxy = "version.dll";
        const string Generator = @"MelonLoader\Dependencies\Il2CppAssemblyGenerator";
        readonly ZipArchive _payload;
        readonly Dictionary<string, ZipArchiveEntry> _loaderFiles = new Dictionary<string, ZipArchiveEntry>(); // place in the game folder, file in the payload
        public Catalog Catalog { get; }
        public string Game { get; set; }

        public Setup(Stream payload)
        {
            _payload = new ZipArchive(payload, ZipArchiveMode.Read);
            Catalog = new JavaScriptSerializer().Deserialize<Catalog>(Text("mods.json"));
            foreach (var e in _payload.Entries)
            {
                if (e.FullName.EndsWith("/")) continue;
                var part = e.FullName.Replace('/', '\\');
                if (part.StartsWith(@"loader\")) _loaderFiles[part.Substring(7)] = e;
                else if (part.StartsWith(@"dotnet\")) _loaderFiles[@"MelonLoader\Dependencies\" + part] = e;
                else if (part == @"cpp2il\Cpp2IL.exe") _loaderFiles[Generator + @"\Cpp2IL\Cpp2IL.exe"] = e;
                else if (part == @"licences\Cpp2IL.txt") _loaderFiles[@"MelonLoader\Documentation\Cpp2IL-LICENSE.txt"] = e;
            }
        }

        public string Text(string name) { using (var r = new StreamReader(_payload.GetEntry(name).Open())) return r.ReadToEnd(); }
        public byte[] Bytes(string name) { using (var s = _payload.GetEntry(name).Open()) using (var m = new MemoryStream()) { s.CopyTo(m); return m.ToArray(); } }
        string At(string part) => Path.Combine(Game, part);

        // ---- what is there now ----

        public string LoaderVersion()
        {
            foreach (var f in new[] { @"MelonLoader\net6\MelonLoader.dll", @"MelonLoader\net35\MelonLoader.dll", @"MelonLoader\MelonLoader.dll" })
                if (File.Exists(At(f))) return FileVersionInfo.GetVersionInfo(At(f)).FileVersion;
            return null;
        }

        // Older also stands for "incomplete": both are put right by installing.
        public State LoaderState()
        {
            var version = LoaderVersion();
            if (version == null) return State.Missing;
            int order = MelonInfo.Compare(version, Catalog.loader);
            if (order > 0) return State.Newer;
            if (order < 0 || !ConfigIsRight()) return State.Older;
            return _loaderFiles.All(f => { var i = new FileInfo(At(f.Key)); return i.Exists && i.Length == f.Value.Length; }) ? State.Ready : State.Older;
        }

        // MelonLoader only accepts our Cpp2IL when its settings name the version it expects. Otherwise it downloads the one that cannot read this game.
        string ConfigFile => At(Generator + @"\Config.cfg");
        bool ConfigIsRight() => File.Exists(ConfigFile) && Regex.IsMatch(File.ReadAllText(ConfigFile), "(?m)^DumperVersion = \"" + Regex.Escape(Catalog.cpp2il) + "\"");

        // Every copy of a mod, also under another file name: two copies would both be loaded.
        IEnumerable<KeyValuePair<string, string>> Copies(Mod mod)
        {
            if (!Directory.Exists(At("Mods"))) yield break;
            foreach (var f in Directory.GetFiles(At("Mods"), "*.dll"))
            {
                var version = MelonInfo.Version(f, mod.name);
                if (version != null) yield return new KeyValuePair<string, string>(f, version);
            }
        }

        public State ModState(Mod mod, out string version)
        {
            version = Copies(mod).Select(c => c.Value).OrderBy(v => v, Comparer<string>.Create(MelonInfo.Compare)).LastOrDefault();
            if (version == null) return State.Missing;
            int order = MelonInfo.Compare(version, mod.version);
            return order < 0 ? State.Older : order > 0 ? State.Newer : State.Ready;
        }

        // Mods and plugins that need MelonLoader and are not on the "going" list.
        public List<string> NeedLoader(ICollection<Mod> going)
        {
            var gone = new HashSet<string>(going.SelectMany(Copies).Select(c => c.Key), StringComparer.OrdinalIgnoreCase);
            return new[] { "Mods", "Plugins" }.Where(d => Directory.Exists(At(d))).SelectMany(d => Directory.GetFiles(At(d), "*.dll"))
                .Where(f => !gone.Contains(f)).Select(Path.GetFileNameWithoutExtension).ToList();
        }

        // ---- changes ----

        void Check()
        {
            if (!GameFinder.IsGame(Game)) throw new SetupException("Jump Space is not in this folder. Choose the folder with \"Jump Space.exe\".");
            foreach (var p in Process.GetProcessesByName("Jump Space"))
                using (p)
                {
                    string running = null;
                    try { running = p.MainModule.FileName; } catch (Exception) { } // no rights to look: assume it is this one
                    if (running == null || string.Equals(running, Path.GetFullPath(At(GameFinder.Exe)), StringComparison.OrdinalIgnoreCase))
                        throw new SetupException("Jump Space is running. Close the game and try again.");
                }
        }

        public void Install(ICollection<Mod> mods, Action<double, string> progress)
        {
            Check();
            var loader = LoaderState();
            if (loader == State.Missing || loader == State.Older)
            {
                // MelonLoader and the files it makes at the first start take about 350 MB.
                if (new DriveInfo(Path.GetPathRoot(Path.GetFullPath(Game))).AvailableFreeSpace < 600L << 20) throw new SetupException("The drive with the game needs 600 MB of free space.");
                InstallLoader(progress);
            }
            foreach (var mod in mods)
            {
                progress(.97, "Installing " + mod.name);
                var target = At(@"Mods\" + mod.file);
                // Never put an older version over a newer one.
                if (ModState(mod, out _) == State.Newer) continue;
                Write(_payload.GetEntry("mods/" + mod.file), target);
                foreach (var copy in Copies(mod).ToList())
                    if (!string.Equals(copy.Key, target, StringComparison.OrdinalIgnoreCase)) File.Delete(copy.Key);
            }
            progress(1, "Done");
        }

        void InstallLoader(Action<double, string> progress)
        {
            var version = LoaderVersion();
            progress(0, "Installing MelonLoader " + Catalog.loader);
            // Files of another version do not mix with ours, so they go first. All of them are made by MelonLoader itself.
            if (version != null && MelonInfo.Compare(version, Catalog.loader) != 0) RemoveLoaderFiles();
            else if (IsMelonProxy(OldProxy)) File.Delete(At(OldProxy));
            double all = _loaderFiles.Values.Sum(e => e.Length), done = 0;
            // The proxy makes the game start MelonLoader. It comes last, so a broken-off install leaves the game as it was.
            foreach (var f in _loaderFiles.OrderBy(f => f.Key == Proxy))
            {
                var there = new FileInfo(At(f.Key));
                if (!there.Exists || there.Length != f.Value.Length || f.Key.EndsWith("Cpp2IL.exe") || f.Key == Proxy) Write(f.Value, At(f.Key));
                done += f.Value.Length;
                progress(.95 * done / all, "Installing MelonLoader " + Catalog.loader);
            }
            if (!ConfigIsRight()) File.WriteAllText(ConfigFile, "[Il2CppAssemblyGenerator]\nDumperVersion = \"" + Catalog.cpp2il + "\"\n");
            foreach (var d in new[] { "Mods", "Plugins", "UserLibs", "UserData" }) Directory.CreateDirectory(At(d));
        }

        // Written beside the target first, so an interruption never leaves half a file.
        static void Write(ZipArchiveEntry entry, string target)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(target));
            var part = target + ".part";
            using (var from = entry.Open()) using (var to = File.Create(part)) from.CopyTo(to);
            File.Delete(target);
            File.Move(part, target);
        }

        public void Uninstall(ICollection<Mod> mods, bool loader, Action<double, string> progress)
        {
            Check();
            int n = 0;
            foreach (var mod in mods)
            {
                progress((double)n++ / (mods.Count + 1), "Removing " + mod.name);
                foreach (var copy in Copies(mod).ToList()) File.Delete(copy.Key);
            }
            if (loader)
            {
                progress((double)n / (mods.Count + 1), "Removing MelonLoader");
                RemoveLoaderFiles();
                // Folders for mods go only when nothing is left in them: other people's mods and saved settings stay.
                foreach (var d in new[] { "Mods", "Plugins", "UserLibs", "UserData" })
                    if (Directory.Exists(At(d)) && !Directory.EnumerateFileSystemEntries(At(d)).Any()) Directory.Delete(At(d));
            }
            progress(1, "Done");
        }

        // The proxy goes first: without it the game starts normally, whatever happens to the rest.
        void RemoveLoaderFiles()
        {
            foreach (var p in new[] { Proxy, OldProxy }) if (IsMelonProxy(p)) File.Delete(At(p));
            if (Directory.Exists(At(Loader))) Directory.Delete(At(Loader), true);
        }

        // Other tools use the same two file names, so look inside for MelonLoader's own words before touching one.
        bool IsMelonProxy(string name)
        {
            if (!File.Exists(At(name))) return false;
            var bytes = File.ReadAllBytes(At(name));
            var text = System.Text.Encoding.GetEncoding(28591).GetString(bytes);
            return text.Contains("MelonLoader") || text.Contains("M\0e\0l\0o\0n\0L\0o\0a\0d\0e\0r");
        }
    }
}
