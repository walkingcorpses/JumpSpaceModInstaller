// Reads a mod's version out of its DLL without loading it.
using System.IO;
using System.Text;

namespace ModInstaller.Core
{
    public static class MelonInfo
    {
        // MelonLoader mods carry their name and version side by side in an attribute, each with its length in front.
        // Returns null when the DLL is not the mod with this name.
        public static string Version(string file, string modName) => Version(File.ReadAllBytes(file), modName);

        public static string Version(byte[] dll, string modName)
        {
            var name = Encoding.UTF8.GetBytes(modName);
            for (int i = 0; i + name.Length + 2 < dll.Length; i++)
            {
                if (dll[i] != name.Length) continue;
                int k = 0;
                while (k < name.Length && dll[i + 1 + k] == name[k]) k++;
                if (k < name.Length) continue;
                int at = i + 1 + name.Length, length = dll[at];
                if (length == 0 || length > 30 || at + 1 + length > dll.Length) continue;
                var text = Encoding.UTF8.GetString(dll, at + 1, length);
                if (char.IsDigit(text[0]) && text.IndexOf('.') > 0) return text;
            }
            return null;
        }

        // Compares "1.10.0" and "1.9.2" by number. Anything after a dash or plus is ignored.
        public static int Compare(string a, string b)
        {
            System.Version V(string s) => System.Version.TryParse(s.Split('-', '+')[0], out var v) ? new System.Version(v.Major, v.Minor, System.Math.Max(v.Build, 0), System.Math.Max(v.Revision, 0)) : new System.Version(0, 0, 0, 0);
            return V(a).CompareTo(V(b));
        }
    }
}
