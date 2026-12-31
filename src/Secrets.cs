// The encyclopedia of secrets. The table (museum/secrets.tsv) travels with the program: every entry in it was checked against the sources it names.
// What a person found, or still wants to find, is their profile's own and never leaves the PC.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;

namespace HexsLibrary
{
    public static class Secrets
    {
        static readonly object gate = new object();
        static byte[] table;
        static HashSet<string> ids;

        public static byte[] Table()
        {
            lock (gate)
            {
                if (table != null) return table;
                using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("secrets.tsv"))
                using (var m = new MemoryStream()) { s.CopyTo(m); table = m.ToArray(); }
                ids = new HashSet<string>(Encoding.UTF8.GetString(table).Split('\n').Select(l => l.Split('\t')).Where(p => p[0] == "S" && p.Length > 1).Select(p => p[1]));
                return table;
            }
        }
        public static bool Has(string id) { Table(); return id != null && ids.Contains(id); }

        /// Marks for entries that a later version no longer has are kept: they may come back, and they are the person's own.
        public static Dictionary<string, string> Clean(Dictionary<string, string> d)
        {
            return (d ?? new Dictionary<string, string>()).Where(p => p.Value == "found" || p.Value == "want").ToDictionary(p => p.Key, p => p.Value);
        }
    }

    public static partial class App
    {
        static object SecretApi(string name, Dictionary<string, object> a)
        {
            switch (name)
            {
                case "secretmark":
                    {
                        string id = Str(a, "id"), v = Str(a, "v") ?? "";
                        if (!Secrets.Has(id) || v != "" && v != "found" && v != "want") throw new UserError("Unknown request.");
                        lock (Gate) if (v == "") Data.secrets.Remove(id); else Data.secrets[id] = v;
                        break;
                    }
                case "secretopen":
                    lock (Gate) Data.secretsOpen = Str(a, "on") == "True";
                    break;
                default: return null;
            }
            Save();
            return State();
        }
    }
}
