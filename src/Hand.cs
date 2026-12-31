// What a profile chose for Handheld Mode. The mode itself lives in the window (ui/hand.js) and shows the same library as everything else.
using System;
using System.Collections.Generic;
using System.Linq;

namespace HexsLibrary
{
    public class Hand
    {
        public bool start, full;                       // open in it; in full screen
        public string look = "light", size = "normal"; // light, still or full; normal or large
        public string pad = "";                        // which names the buttons have: "" to go by the controller
        public Dictionary<string, int> map = new Dictionary<string, int>(); // buttons that aren't the usual ones, by what they do

        public static readonly string[] Does = { "select", "back", "play", "fav", "prev", "next", "less", "more", "menu", "search", "up", "down", "left", "right", "home" };
        public static Hand Clean(Hand h)
        {
            h = h ?? new Hand();
            h.look = h.look ?? "light"; h.size = h.size ?? "normal"; h.pad = h.pad ?? "";
            h.map = (h.map ?? new Dictionary<string, int>()).Where(p => Does.Contains(p.Key) && p.Value >= 0 && p.Value < 32).ToDictionary(p => p.Key, p => p.Value);
            return h;
        }
    }

    public static partial class App
    {
        static object HandApi(string name, Dictionary<string, object> a)
        {
            if (name != "handsave") return null;
            string look = Str(a, "look"), size = Str(a, "size"), pad = Str(a, "pad"); object m; Dictionary<string, int> map = null;
            if (look != null && !new[] { "light", "still", "full" }.Contains(look) || size != null && !new[] { "normal", "large" }.Contains(size) || pad != null && !new[] { "", "xbox", "ps", "nin" }.Contains(pad)) throw new UserError("Unknown request.");
            if (a.TryGetValue("map", out m) && m is Dictionary<string, object>)
            {
                map = new Dictionary<string, int>();
                foreach (var p in (Dictionary<string, object>)m) { int n; if (Hand.Does.Contains(p.Key) && p.Value != null && int.TryParse(p.Value.ToString(), out n) && n >= 0 && n < 32) map[p.Key] = n; }
            }
            lock (Gate)
            {
                var h = Data.hand;
                if (a.ContainsKey("start")) { h.start = Str(a, "start") == "True"; if (h.start) Data.big.start = false; }
                if (a.ContainsKey("full")) h.full = Str(a, "full") == "True";
                if (look != null) h.look = look;
                if (size != null) h.size = size;
                if (pad != null) h.pad = pad;
                if (map != null) h.map = map;
            }
            Save();
            return State();
        }
    }
}
