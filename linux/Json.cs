// .NET for Linux doesn't have the JSON reader and writer that this program uses on Windows. This one behaves the same, so libraries can move between the two.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Web;

namespace System.Web.Script.Serialization
{
    public class JavaScriptSerializer
    {
        public int MaxJsonLength = 2097152, RecursionLimit = 100;
        static readonly CultureInfo Plain = CultureInfo.InvariantCulture;
        static readonly DateTime Epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        // ---------- writing ----------

        public string Serialize(object o)
        {
            var b = new StringBuilder();
            Write(b, o, 0);
            if (b.Length > MaxJsonLength) throw new InvalidOperationException("The JSON is longer than allowed.");
            return b.ToString();
        }

        class Member { public string Name; public FieldInfo F; public PropertyInfo P; public Type Type { get { return F != null ? F.FieldType : P.PropertyType; } } public object Get(object o) { return F != null ? F.GetValue(o) : P.GetValue(o, null); } public void Set(object o, object v) { if (F != null) F.SetValue(o, v); else if (P.CanWrite) P.SetValue(o, v, null); } }
        static readonly Dictionary<Type, Member[]> members = new Dictionary<Type, Member[]>();
        static Member[] Of(Type t)
        {
            lock (members)
            {
                Member[] m;
                if (members.TryGetValue(t, out m)) return m;
                const BindingFlags open = BindingFlags.Public | BindingFlags.Instance;
                return members[t] = t.GetFields(open).Select(f => new Member { Name = f.Name, F = f }).Concat(t.GetProperties(open).Where(p => p.CanRead && p.GetGetMethod() != null && p.GetIndexParameters().Length == 0).Select(p => new Member { Name = p.Name, P = p })).ToArray();
            }
        }

        static void Text(StringBuilder b, string s) { b.Append('"').Append(HttpUtility.JavaScriptStringEncode(s)).Append('"'); }

        void Write(StringBuilder b, object o, int deep)
        {
            if (deep > RecursionLimit) throw new ArgumentException("The JSON is nested too deeply.");
            if (o == null || o is DBNull) { b.Append("null"); return; }
            if (o is string) { Text(b, (string)o); return; }
            if (o is char) { if ((char)o == '\0') b.Append("null"); else Text(b, o.ToString()); return; }
            if (o is bool) { b.Append((bool)o ? "true" : "false"); return; }
            if (o is DateTime) { b.Append("\"\\/Date(").Append((((DateTime)o).ToUniversalTime().Ticks - Epoch.Ticks) / 10000).Append(")\\/\""); return; }
            if (o is DateTimeOffset) { Write(b, ((DateTimeOffset)o).UtcDateTime, deep); return; }
            if (o is Guid) { Text(b, o.ToString()); return; }
            if (o is Uri) { Text(b, ((Uri)o).GetComponents(UriComponents.SerializationInfoString, UriFormat.UriEscaped)); return; }
            if (o is double) { b.Append(((double)o).ToString("r", Plain)); return; }
            if (o is float) { b.Append(((float)o).ToString("r", Plain)); return; }
            var t = o.GetType();
            if (t.IsEnum) { b.Append(Convert.ToString(Convert.ChangeType(o, Enum.GetUnderlyingType(t), Plain), Plain)); return; }
            if (t.IsPrimitive || o is decimal) { b.Append(Convert.ToString(o, Plain)); return; }
            var d = o as IDictionary; bool first = true;
            if (d != null)
            {
                b.Append('{');
                foreach (DictionaryEntry e in d)
                {
                    if (!(e.Key is string)) throw new ArgumentException("Only text can be a key.");
                    if (!first) b.Append(','); first = false;
                    Text(b, (string)e.Key); b.Append(':'); Write(b, e.Value, deep + 1);
                }
                b.Append('}'); return;
            }
            var l = o as IEnumerable;
            if (l != null) { b.Append('['); foreach (var x in l) { if (!first) b.Append(','); first = false; Write(b, x, deep + 1); } b.Append(']'); return; }
            b.Append('{');
            foreach (var m in Of(t)) { if (!first) b.Append(','); first = false; Text(b, m.Name); b.Append(':'); Write(b, m.Get(o), deep + 1); }
            b.Append('}');
        }

        // ---------- reading ----------

        public T Deserialize<T>(string s) { object v = Parse(s); return v == null && default(T) != null ? throw new InvalidOperationException("Nothing can't be a " + typeof(T).Name + ".") : (T)To(v, typeof(T)); }
        public object DeserializeObject(string s) { return To(Parse(s), typeof(object)); }

