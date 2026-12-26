using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace GrasshopperChinese
{
    // Exact-English replacement for window text that Grasshopper creates on demand:
    // context menus, toolbar tooltips, dialogs and tooltips. User input is never touched.
    public sealed class UiTranslator
    {
        delegate bool EnumProc(IntPtr window, IntPtr data);
        [DllImport("user32.dll")] static extern bool EnumThreadWindows(uint thread, EnumProc callback, IntPtr data);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr window);
        [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();

        readonly Dictionary<string, string> words = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        readonly HashSet<string> translated = new HashSet<string>(StringComparer.Ordinal);
        public int Count { get { return words.Count; } }

        // Grasshopper reads these menu captions back to decide what was clicked.
        static readonly HashSet<string> readBack = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        { "True", "False", "Shortest list", "Longest list", "Cross reference" };

        static bool Ours(Control window)
        {
            if (window is ToolStripDropDown) return true;
            var assembly = window.GetType().Assembly.GetName().Name;
            return NativeTools.Contains(assembly) || assembly.StartsWith("Galapagos", StringComparison.Ordinal);
        }

        static string Normalize(string text)
        {
            text = text.Replace("&&", "\u0001").Replace("&", "").Replace('\u0001', '&');
            return Regex.Replace(text, @"\s+", " ").Trim().TrimEnd('.', '\u2026', ':', ' ');
        }

        public void Add(string english, string chinese)
        {
            var key = Normalize(english);
            if (key.Length == 0 || words.ContainsKey(key)) return;
            words.Add(key, chinese);
            translated.Add(chinese);
        }

        public void Load(string json)
        {
            var serializer = new System.Runtime.Serialization.Json.DataContractJsonSerializer(typeof(Catalog.Entry[]));
            using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(json)))
                foreach (var row in (Catalog.Entry[])serializer.ReadObject(stream)) Add(row.Name, row.Translation);
        }

        // Returns null when there is nothing to change.
        public string Translate(string english, bool bilingual)
        {
            if (string.IsNullOrEmpty(english) || translated.Contains(english)) return null;
            string chinese;
            if (!words.TryGetValue(Normalize(english), out chinese)) return null;
            var trimmed = english.TrimEnd();
            string tail = trimmed.EndsWith("...") ? "..." : trimmed.EndsWith("\u2026") ? "\u2026" : trimmed.EndsWith(":") ? "\uFF1A" : "";
            chinese = chinese.TrimEnd('\uFF1A', ':') + tail;
            var result = bilingual ? chinese + " \u00B7 " + Normalize(english) : chinese;
            translated.Add(result);
            return result;
        }

        readonly Dictionary<object, KeyValuePair<string, string>> changes = new Dictionary<object, KeyValuePair<string, string>>();
        readonly Dictionary<object, Action<string>> setters = new Dictionary<object, Action<string>>();

        void Apply(object key, string current, Action<string> set, bool bilingual)
        {
            var result = Translate(current, bilingual);
            if (result == null) return;
            changes[key] = new KeyValuePair<string, string>(current, result);
            setters[key] = set;
            set(result);
        }

        public void Restore()
        {
            foreach (var pair in changes)
            {
                try { setters[pair.Key](pair.Value.Key); }
                catch (ObjectDisposedException) { }
            }
            changes.Clear();
            setters.Clear();
        }

        public void Scan(bool bilingual)
        {
            EnumThreadWindows(GetCurrentThreadId(), (window, data) =>
            {
                if (IsWindowVisible(window))
                {
                    var control = Control.FromHandle(window);
                    // Rhino shares this thread; leave its own windows alone.
                    if (control != null && Ours(control)) Walk(control, bilingual);
                }
                return true;
            }, IntPtr.Zero);
        }

        public void Walk(Control control, bool bilingual)
        {
            if (control is TextBoxBase || control is ComboBox || control is UpDownBase) return;
            var strip = control as ToolStrip;
            if (strip != null) Items(strip.Items, bilingual);
            // Panel contents, object nicknames and list data belong to the user; only captions are replaced.
            else if (control is Label || control is ButtonBase || control is GroupBox || control is Form || control is TabPage)
                Apply(control, control.Text, value => control.Text = value, bilingual);
            if (control.ContextMenuStrip != null) Items(control.ContextMenuStrip.Items, bilingual);
            foreach (Control child in control.Controls) Walk(child, bilingual);
        }

        void Items(ToolStripItemCollection items, bool bilingual)
        {
            foreach (ToolStripItem item in items)
            {
                if (item.Name == "GrasshopperChineseMenu") continue;
                var current = item;
                if (!(current is ToolStripTextBox) && !(current is ToolStripComboBox) && !readBack.Contains(current.Text ?? ""))
                    Apply(current, current.Text, value => current.Text = value, bilingual);
                if (!string.IsNullOrEmpty(current.ToolTipText))
                    Apply(Tuple.Create(current, "tip"), current.ToolTipText, value => current.ToolTipText = value, bilingual);
                var host = current as ToolStripControlHost;
                if (host != null && host.Control != null) Walk(host.Control, bilingual);
                var parent = current as ToolStripDropDownItem;
                if (parent != null && parent.HasDropDownItems) Items(parent.DropDownItems, bilingual);
            }
        }
    }
}
