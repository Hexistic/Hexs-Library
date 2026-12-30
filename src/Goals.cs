// Achievements. What they are is written in achievements.tsv: a new one is a new line there.
// Only something never measured before needs a new entry in Measures below.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;

namespace HexsLibrary
{
    public class Goal { public string id, cat, name, about, how, metric, arg, unit, icon; public int tier; public double target; }

    public static class Goals
    {
        static List<Goal> all;
        public static List<Goal> All
        {
            get
            {
                if (all != null) return all;
                var l = new List<Goal>();
                using (var s = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("achievements.tsv"), Encoding.UTF8))
                    foreach (var line in s.ReadToEnd().Split('\n').Select(x => x.TrimEnd('\r')).Where(x => x != "" && x[0] != '#'))
                    {
                        var p = line.Split('\t');
                        l.Add(new Goal { id = p[0], cat = p[1], tier = int.Parse(p[2]), name = p[3], about = p[4], how = p[5], metric = p[6], arg = p[7], target = double.Parse(p[8], CultureInfo.InvariantCulture), unit = p[9], icon = p[10] });
                    }
                return all = l;
            }
        }

        // ---------- measuring ----------

        /// Everything comes from what is really saved: games, sessions, ratings and collections of the profile in use.
        class Sums
        {
            public Db d;
            public List<Game> shelf, played, done; // shelf: here now and not hidden; the others also count games whose file has gone
            List<DateTime> starts;
            public List<DateTime> Starts
            {
                get
                {
                    if (starts != null) return starts;
                    starts = new List<DateTime>();
                    foreach (var s in d.sessions) { DateTime t; if (DateTime.TryParse(s.start, null, DateTimeStyles.RoundtripKind, out t)) starts.Add(t.ToLocalTime()); }
                    return starts;
                }
            }
            public int Streak()
            {
                int best = 0, run = 0;
                DateTime was = DateTime.MinValue;
                foreach (var day in Starts.Select(t => t.Date).Distinct().OrderBy(t => t)) { run = day == was.AddDays(1) ? run + 1 : 1; best = Math.Max(best, run); was = day; }
                return best;
            }
        }
        static int Year(Game g) { int y; return g.date.Length >= 4 && int.TryParse(g.date.Substring(0, 4), out y) ? y : 0; }

        /// By name, with the extra word from the file for those that take one: consoles, a year.
        static readonly Dictionary<string, Func<Sums, string, double>> Measures = new Dictionary<string, Func<Sums, string, double>>
        {
            { "gamesPlayed", (s, a) => s.played.Count },
            { "hours", (s, a) => s.d.games.Concat(s.d.past).Sum(g => g.seconds) / 3600 },
            { "hoursOneGame", (s, a) => s.d.games.Concat(s.d.past).Select(g => g.seconds).DefaultIfEmpty().Max() / 3600 },
            { "hoursOneSession", (s, a) => s.d.sessions.Select(x => x.seconds).DefaultIfEmpty().Max() / 3600 },
            { "daysPlayed", (s, a) => s.Starts.Select(t => t.Date).Distinct().Count() },
            { "daysInARow", (s, a) => s.Streak() },
            { "nights", (s, a) => s.Starts.Count(t => t.Hour < 4) },
            { "completed", (s, a) => s.done.Count },
            { "perfect", (s, a) => s.done.Count(g => g.status == "full") },
            { "games", (s, a) => s.shelf.Count },
            { "consolesOwned", (s, a) => s.shelf.Select(g => g.sys).Distinct().Count() },
            { "consolesPlayed", (s, a) => s.played.Select(g => g.sys).Distinct().Count() },
            { "playedOn", (s, a) => { var on = a.Split(','); return s.played.Count(g => on.Contains(g.sys)); } },
            { "playedBefore", (s, a) => { int y = int.Parse(a); return s.played.Count(g => Year(g) > 0 && Year(g) < y); } }, // games without a date don't count
            { "decades", (s, a) => s.played.Where(g => Year(g) > 0).Select(g => Year(g) / 10).Distinct().Count() },
            { "genres", (s, a) => s.played.Where(g => g.genre != "").Select(g => g.genre).Distinct().Count() },
            { "collections", (s, a) => s.d.collections.Count(c => c.games.Count > 0) },
            { "wishes", (s, a) => s.d.wishMoved },
            { "ratings", (s, a) => s.d.games.Concat(s.d.past).Count(g => g.rating > 0) },
            { "topRatings", (s, a) => s.d.games.Concat(s.d.past).Count(g => g.rating == 10) },
            { "reviews", (s, a) => s.d.games.Concat(s.d.past).Count(g => g.review != "") },
            { "playlist", (s, a) => s.d.playlists.Select(p => p.tracks.Count).DefaultIfEmpty().Max() },
        };

        static Sums Measure()
        {
            var every = App.Data.games.Concat(App.Data.past).ToList();
            return new Sums { d = App.Data, shelf = App.Data.games.Where(g => !g.hidden).ToList(), played = every.Where(g => g.plays > 0).ToList(), done = every.Where(g => g.status == "done" || g.status == "full").ToList() };
        }

        // ---------- unlocking ----------

        /// Runs with every save, so nothing that counts can slip past. An achievement stays once it is unlocked. Call while holding the gate.
        public static void Check()
        {
            var have = new HashSet<string>(App.Data.won.Select(w => w.id));
            Sums s = null;
            foreach (var g in All.Where(g => !have.Contains(g.id)))
            {
                if (Measures[g.metric](s ?? (s = Measure()), g.arg) < g.target) continue;
                App.Data.won.Add(new Won { id = g.id, at = DateTime.UtcNow.ToString("o") });
                var x = App.Feed("won", null);
                x.title = g.name; x.text = g.how; x.link = g.id;
            }
        }

        public static object Now()
        {
            var s = Measure();
            return All.Select(g =>
            {
                var w = App.Data.won.FirstOrDefault(x => x.id == g.id);
                return new { g.id, g.cat, g.tier, g.name, g.about, g.how, g.unit, g.icon, g.target, value = Math.Round(Math.Min(g.target, Measures[g.metric](s, g.arg)), 2), at = w == null ? "" : w.at };
            }).ToArray();
        }
    }
}