        object Parse(string s)
        {
            if (s == null) throw new ArgumentNullException("input");
            if (s.Length > MaxJsonLength) throw new ArgumentException("The JSON is longer than allowed.");
            var r = new Reader { s = s, most = RecursionLimit };
            object v = r.Value(1);
            r.Space();
            if (r.at < s.Length) throw r.Bad();
            return v;
        }

        class Reader
        {
            public string s; public int at, most;
            public Exception Bad() { return new ArgumentException("Invalid JSON at character " + at + "."); }
            public void Space() { while (at < s.Length && char.IsWhiteSpace(s[at])) at++; }

            public object Value(int deep)
            {
                if (deep > most) throw new ArgumentException("The JSON is nested too deeply.");
                Space();
                if (at >= s.Length) { if (deep == 1) return null; throw Bad(); }
                char c = s[at];
                if (c == '{')
                {
                    var d = new Dictionary<string, object>(); at++; Space();
                    if (at < s.Length && s[at] == '}') { at++; return d; }
                    while (true)
                    {
                        Space(); if (at >= s.Length) throw Bad();
                        string k = s[at] == '"' || s[at] == '\'' ? Quoted() : Word();
                        if (k == "") throw Bad();
                        Space(); if (at >= s.Length || s[at] != ':') throw Bad(); at++;
                        d[k] = Value(deep + 1);
                        Space(); if (at >= s.Length) throw Bad();
                        if (s[at] == ',') { at++; continue; }
                        if (s[at] == '}') { at++; return d; }
                        throw Bad();
                    }
                }
                if (c == '[')
                {
                    var l = new ArrayList(); at++; Space();
                    if (at < s.Length && s[at] == ']') { at++; return l; }
                    while (true)
                    {
                        l.Add(Value(deep + 1));
                        Space(); if (at >= s.Length) throw Bad();
                        if (s[at] == ',') { at++; continue; }
                        if (s[at] == ']') { at++; return l; }
                        throw Bad();
                    }
                }
                if (c == '"' || c == '\'')
                {
                    int from = at; string t = Quoted();
                    // Dates are written as "\/Date(123)\/", and only that exact spelling is one.
                    if (string.CompareOrdinal(s, from + 1, "\\/Date(", 0, 7) == 0 && t.EndsWith(")/")) { long ms; if (long.TryParse(t.Substring(6, t.Length - 8), NumberStyles.AllowLeadingSign, Plain, out ms)) return new DateTime(ms * 10000 + Epoch.Ticks, DateTimeKind.Utc); }
                    return t;
                }
                string w = Word();
                if (w == "null") return null; if (w == "true") return true; if (w == "false") return false;
                if (w == "") throw Bad();
                if (w.IndexOf('e') < 0 && w.IndexOf('E') < 0)
                {
                    int i; long n; decimal m;
                    if (w.IndexOf('.') < 0) { if (int.TryParse(w, NumberStyles.Integer, Plain, out i)) return i; if (long.TryParse(w, NumberStyles.Integer, Plain, out n)) return n; }
                    if (decimal.TryParse(w, NumberStyles.Number, Plain, out m)) return m;
                }
                double x;
                if (double.TryParse(w, NumberStyles.Float, Plain, out x) && !double.IsInfinity(x)) return x;
                throw Bad();
            }

            string Word() { int from = at; while (at < s.Length && (char.IsLetterOrDigit(s[at]) || s[at] == '.' || s[at] == '-' || s[at] == '_' || s[at] == '+' || s[at] == '$')) at++; return s.Substring(from, at - from); }

            string Quoted()
            {
                char end = s[at++]; var b = new StringBuilder();
                while (true)
                {
                    if (at >= s.Length) throw Bad();
                    char c = s[at++];
                    if (c == end) return b.ToString();
                    if (c != '\\') { b.Append(c); continue; }
                    if (at >= s.Length) throw Bad();
                    c = s[at++];
                    switch (c)
                    {
                        case '"': case '\'': case '/': case '\\': b.Append(c); break;
                        case 'b': b.Append('\b'); break;
                        case 'f': b.Append('\f'); break;
                        case 'n': b.Append('\n'); break;
                        case 'r': b.Append('\r'); break;
                        case 't': b.Append('\t'); break;
                        case 'u':
                            int code;
                            if (at + 4 > s.Length || !int.TryParse(s.Substring(at, 4), NumberStyles.AllowHexSpecifier, Plain, out code)) throw Bad();
                            b.Append((char)code); at += 4; break;
                        default: throw Bad();
                    }
                }
            }
        }

