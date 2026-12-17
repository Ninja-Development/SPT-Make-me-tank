using System;
using System.IO;
using System.Text;

namespace MakeMeTank.Core
{
    /// <summary>Saves values as simple "Head=35" lines. No JSON library needed.</summary>
    public static class HealthValuesFile
    {
        private const string UseDefaultKey = "ApplyDefault"; // the "Apply default health" check box

        public static string Serialize(HealthValues v, bool applyDefault = false)
        {
            var sb = new StringBuilder();
            foreach (BodyPart p in Enum.GetValues(typeof(BodyPart)))
                sb.Append(p).Append('=').Append(v[p]).Append('\n');
            sb.Append(UseDefaultKey).Append('=').Append(applyDefault ? "true" : "false").Append('\n');
            return sb.ToString();
        }

        /// <summary>False if the text is damaged (unknown part, bad number, or a part missing).</summary>
        public static bool TryParse(string text, out HealthValues result) => TryParse(text, out result, out _);

        /// <summary>A file without the check box line is fine: the box is then off.</summary>
        public static bool TryParse(string text, out HealthValues result, out bool applyDefault)
        {
            result = null;
            applyDefault = false;
            if (text == null) return false;
            var v = new HealthValues();
            var seen = new bool[Enum.GetValues(typeof(BodyPart)).Length];
            foreach (var raw in text.Split('\n'))
            {
                var line = raw.Trim();
                if (line.Length == 0) continue;
                int eq = line.IndexOf('=');
                if (eq <= 0) return false;
                if (line.Substring(0, eq).Trim() == UseDefaultKey)
                {
                    if (!bool.TryParse(line.Substring(eq + 1).Trim(), out applyDefault)) return false;
                    continue;
                }
                if (!Enum.TryParse(line.Substring(0, eq).Trim(), false, out BodyPart part)) return false;
                if (!int.TryParse(line.Substring(eq + 1).Trim(), out int n)) return false;
                v[part] = n;
                seen[(int)part] = true;
            }
            foreach (bool s in seen) if (!s) return false;
            result = v;
            return true;
        }

        /// <summary>Writes to a .tmp file first, then replaces the real file.</summary>
        public static void Save(string path, HealthValues v, bool applyDefault = false)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            string tmp = path + ".tmp";
            File.WriteAllText(tmp, Serialize(v, applyDefault), new UTF8Encoding(false));
            if (File.Exists(path)) File.Replace(tmp, path, null);
            else File.Move(tmp, path);
        }

        /// <summary>Missing file: returns null and error is null. Damaged file: returns null and sets error;
        /// the file is left untouched.</summary>
        public static HealthValues Load(string path, out string error) => Load(path, out error, out _);

        public static HealthValues Load(string path, out string error, out bool applyDefault)
        {
            error = null;
            applyDefault = false;
            if (!File.Exists(path)) return null;
            try
            {
                if (TryParse(File.ReadAllText(path), out var v, out bool box)) { applyDefault = box; return v; }
                error = "File is damaged: " + path;
            }
            catch (Exception ex) { error = ex.Message; }
            return null;
        }
    }
}
