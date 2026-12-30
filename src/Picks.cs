// What the "For You" page needs to know: well-known games with their genre and series, and a few words about each.
// The choosing itself happens in ui/foryou.js, from what the profile in use has played, rated and wished for. None of that leaves this PC.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace HexsLibrary
{
    public static class Picks
    {
        static object known;

        /// The museum's list of well-known games. Genres and series come from Wikidata (public domain); see museum/series.tsv.
        public static object Known()
        {
            if (known != null) return known;
            var more = new Dictionary<string, string[]>();
            using (var s = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("series.tsv"), Encoding.UTF8))
                foreach (var p in s.ReadToEnd().Split('\n').Select(l => l.TrimEnd('\r').Split('\t')).Where(p => p.Length > 2 && !p[0].StartsWith("#"))) more[p[0]] = p;
            string[] none = { "", "", "" };
            return known = new
            {
                games = Museum.Rows("G").Select(r =>
                {
                    string[] m; if (!more.TryGetValue(r[2], out m)) m = none;
                    var sys = r[5].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                    return new { title = r[1], article = r[2], date = r[3], rank = int.Parse(r[4]), sys, dev = r[6], pub = r[7], genre = m[1], series = m[2], covers = sys.Select(s => Museum.CoverKey(s, r[2])).ToArray() };
                }).ToArray()
            };
        }
    }

    /// A sentence or two about a game: from its store listing, or from the start of its Wikipedia article, asked for once and kept.
    public static class Blurbs
    {
        static readonly object gate = new object();
        static Dictionary<string, string> kept;
        static string File_ { get { return Path.Combine(App.DataDir, "museum", "blurbs.json"); } }

        static string Short(string t)
        {
            t = Regex.Replace(t ?? "", @"\s+", " ").Trim();
            string r = "";
            foreach (Match m in Regex.Matches(t, @".+?[.!?](?=\s+[A-Z""\u201C]|$)|.+$"))
            {
                // Not after an initial or a short form, as in "S. Miyamoto", "Bros. 3" or "Co. Ltd."
                bool half = Regex.IsMatch(r, @"(\b[A-Z]|\bBros|\bvs|\bDr|\bMr|\bMs|\bSt|\bNo|\bCo|\bInc|\bLtd|\bJr|\bVol)\.$");
                if (r != "" && !half && (r.Length > 90 || r.Length + m.Length > 230)) break;
                r = (r + " " + m.Value.Trim()).Trim();
            }
            return r.Length > 300 ? r.Substring(0, r.LastIndexOf(' ', 296)) + "..." : r;
        }

        /// Keys are "s:" and a store id, or "m:" and an article's title.
        public static object[] Get(List<string> keys)
        {
            var res = new Dictionary<string, string>();
            foreach (var k in keys.Where(k => k.StartsWith("s:"))) { bool x; var i = Shop.Find(k.Substring(2), out x); if (i != null) res[k] = Short(i.desc); }
            var articles = keys.Where(k => k.StartsWith("m:")).Select(k => k.Substring(2)).Distinct().ToList();
            List<string> ask; bool may; lock (App.Gate) may = App.Data.autoInfo;
            lock (gate)
            {
                if (kept == null)
                {
                    try { kept = new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.Deserialize<Dictionary<string, string>>(File.ReadAllText(File_, Encoding.UTF8)); } catch (Exception) { }
                    kept = kept ?? new Dictionary<string, string>();
                }
                ask = articles.Where(a => !kept.ContainsKey(a)).ToList();
            }
            if (may && ask.Count > 0)
                try
                {
                    var got = Info.Intros(ask);
                    lock (gate)
                    {
                        foreach (var g in got) kept[g.Key] = Short(g.Value);
                        Directory.CreateDirectory(Path.GetDirectoryName(File_));
                        File.WriteAllText(File_, new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.Serialize(kept), Encoding.UTF8);
                    }
                }
                catch (WebException) { } // offline: the cards do without
                catch (IOException) { }
            lock (gate) foreach (var a in articles) { string t; if (kept.TryGetValue(a, out t)) res["m:" + a] = t; }
            return res.Select(r => (object)new { key = r.Key, text = r.Value }).ToArray();
        }
    }
}
