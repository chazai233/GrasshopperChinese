using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Text.RegularExpressions;

namespace GrasshopperChinese
{
    public static class NativeTools
    {
        static readonly HashSet<string> names = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        { "Grasshopper", "CurveComponents", "FieldComponents", "MathComponents", "SurfaceComponents", "TriangulationComponents", "VectorComponents", "XformComponents", "IOComponents", "ScriptComponents", "RhinoCodePluginGH", "Kangaroo2Component", "GalapagosComponents", "GhPython" };
        public static bool Contains(string assemblyName) { return names.Contains(assemblyName); }
    }
    public sealed class Catalog
    {
        [DataContract]
        public sealed class ExportEntry
        {
            [DataMember] public string Guid, Name, Category, Description, Translation, DescriptionTranslation, Error;
            [DataMember] public List<string> Inputs = new List<string>();
            [DataMember] public List<string> Outputs = new List<string>();
        }
        [DataContract]
        public sealed class Entry
        {
            [DataMember(Name = "name")] public string Name;
            [DataMember(Name = "category")] public string Category;
            [DataMember(Name = "translation")] public string Translation;
        }
        readonly Dictionary<string, string> entries = new Dictionary<string, string>(StringComparer.Ordinal);
        public int Count { get { return entries.Count; } }
        static string Key(string name, string category) { return (category ?? "") + "\u001f" + name; }
        public static Catalog Parse(string json)
        {
            try
            {
                var result = new Catalog();
                using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(json)))
                {
                    var rows = (Entry[])new DataContractJsonSerializer(typeof(Entry[])).ReadObject(stream);
                    if (rows == null) throw new ArgumentException("Language pack must be an array.");
                    foreach (var row in rows)
                    {
                        if (row == null || string.IsNullOrWhiteSpace(row.Name) || string.IsNullOrWhiteSpace(row.Translation))
                            throw new ArgumentException("Every entry requires a name and translation.");
                        result.entries.Add(Key(row.Name, row.Category), row.Translation);
                    }
                }
                return result;
            }
            catch (Exception e) { throw new ArgumentException("Invalid language pack: " + e.Message, e); }
        }
        public string Find(string name, string category)
        {
            string text;
            if (entries.TryGetValue(Key(name, category), out text) || entries.TryGetValue(Key(name, null), out text)) return text;
            return null;
        }
    }

    // Grasshopper composes tooltip titles and data states around translatable words.
    // translate returns null for unknown text; data listed below the state line is kept.
    public static class TooltipText
    {
        public static string Title(string title, Func<string, string> translate)
        {
            if (string.IsNullOrEmpty(title)) return null;
            var whole = translate(title);
            if (whole != null) return whole;
            var match = Regex.Match(title, @"^(.+?)( \(.*\))?( as list| as tree)?$");
            if (!match.Success) return null;
            var name = translate(match.Groups[1].Value);
            if (name == null) return null;
            var mode = match.Groups[3].Value;
            return name + match.Groups[2].Value + (mode == " as list" ? "（列表）" : mode == " as tree" ? "（树形）" : "");
        }

        public static string State(string state, Func<string, string> translate)
        {
            if (string.IsNullOrEmpty(state)) return null;
            var whole = translate(state);
            if (whole != null) return whole;
            int end = state.IndexOfAny(new[] { '\r', '\n' });
            string first = end < 0 ? state : state.Substring(0, end), rest = end < 0 ? "" : state.Substring(end);
            var line = first.TrimEnd('\u2026', '.', ' ');
            Match match;
            if ((match = Regex.Match(line, @"^Empty (.+) parameter$")).Success)
                return "空的“" + (translate(match.Groups[1].Value) ?? match.Groups[1].Value) + "”参数" + rest;
            if ((match = Regex.Match(line, @"^(One|\d+) locally defined values?$")).Success)
                return Count(match.Groups[1].Value) + " 个本地定义值" + rest;
            if ((match = Regex.Match(line, @"^(No|\d+) values? inherited from (\d+) sources?$")).Success)
                return "从 " + match.Groups[2].Value + " 个来源继承了 " + Count(match.Groups[1].Value) + " 个值" + rest;
            if ((match = Regex.Match(line, @"^(Insert an|Remove the) (input|output) parameter at index (\d+)$")).Success)
                return "在索引 " + match.Groups[3].Value + (match.Groups[1].Value == "Insert an" ? " 处插入" : " 处移除") +
                    (match.Groups[2].Value == "input" ? "输入端" : "输出端") + "参数" + rest;
            return null;
        }

        static string Count(string value) { return value == "One" ? "1" : value == "No" ? "0" : value; }
    }

    public sealed class TextScope : IDisposable
    {
        readonly Action<string> setter;
        readonly string original;
        bool disposed;
        public TextScope(Func<string> get, Action<string> set, string replacement)
        { original = get(); setter = set; setter(replacement); }
        public void Dispose() { if (!disposed) { setter(original); disposed = true; } }
    }

    public static class DisplayText
    {
        public static string Nickname(string current, string original, string translated)
        { return current == original ? translated : current; }
    }
}