        // ---------- turning what was read into what was asked for ----------

        static object To(object o, Type t)
        {
            if (t == null) return o;
            if (o == null)
            {
                if (t == typeof(char)) return '\0';
                if (t.IsValueType && Nullable.GetUnderlyingType(t) == null) throw new InvalidOperationException("Nothing can't be a " + t.Name + ".");
                return null;
            }
            var d = o as Dictionary<string, object>;
            if (d != null)
            {
                if (t != typeof(object) && t.IsAssignableFrom(typeof(Dictionary<string, object>))) return d;
                if (t.IsGenericType && typeof(IDictionary).IsAssignableFrom(t) || t.IsGenericType && t.GetGenericTypeDefinition() == typeof(IDictionary<,>))
                {
                    var a = t.GetGenericArguments();
                    if (a[0] != typeof(string) && a[0] != typeof(object)) throw new InvalidOperationException("Only text can be a key.");
                    var to = (IDictionary)Activator.CreateInstance(t.IsInterface ? typeof(Dictionary<,>).MakeGenericType(a) : t);
                    foreach (var k in d) to[k.Key] = To(k.Value, a[1]);
                    return to;
                }
                if (t == typeof(object)) { foreach (var k in d.Keys.ToList()) d[k] = To(d[k], typeof(object)); return d; }
                if (t.IsAbstract || t.IsPrimitive || t == typeof(string) || typeof(IEnumerable).IsAssignableFrom(t)) throw new InvalidOperationException("An object can't be a " + t.Name + ".");
                object made = Activator.CreateInstance(t);
                foreach (var k in d)
                {
                    // Properties come before fields, and capitals don't matter.
                    var m = Of(t).Where(x => x.Name.Equals(k.Key, StringComparison.OrdinalIgnoreCase)).OrderBy(x => x.P != null ? 0 : 1).FirstOrDefault();
                    if (m != null) m.Set(made, To(k.Value, m.Type));
                }
                return made;
            }
            var l = o as ArrayList;
            if (l != null)
            {
                if (t == typeof(object)) t = typeof(object[]);
                if (t.IsAssignableFrom(typeof(ArrayList))) return l;
                if (t.IsArray) { var e = t.GetElementType(); var to = Array.CreateInstance(e, l.Count); for (int i = 0; i < l.Count; i++) to.SetValue(To(l[i], e), i); return to; }
                if (t.IsGenericType && t.GetGenericArguments().Length == 1)
                {
                    var e = t.GetGenericArguments()[0]; var list = typeof(List<>).MakeGenericType(e);
                    if (t.IsAssignableFrom(list)) { var to = (IList)Activator.CreateInstance(list); foreach (var x in l) to.Add(To(x, e)); return to; }
                    var made = Activator.CreateInstance(t); var add = t.GetMethod("Add", new[] { e });
                    if (add != null) { foreach (var x in l) add.Invoke(made, new[] { To(x, e) }); return made; }
                }
                throw new InvalidOperationException("A list can't be a " + t.Name + ".");
            }
            if (t.IsInstanceOfType(o)) return o;
            t = Nullable.GetUnderlyingType(t) ?? t;
            if (t.IsInstanceOfType(o)) return o;
            if (t.IsEnum) return o is string ? Enum.Parse(t, (string)o, true) : Enum.ToObject(t, o);
            if (t == typeof(string)) return Convert.ToString(o, Plain);
            if (t == typeof(Guid)) return new Guid(o.ToString());
            if (t == typeof(Uri)) return new Uri(o.ToString(), UriKind.RelativeOrAbsolute);
            if (t == typeof(DateTime) && o is string) return DateTime.Parse((string)o, Plain);
            // As on Windows, a fraction is never quietly rounded, and a number is no yes or no.
            if ((o is decimal || o is double) && (t == typeof(int) || t == typeof(long) || t == typeof(short) || t == typeof(byte) || t == typeof(uint) || t == typeof(ulong)) || t == typeof(bool) && !(o is string)) throw new InvalidOperationException("“" + o + "” can't be a " + t.Name + ".");
            try { return Convert.ChangeType(o, t, Plain); }
            catch (Exception e) { if (e is FormatException || e is InvalidCastException || e is OverflowException) throw new InvalidOperationException("“" + o + "” can't be a " + t.Name + "."); throw; }
        }
    }
}
