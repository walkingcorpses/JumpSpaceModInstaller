// Finds the Jump Space folder through Steam's own files, in any Steam library.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace ModInstaller.Core
{
    public static class GameFinder
    {
        public const string AppId = "1757300", Exe = "Jump Space.exe";

        // The folder must hold the game itself, so nothing is ever written to or removed from a wrong folder.
        public static bool IsGame(string folder)
        {
            try { return !string.IsNullOrWhiteSpace(folder) && File.Exists(Path.Combine(folder, Exe)) && File.Exists(Path.Combine(folder, "GameAssembly.dll")); }
            catch (ArgumentException) { return false; }
        }

        public static string Find() => Find(SteamFolders());

        public static string Find(IEnumerable<string> steamFolders)
        {
            foreach (var steam in steamFolders)
                foreach (var library in Libraries(steam))
                {
                    var apps = Path.Combine(library, "steamapps");
                    var manifest = Path.Combine(apps, "appmanifest_" + AppId + ".acf");
                    var folder = "JumpSpace";
                    if (File.Exists(manifest)) folder = Value(File.ReadAllText(manifest), "installdir").FirstOrDefault() ?? folder;
                    var game = Path.Combine(apps, "common", folder);
                    if (IsGame(game)) return Path.GetFullPath(game);
                }
            return null;
        }

        static IEnumerable<string> SteamFolders()
        {
            var found = new[]
            {
                Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string,
                Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath", null) as string,
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam"),
            };
            return found.Where(f => !string.IsNullOrEmpty(f)).Distinct(StringComparer.OrdinalIgnoreCase);
        }

        // Steam lists its libraries in this file; the Steam folder itself is always one of them.
        static IEnumerable<string> Libraries(string steam)
        {
            var list = new List<string> { steam };
            var file = Path.Combine(steam, "steamapps", "libraryfolders.vdf");
            if (File.Exists(file)) list.AddRange(Value(File.ReadAllText(file), "path"));
            return list;
        }

        static IEnumerable<string> Value(string vdf, string key) =>
            Regex.Matches(vdf, "\"" + key + "\"\\s+\"([^\"]+)\"").Cast<Match>().Select(m => m.Groups[1].Value.Replace(@"\\", @"\"));
    }
}
