// What the roulette remembers: its filters and settings, games left out, and past results.
// The window picks the game; nothing is recorded here unless it is really in the library.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace HexsLibrary
{
    public class Spin { public string id, game, title, sys, sysName, at; public bool played; }

    public class Wheel
    {
        public List<string> sys = new List<string>();  // consoles that may come up; empty for all
        public List<string> skip = new List<string>(); // games left out by hand
        public string q = "", genre = "", from = "", to = "", status = "", fav = "", show = "cover";
        public bool never, fresh, noDone, noRepeat, noNeed = true, sound = true;
    }

    public static partial class App
    {
        static readonly List<string> Picked = new List<string>(); // since the app was opened, or since the last reset

        static object RouletteApi(string name, Dictionary<string, object> a)
        {
            switch (name)
            {
                case "wheelset":
                    lock (Gate)
                    {
                        var w = Data.wheel;
                        Func<string, string[], string> one = (k, ok) => { string v = Str(a, k) ?? ""; if (!ok.Contains(v)) throw new UserError("That setting couldn't be read."); return v; };
                        Func<string, string> year = k => { string v = Str(a, k) ?? ""; if (!Regex.IsMatch(v, @"^(\d{4})?\z")) throw new UserError("That year couldn't be read."); return v; };
                        if (a.ContainsKey("sys")) w.sys = Strings(a, "sys").Where(s => s == "other" || Systems.Get(s) != null).Distinct().ToList();
                        if (a.ContainsKey("q")) w.q = Cut(Str(a, "q"), 80);
                        if (a.ContainsKey("genre")) w.genre = Cut(Str(a, "genre"), 60);
                        if (a.ContainsKey("from")) w.from = year("from");
                        if (a.ContainsKey("to")) w.to = year("to");
                        if (a.ContainsKey("status")) w.status = one("status", new[] { "", "new", "playing", "done", "full" });
                        if (a.ContainsKey("fav")) w.fav = one("fav", new[] { "", "only", "no" });
                        if (a.ContainsKey("show")) w.show = one("show", new[] { "cover", "title" });
                        if (a.ContainsKey("never")) w.never = Str(a, "never") == "True";
                        if (a.ContainsKey("fresh")) w.fresh = Str(a, "fresh") == "True";
                        if (a.ContainsKey("noDone")) w.noDone = Str(a, "noDone") == "True";
                        if (a.ContainsKey("noRepeat")) w.noRepeat = Str(a, "noRepeat") == "True";
                        if (a.ContainsKey("noNeed")) w.noNeed = Str(a, "noNeed") == "True";
                        if (a.ContainsKey("sound")) w.sound = Str(a, "sound") == "True";
                    }
                    Save();
                    return State();
                case "wheelskip":
                    lock (Gate)
                    {
                        bool on = Str(a, "on") == "True";
                        foreach (var id in Strings(a, "games"))
                            if (!on) Data.wheel.skip.Remove(id); else if (!Data.wheel.skip.Contains(id) && Data.games.Any(g => g.id == id)) Data.wheel.skip.Add(id);
                    }
                    Save();
                    return State();
                case "wheelreset":
                    lock (Gate)
                    {
                        Data.wheel.skip.Clear(); Picked.Clear();
                        Data.wheel.noDone = Data.wheel.noRepeat = false; Data.wheel.noNeed = true;
                    }
                    Save();
                    return State();
                case "spin":
                    {
                        var g = Find(Str(a, "id"));
                        lock (Gate)
                        {
                            if (g.hidden) throw new UserError(g.title + " is hidden, so it can't come up.");
                            Data.spins.Add(new Spin { id = Guid.NewGuid().ToString("N").Substring(0, 12), game = g.id, title = g.title, sys = g.sys, sysName = g.sysName, at = DateTime.UtcNow.ToString("o") });
                            if (Data.spins.Count > 1000) Data.spins.RemoveRange(0, Data.spins.Count - 1000);
                            if (!Picked.Contains(g.id)) Picked.Add(g.id);
                            Data.histV++;
                        }
                        Save();
                        return State();
                    }
                case "clearspins":
                    lock (Gate) { Data.spins.Clear(); Data.histV++; }
                    Save();
                    return State();
            }
            return null;
        }

        /// A game started within a day of coming up counts as the wheel's doing, wherever Play was pressed.
        static void SpinPlayed(string game)
        {
            lock (Gate)
            {
                var s = Data.spins.LastOrDefault(x => x.game == game);
                if (s == null || s.played || string.CompareOrdinal(s.at, DateTime.UtcNow.AddDays(-1).ToString("o")) < 0) return;
                s.played = true;
                Data.histV++;
            }
            Save();
        }
    }
}
