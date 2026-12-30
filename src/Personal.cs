// Goals people set themselves for a game, how their profile is laid out, and the suggestions they waved away.
// All of it belongs to one profile: Aim lives in Game and Mine, Show and passed live in Db and Person.
using System;
using System.Collections.Generic;
using System.Linq;

namespace HexsLibrary
{
    /// A goal for one game. (Goal, in Goals.cs, is an achievement.)
    public class Aim
    {
        public string id = "", kind = "own", text = "", unit = "", made = "", done = ""; // done: when it was reached, "" while it is open
        public int have, want;                                                            // want: 0 for a goal that is simply done or not
    }

    /// One section of the profile, in the order they appear.
    public class Show
    {
        public string id = "", style = "";
        public bool on = true, half;
        public int n = 10;
        public List<string> picks = new List<string>(); // games chosen by hand, for the sections that take them
    }

    public static class Personal
    {
        public static readonly string[] AimKinds = { "story", "side", "collect", "achieve", "milestone", "difficulty", "own" };
        public static readonly string[] Sections = { "facts", "featured", "favs", "best", "recent", "finished", "won", "stats", "time", "consoles", "reviews", "milestones", "goals", "activity", "days", "cast" };
        public static readonly string[] Styles = { "", "row", "grid", "list", "chart", "numbers" };

        /// Drops what can't be used from a list that was edited by hand or comes from another version.
        public static List<Aim> Clean(List<Aim> l) { return (l ?? new List<Aim>()).Where(x => x != null && !string.IsNullOrEmpty(x.id) && !string.IsNullOrEmpty(x.text)).ToList(); }
        public static List<Show> Clean(List<Show> l)
        {
            l = (l ?? new List<Show>()).Where(s => s != null && Sections.Contains(s.id)).GroupBy(s => s.id).Select(g => g.First()).ToList();
            foreach (var s in l) { s.picks = s.picks ?? new List<string>(); s.style = s.style ?? ""; }
            return l;
        }
    }

    public static partial class App
    {
        static Aim FindAim(Game g, string id)
        {
            var x = g.aims.FirstOrDefault(m => m.id == id);
            if (x == null) throw new UserError("That goal no longer exists.");
            return x;
        }

        /// Reaching a goal goes in the activity feed; taking it back takes the line out again.
        static void Reach(Game g, Aim m, bool yes)
        {
            if (yes == (m.done != "")) return;
            m.done = yes ? DateTime.UtcNow.ToString("o") : "";
            if (yes) { var x = Feed("aim", g); x.text = m.text; x.link = m.id; }
            else if (Data.feed.RemoveAll(x => x.kind == "aim" && x.link == m.id) > 0) Data.feedV++;
        }

        static object PersonalApi(string name, Dictionary<string, object> a)
        {
            switch (name)
            {
                case "aimsave":
                    {
                        var g = Find(Str(a, "game"));
                        string id = Str(a, "id") ?? "", text = Cut(Str(a, "text"), 160), kind = Str(a, "kind") ?? "own", unit = Cut(Str(a, "unit"), 30);
                        int want = (Str(a, "want") ?? "").Trim() == "" ? 0 : Num(a, "want", 0, 1000000), have = (Str(a, "have") ?? "").Trim() == "" ? 0 : Num(a, "have", 0, 1000000);
                        if (text == "") throw new UserError("Write what the goal is.");
                        if (!Personal.AimKinds.Contains(kind)) kind = "own";
                        lock (Gate)
                        {
                            if (g.aims.Any(m => m.id != id && m.done == "" && m.text.Equals(text, StringComparison.CurrentCultureIgnoreCase))) throw new UserError("You already have that goal for this game.");
                            var x = id == "" ? null : FindAim(g, id);
                            if (x == null)
                            {
                                if (g.aims.Count >= 100) throw new UserError("That's 100 goals for one game. Delete some first.");
                                g.aims.Add(x = new Aim { id = Guid.NewGuid().ToString("N").Substring(0, 12), made = DateTime.UtcNow.ToString("o") });
                            }
                            bool counted = x.want != want || x.have != Math.Min(have, want);
                            x.text = text; x.kind = kind; x.unit = want > 0 ? unit : ""; x.want = want; x.have = Math.Min(have, want);
                            if (want > 0 && counted) Reach(g, x, x.have >= want); // a new count decides again whether it is reached
                            foreach (var line in Data.feed.Where(f => f.kind == "aim" && f.link == x.id)) { line.text = text; Data.feedV++; }
                        }
                        Save();
                        return State();
                    }
                case "aimset":
                    {
                        var g = Find(Str(a, "game"));
                        lock (Gate)
                        {
                            var x = FindAim(g, Str(a, "id"));
                            if (a.ContainsKey("have") && x.want > 0) { x.have = Num(a, "have", 0, x.want); Reach(g, x, x.have >= x.want); }
                            if (a.ContainsKey("done"))
                            {
                                bool yes = Str(a, "done") == "True";
                                if (yes) x.have = x.want; else if (x.want > 0 && x.have >= x.want) x.have = x.want - 1; // open again, so not all there yet
                                Reach(g, x, yes);
                            }
                        }
                        Save();
                        return State();
                    }
                case "aimdrop":
                    {
                        var g = Find(Str(a, "game"));
                        lock (Gate) { var x = FindAim(g, Str(a, "id")); g.aims.Remove(x); if (Data.feed.RemoveAll(f => f.kind == "aim" && f.link == x.id) > 0) Data.feedV++; }
                        Save();
                        return State();
                    }

                // ----- suggestions that aren't wanted -----
                case "pass":
                    lock (Gate)
                    {
                        string key = Cut(Str(a, "key"), 240);
                        if (key == "") throw new UserError("Unknown request.");
                        Data.passed.Remove(key); Data.passed.Add(key);
                        if (Data.passed.Count > 3000) Data.passed.RemoveRange(0, Data.passed.Count - 3000);
                    }
                    Save();
                    return State();
                case "unpass":
                    lock (Gate) { string key = Str(a, "key") ?? ""; if (key == "") Data.passed.Clear(); else Data.passed.Remove(key); }
                    Save();
                    return State();
                case "known": return Picks.Known();
                case "blurbs": return new { list = Blurbs.Get(Strings(a, "keys").Take(60).ToList()) };
            }
            return null;
        }

        /// How the profile is laid out, as the Customize panel sends it. No list at all leaves it as it was; an empty one is the original layout.
        static void SaveShows(Dictionary<string, object> a)
        {
            object v;
            if (!a.TryGetValue("shows", out v) || v == null) return;
            var l = new List<Show>();
            foreach (var o in ((System.Collections.IEnumerable)v).OfType<Dictionary<string, object>>())
            {
                string id = Str(o, "id"), style = Str(o, "style") ?? "";
                if (!Personal.Sections.Contains(id) || l.Any(s => s.id == id)) continue;
                l.Add(new Show { id = id, on = Str(o, "on") == "True", half = Str(o, "half") == "True", style = Personal.Styles.Contains(style) ? style : "", n = Num(o, "n", 1, 30), picks = Strings(o, "picks").Where(i => i.Length == 16).Distinct().Take(30).ToList() });
            }
            Data.shows = l;
        }
    }
}
