// UI entry point adapted from MultilingualGH Menu.cs (MIT, Victor Lin).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using Grasshopper;
using Grasshopper.GUI;
using Grasshopper.GUI.Canvas;
using Grasshopper.GUI.Ribbon;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Attributes;

[assembly: AssemblyTitle("GrasshopperChinese")]
[assembly: AssemblyVersion("0.3.0.0")]
[assembly: AssemblyFileVersion("0.3.0.0")]

namespace GrasshopperChinese
{
    public sealed class PluginInfo : GH_AssemblyInfo
    {
        public override string Name { get { return "GrasshopperChinese"; } }
        public override string Description { get { return "Grasshopper 简体中文界面预览版"; } }
        public override Guid Id { get { return new Guid("531059ef-a238-48c3-ac68-6827ab8fd66f"); } }
        public override string AuthorName { get { return "GrasshopperChinese contributors"; } }
        public override string AuthorContact { get { return ""; } }
        public override Bitmap Icon { get { return null; } }
    }

    public sealed class Loader : GH_AssemblyPriority
    {
        public override GH_LoadingInstruction PriorityLoad()
        {
            if (Rhino.RhinoApp.ExeVersion != 8) return GH_LoadingInstruction.Abort;
            Instances.CanvasCreated += Runtime.Attach;
            if (Instances.ActiveCanvas != null) Runtime.Attach(Instances.ActiveCanvas);
            return GH_LoadingInstruction.Proceed;
        }
    }

    internal sealed class OriginalDescription
    {
        internal IGH_ObjectProxy Proxy;
        internal string Name, Nickname, Category, Description;
    }

    internal static class Runtime
    {
        internal static bool Enabled = true;
        internal static bool Bilingual;
        static Catalog catalog;
        static Catalog toolText;
        static readonly Dictionary<Guid, OriginalDescription> originals = new Dictionary<Guid, OriginalDescription>();
        static readonly Dictionary<ToolStripItem, string> menuOriginals = new Dictionary<ToolStripItem, string>();
        static readonly HashSet<GH_Canvas> canvases = new HashSet<GH_Canvas>();
        static readonly Dictionary<GH_Canvas, List<TextScope>> paintScopes = new Dictionary<GH_Canvas, List<TextScope>>();
        static readonly GH_SettingsServer settings = new GH_SettingsServer("GrasshopperChinese", true);
        static Timer setupTimer;
        static Timer ribbonTimer;
        static readonly UiTranslator ui = new UiTranslator();
        // Tooltips and port names; wider than the window dictionary and never used to rewrite captions.
        static readonly UiTranslator tips = new UiTranslator();
        static Timer uiTimer;
        static readonly RibbonTranslator ribbonTranslator = new RibbonTranslator();
        static GH_Ribbon ribbon;
        static GH_DocumentEditor editor;
        static ToolStripMenuItem enabledItem, bilingualItem;
        static bool initialized;
        static readonly string folder = Path.GetDirectoryName(typeof(Runtime).Assembly.Location);
        static readonly Dictionary<string, string> menuText = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "File", "文件" }, { "Edit", "编辑" }, { "View", "视图" }, { "Display", "显示" },
            { "Solution", "求解" }, { "Help", "帮助" }, { "New Document", "新建文档" },
            { "New", "新建" }, { "Open Document", "打开文档" }, { "Open", "打开" },
            { "Save Document", "保存文档" }, { "Save", "保存" }, { "Save As", "另存为" },
            { "Save Document As", "文档另存为" }, { "Close", "关闭" }, { "Close Document", "关闭文档" },
            { "Undo", "撤销" }, { "Redo", "重做" }, { "Cut", "剪切" }, { "Copy", "复制" },
            { "Paste", "粘贴" }, { "Delete", "删除" }, { "Select All", "全选" },
            { "Preferences", "首选项" }, { "Special Folders", "特殊文件夹" },
            { "Components Folder", "组件文件夹" }, { "Settings Folder", "设置文件夹" },
            { "User Object Folder", "用户对象文件夹" }, { "Export", "导出" },
            { "Preview", "预览" }, { "Draw Icons", "显示图标" }, { "Draw Full Names", "显示完整名称" },
            { "Enable Solver", "启用求解器" }, { "Recompute", "重新计算" },
            { "Disable Preview", "禁用预览" }, { "Wireframe Preview", "线框预览" },
            { "Shaded Preview", "着色预览" }, { "Preview Selected Only", "仅预览所选对象" },
            { "Zoom", "缩放" }, { "Zoom Extents", "缩放至全部对象" }, { "Zoom Selected", "缩放至所选对象" },
            { "Group", "编组" }, { "Ungroup", "取消编组" }, { "Bake", "烘焙" },
            { "Recent Files", "最近的文件" },
            { "Save Backup", "保存备份" },
            { "Export Quick Image", "快速导出图像" },
            { "Export Hi-Res Image", "导出高分辨率图像" },
            { "Document Properties", "文档属性" },
            { "Create User Object", "创建用户对象" },
            { "Insert Cluster Into File", "将组群插入文件" },
            { "Ribbon Tab Icons", "功能区选项卡图标" },
            { "Show In Folder", "在文件夹中显示" },
            { "AutoSave Folder", "自动保存文件夹" },
            { "Undo Server", "撤销记录管理" },
            { "Paste In Place", "原位粘贴" },
            { "Paste In Center", "粘贴到中心" },
            { "Deselect All", "取消全选" },
            { "Invert Selection", "反选" },
            { "Modify Selection", "修改选择" },
            { "Grow Selection", "扩大选择" },
            { "Grow Upstream", "向上游扩选" },
            { "Grow Downstream", "向下游扩选" },
            { "Shift Upstream", "选择移至上游" },
            { "Shift Downstream", "选择移至下游" },
            { "Arrange", "排列" },
            { "Put To Back", "置于底层" },
            { "Bring To Front", "置于顶层" },
            { "Move Backwards", "下移一层" },
            { "Move Forwards", "上移一层" },
            { "Align Selection", "对齐所选对象" },
            { "Cluster", "组群" },
            { "Find", "查找" },
            { "Create", "创建" },
            { "Reset Canvas", "重置画布" },
            { "Remote Control Panel", "远程控制面板" },
            { "Canvas Toolbar", "画布工具栏" },
            { "Component Tabs", "组件选项卡" },
            { "Panel Separators", "面板分隔线" },
            { "Obscure Components", "隐藏的不常用组件" },
            { "Data Viewer", "数据查看器" },
            { "Show Tooltip", "显示工具提示" },
            { "Object Browser", "对象浏览器" },
            { "Store Current View", "存储当前视图" },
            { "Restore Named View", "恢复命名视图" },
            { "No Named Views", "无命名视图" },
            { "Focus Upper-Left", "聚焦左上角" },
            { "Focus Upper-Right", "聚焦右上角" },
            { "Focus Lower-Left", "聚焦左下角" },
            { "Focus Lower-Right", "聚焦右下角" },
            { "Canvas redraw speed", "画布重绘速度" },
            { "Document Info", "文档信息" },
            { "Draw Fancy Wires", "显示样式化连线" },
            { "Preview Mesh Settings", "预览网格设置" },
            { "Disable Meshing", "禁用网格化" },
            { "Low Quality", "低质量" },
            { "High Quality", "高质量" },
            { "Document Quality", "跟随文档质量" },
            { "Custom Quality", "自定义质量" },
            { "Edit Custom Quality", "编辑自定义质量" },
            { "No Preview", "不预览" },
            { "Selected Only Preview", "仅预览所选对象" },
            { "Preview Settings", "预览设置" },
            { "Preview Point Flavour", "点预览样式" },
            { "Dot", "圆点" },
            { "Point", "点" },
            { "Cross", "十字" },
            { "Preview Plane Size", "平面预览尺寸" },
            { "Preview Mesh Edges", "预览网格边缘" },
            { "Gumballs", "操作轴" },
            { "Use OpenGL Sprites", "使用 OpenGL 精灵图" },
            { "Canvas Widgets", "画布小部件" },
            { "No widgets loaded", "未加载小部件" },
            { "Clear", "清除" },
            { "Disable Solver", "禁用求解器" },
            { "Clear Exceptions", "清除异常" },
            { "Upgrade Components", "升级组件" },
            { "Bake Selected", "烘焙所选对象" },
            { "Save State", "保存状态" },
            { "Restore State", "恢复状态" },
            { "Delete State", "删除状态" },
            { "Preview Selected On", "开启所选对象预览" },
            { "Preview Selected Off", "关闭所选对象预览" },
            { "Toggle Preview", "切换预览" },
            { "Enable Selected", "启用所选对象" },
            { "Disable Selected", "禁用所选对象" },
            { "Toggle Enable Selected", "切换所选对象启用状态" },
            { "Tutorial Files", "教程文件" },
            { "Grasshopper Support", "Grasshopper 支持" },
            { "Learn Grasshopper", "学习 Grasshopper" },
            { "Online Reference", "在线参考" },
            { "Export Help", "导出帮助" },
            { "Download SDK Help", "下载 SDK 帮助" },
            { "Version History", "版本历史" },
            { "Getting started with Grasshopper", "Grasshopper 入门" },
            { "All these files are available from the Help menu as well", "这些文件也可以从“帮助”菜单打开。" },
            { "Show the tutorial browser when Grasshopper starts", "启动 Grasshopper 时显示教程浏览器" },
            { "About", "关于" }, { "About Grasshopper", "关于 Grasshopper" }
        };

        internal static void Log(Exception exception)
        {
            try
            {
                string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GrasshopperChinese");
                Directory.CreateDirectory(path);
                File.AppendAllText(Path.Combine(path, "errors.log"), DateTime.UtcNow.ToString("o") + " " + exception + Environment.NewLine);
            }
            catch { System.Diagnostics.Debug.WriteLine(exception); }
        }

        internal static void Attach(GH_Canvas canvas)
        {
            if (!canvases.Add(canvas)) return;
            canvas.DocumentChanged += delegate { Observe(canvas); };
            canvas.CanvasPrePaintObjects += BeginDisplayNames;
            canvas.CanvasPaintEnd += EndDisplayNames;
            canvas.Disposed += delegate { EndDisplayNames(canvas); canvases.Remove(canvas); };
            if (setupTimer != null || initialized) { if (initialized) Observe(canvas); return; }
            setupTimer = new Timer { Interval = 250 };
            setupTimer.Tick += delegate
            {
                if (Instances.DocumentEditor == null) return;
                setupTimer.Stop();
                setupTimer.Dispose();
                setupTimer = null;
                try { Initialize(); }
                catch (Exception ex) { Enabled = false; Log(ex); MessageBox.Show("中文界面加载失败，已保留英文界面。\n" + ex.Message, "Grasshopper 中文界面"); }
            };
            setupTimer.Start();
        }

        static void Initialize()
        {
            // Load and validate the complete pack before changing the host UI.
            catalog = Catalog.Parse(File.ReadAllText(Path.Combine(folder, "Languages", "zh-CN.json")));
            toolText = Catalog.Parse(File.ReadAllText(Path.Combine(folder, "Languages", "tool-text.zh-CN.json")));
            ui.Load(File.ReadAllText(Path.Combine(folder, "Languages", "ui.zh-CN.json")));
            foreach (var pair in menuText) ui.Add(pair.Key, pair.Value);
            foreach (var file in new[] { "tool-text.zh-CN.json", "zh-CN.json", "params.zh-CN.json", "ui.zh-CN.json" })
                tips.Load(File.ReadAllText(Path.Combine(folder, "Languages", file)));
            foreach (var pair in menuText) tips.Add(pair.Key, pair.Value);
            tips.Add("Insert Parameter", "插入参数");
            tips.Add("Remove Parameter", "移除参数");
            Enabled = settings.GetValue("Enabled", true);
            Bilingual = settings.GetValue("Bilingual", false);
            editor = Instances.DocumentEditor;
            var root = new ToolStripMenuItem("中文界面") { Name = "GrasshopperChineseMenu" };
            enabledItem = new ToolStripMenuItem("启用界面汉化") { Checked = Enabled, CheckOnClick = true };
            bilingualItem = new ToolStripMenuItem("中英对照") { Checked = Bilingual, CheckOnClick = true };
            enabledItem.Click += delegate { Enabled = enabledItem.Checked; Update(); };
            bilingualItem.Click += delegate { Bilingual = bilingualItem.Checked; Update(); };
            root.DropDownItems.Add(enabledItem);
            root.DropDownItems.Add(bilingualItem);
            root.DropDownItems.Add("刷新组件目录", null, delegate { CollectProxies(); Update(); });
            root.DropDownItems.Add("导出原生工具及缺译清单", null, delegate { ExportCatalog(); });
            root.DropDownItems.Add(new ToolStripSeparator());
            root.DropDownItems.Add("使用说明", null, delegate
            {
                MessageBox.Show("Grasshopper 中文界面 0.3.0 预览版\n\n" +
                    "汉化主菜单、右键菜单、对话框、组件目录、标准原生组件与端口说明。\n" +
                    "关闭“显示 > 显示图标 / Display > Draw Icons”可查看文字标题。\n" +
                    "开启“显示完整名称 / Draw Full Names”后放置的对象，端口名显示为中文。\n" +
                    "自定义昵称保留。特殊绘制组件、第三方插件及动态报错暂未覆盖。\n" +
                    "取消勾选启用界面汉化可恢复英文。\n\n" +
                    "词库条目：" + catalog.Count + "（包含未逐条审核的上游转换译文）。\n" +
                    "基于 MultilingualGH 的 MIT 翻译资源与加载入口开发。",
                    "Grasshopper 中文界面", MessageBoxButtons.OK, MessageBoxIcon.Information);
            });
            editor.MainMenuStrip.Items.Add(root);
            CollectProxies();
            CaptureMenus(editor.MainMenuStrip.Items);
            initialized = true;
            Update();
            ribbonTimer = new Timer { Interval = 300 };
            ribbonTimer.Tick += delegate { RefreshRibbon(); RefreshDropdowns(); };
            ribbonTimer.Start();
            // Context menus appear on demand, so scan often enough that English is not visible.
            uiTimer = new Timer { Interval = 40 };
            uiTimer.Tick += delegate { ScanWindows(); TranslateTooltip(); };
            uiTimer.Start();
            editor.Disposed += delegate { ribbonTimer.Stop(); ribbonTimer.Dispose(); uiTimer.Stop(); uiTimer.Dispose(); };
            WriteDiagnostics();
        }

        static void ScanWindows()
        {
            if (!Enabled) return;
            try { ui.Scan(Bilingual); }
            catch (Exception ex) { Log(ex); uiTimer.Stop(); }
        }

        static void WriteDiagnostics()
        {
            try
            {
                var lines = new List<string> { "ui=" + ui.Count + " tips=" + tips.Count + " originals=" + originals.Count };
                foreach (IGH_ObjectProxy proxy in Instances.ComponentServer.ObjectProxies)
                {
                    if (proxy.Desc.Category == "Maths" && (proxy.Desc.NickName == "Bnd" || proxy.Desc.Name == "Bounds"))
                        lines.Add("bounds type=" + proxy.Type + " asm=" + (proxy.Type == null ? "" : proxy.Type.Assembly.GetName().Name) +
                            " name=" + proxy.Desc.Name + " known=" + originals.ContainsKey(proxy.Guid) + " desc=" + proxy.Desc.Description);
                }
                string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GrasshopperChinese");
                Directory.CreateDirectory(path);
                File.WriteAllLines(Path.Combine(path, "diagnostics.log"), lines);
            }
            catch (Exception ex) { Log(ex); }
        }

        static void CollectProxies()
        {
            foreach (IGH_ObjectProxy proxy in Instances.ComponentServer.ObjectProxies)
            {
                if (originals.ContainsKey(proxy.Guid) || proxy.Type == null) continue;
                // Do not apply generic name matches to unrelated third-party components.
                var assemblyName = proxy.Type.Assembly.GetName().Name;
                if (!NativeTools.Contains(assemblyName)) continue;
                originals.Add(proxy.Guid, new OriginalDescription { Proxy = proxy, Name = proxy.Desc.Name, Nickname = proxy.Desc.NickName, Category = proxy.Desc.Category, Description = proxy.Desc.Description });
            }
        }

        static string Format(string chinese, string english) { return Bilingual ? chinese + " · " + english : chinese; }

        internal static bool Lookup(IGH_DocumentObject component, out string translated, out string originalName, out string originalNickname)
        {
            translated = null; originalName = null; originalNickname = null;
            OriginalDescription original;
            if (!Enabled || catalog == null || !originals.TryGetValue(component.ComponentGuid, out original)) return false;
            var text = catalog.Find(original.Name, original.Category);
            if (text == null) return false;
            translated = Format(text, original.Name); originalName = original.Name; originalNickname = original.Nickname; return true;
        }

        // In "Draw Full Names" mode the nickname is the English name itself.
        internal static string CanvasNickname(string current, string name, string nickname, string translated)
        { return current == name ? translated : DisplayText.Nickname(current, nickname, translated); }

        internal static void TranslatePortNames(IEnumerable<IGH_Param> ports, List<TextScope> scopes)
        {
            foreach (var port in ports)
            {
                var current = port;
                if (current.NickName != current.Name) continue;
                var text = tips.Translate(current.Name, false);
                if (text != null) scopes.Add(new TextScope(() => current.NickName, value => current.NickName = value, text));
            }
        }

        static void CaptureMenus(ToolStripItemCollection items)
        {
            foreach (ToolStripItem item in items)
            {
                if (item.Name == "GrasshopperChineseMenu") continue;
                if (!menuOriginals.ContainsKey(item))
                {
                    menuOriginals.Add(item, item.Text);
                    item.Disposed += delegate { menuOriginals.Remove(item); };
                    var dropdown = item as ToolStripMenuItem;
                    if (dropdown != null) dropdown.DropDownOpening += delegate { CaptureMenus(dropdown.DropDownItems); TranslateMenus(); };
                }
                var menu = item as ToolStripMenuItem;
                if (menu != null) CaptureMenus(menu.DropDownItems);
            }
        }

        static void TranslateMenus()
        {
            foreach (var pair in menuOriginals)
            {
                if (pair.Key.IsDisposed) continue;
                var english = pair.Value;
                string key = english.Replace("&", "").Trim().TrimEnd('.', '…');
                string chinese;
                if (!menuText.TryGetValue(key, out chinese)) continue;
                if (!Enabled) { pair.Key.Text = english; continue; }
                int access = english.IndexOf('&');
                string accelerator = access >= 0 && access + 1 < english.Length ? " (&" + english[access + 1] + ")" : "";
                string ellipsis = english.EndsWith("...") ? "..." : english.EndsWith("…") ? "…" : "";
                pair.Key.Text = Format(chinese, key) + accelerator + ellipsis;
            }
        }

        static void Update()
        {
            try
            {
                foreach (var canvas in canvases) EndDisplayNames(canvas);
                GH_Tooltip.Clear();
                foreach (var original in originals.Values)
                {
                    var translated = Enabled ? catalog.Find(original.Name, original.Category) : null;
                    // Display mode applies to both the catalog and already-created dropdown labels.
                    original.Proxy.Desc.Name = translated == null ? original.Name : Format(translated, original.Name);
                    var description = Enabled ? toolText.Find(original.Description, "description") : null;
                    original.Proxy.Desc.Description = description == null ? original.Description : Format(description, original.Description);
                    // Keep the canonical nickname; existing user-nickname checks depend on it.
                }
                ui.Restore();
                TranslateMenus();
                RefreshRibbon();
                RefreshDropdowns();
                foreach (var canvas in canvases) { Observe(canvas); canvas.Refresh(); }
                editor.Refresh();
                settings.SetValue("Enabled", Enabled);
                settings.SetValue("Bilingual", Bilingual);
                settings.WritePersistentSettings();
            }
            catch (Exception ex) { Log(ex); }
        }

        static void RefreshDropdowns()
        {
            foreach (Form form in Application.OpenForms)
                {
                    if (form is GH_RibbonDropdown) TranslateToolLabels(form);
                }
        }

        static void TranslateToolLabels(Control parent)
        {
            var proxy = parent.Tag as IGH_ObjectProxy;
            OriginalDescription original;
            if (proxy != null && originals.TryGetValue(proxy.Guid, out original))
            {
                var text = Enabled ? catalog.Find(original.Name, original.Category) : null;
                string desired = "  " + (text == null ? original.Name : Format(text, original.Name));
                if (parent.Text != desired) { parent.Text = desired; parent.Invalidate(); }
            }
            foreach (Control child in parent.Controls) TranslateToolLabels(child);
        }

        static void BeginDisplayNames(GH_Canvas canvas)
        {
            EndDisplayNames(canvas);
            if (!Enabled || canvas.Document == null) return;
            var scopes = new List<TextScope>();
            paintScopes[canvas] = scopes;
            try
            {
                foreach (var obj in canvas.Document.Objects)
                {
                    string text, name, nick;
                    if (Lookup(obj, out text, out name, out nick))
                        scopes.Add(new TextScope(() => obj.Name, value => obj.Name = value, text));
                }
            }
            catch (Exception ex) { EndDisplayNames(canvas); Log(ex); }
        }

        static void EndDisplayNames(GH_Canvas canvas)
        {
            List<TextScope> scopes;
            if (!paintScopes.TryGetValue(canvas, out scopes)) return;
            try { for (int i = scopes.Count - 1; i >= 0; i--) scopes[i].Dispose(); }
            finally { paintScopes.Remove(canvas); }
        }

        static void TranslateTooltip()
        {
            if (!Enabled || toolText == null) return;
            try
            {
                var tooltip = GH_Tooltip.TooltipForm;
                if (tooltip == null || tooltip.IsDisposed || !tooltip.Visible) return;
                var tag = GH_Tooltip.Tag;
                var obj = tag as IGH_DocumentObject;
                var attributes = tag as IGH_Attributes;
                if (obj == null && attributes != null) obj = attributes.DocObject;
                var proxy = tag as IGH_ObjectProxy;
                Guid id = obj != null ? obj.ComponentGuid : proxy != null ? proxy.Guid : Guid.Empty;
                Func<string, string> translate = value => tips.Translate(value, Bilingual);
                string title = tooltip.TT_Title, body = tooltip.TT_Text, state = tooltip.TT_Description;
                string newTitle = null, newBody = null;
                OriginalDescription original;
                // Prefer the category-specific entry when the tooltip really describes this object.
                if (originals.TryGetValue(id, out original))
                {
                    var name = catalog.Find(original.Name, original.Category);
                    var description = toolText.Find(original.Description, "description");
                    if (name != null && title == original.Name) newTitle = Format(name, original.Name);
                    if (description != null && body == original.Description) newBody = Format(description, original.Description);
                }
                newTitle = newTitle ?? TooltipText.Title(title, translate);
                newBody = newBody ?? TooltipText.State(body, translate);
                var newState = TooltipText.State(state, translate);
                if (newTitle != null) tooltip.TT_Title = newTitle;
                if (newBody != null) tooltip.TT_Text = newBody;
                if (newState != null) tooltip.TT_Description = newState;
                if (newTitle != null || newBody != null || newState != null) { GH_Tooltip.Layout(); tooltip.Refresh(); }
            }
            catch (Exception ex) { Log(ex); uiTimer.Stop(); }
        }

        static void ExportCatalog()
        {
            using (var dialog = new SaveFileDialog { Filter = "JSON|*.json", FileName = "grasshopper-native-coverage.json" })
            {
                if (dialog.ShowDialog() != DialogResult.OK) return;
                var rows = new List<Catalog.ExportEntry>();
                foreach (var original in originals.Values)
                {
                    var row = new Catalog.ExportEntry { Guid = original.Proxy.Guid.ToString(), Name = original.Name, Category = original.Category, Description = original.Description,
                        Translation = catalog.Find(original.Name, original.Category), DescriptionTranslation = toolText.Find(original.Description, "description") };
                    try
                    {
                        var component = original.Proxy.CreateInstance() as IGH_Component;
                        if (component != null)
                        {
                            foreach (var p in component.Params.Input) row.Inputs.Add(p.Name + " | " + p.Description);
                            foreach (var p in component.Params.Output) row.Outputs.Add(p.Name + " | " + p.Description);
                        }
                    }
                    catch (Exception ex) { row.Error = ex.Message; }
                    rows.Add(row);
                }
                using (var stream = File.Create(dialog.FileName)) new System.Runtime.Serialization.Json.DataContractJsonSerializer(typeof(List<Catalog.ExportEntry>)).WriteObject(stream, rows);
            }
        }

        static GH_Ribbon FindRibbon(Control parent)
        {
            var result = parent as GH_Ribbon;
            if (result != null) return result;
            foreach (Control child in parent.Controls) { result = FindRibbon(child); if (result != null) return result; }
            return null;
        }

        static void RefreshRibbon()
        {
            try
            {
                if (ribbon == null || ribbon.IsDisposed) ribbon = FindRibbon(editor);
                if (ribbon == null) return;
                bool changed = false;
                foreach (var tab in ribbon.Tabs)
                {
                    var category = ribbonTranslator.OriginalCategory(tab);
                    string before = tab.NameFull;
                    ribbonTranslator.ApplyTab(tab, Enabled, Bilingual);
                    changed |= before != tab.NameFull;
                    foreach (var panel in tab.Panels)
                    {
                        before = panel.Name;
                        ribbonTranslator.ApplyPanel(panel, category, Enabled, Bilingual);
                        changed |= before != panel.Name;
                    }
                }
                if (changed) { ribbon.PerformLayout(); ribbon.Refresh(); }
            }
            catch (Exception ex) { Log(ex); if (ribbonTimer != null) ribbonTimer.Stop(); }
        }

        static void Observe(GH_Canvas canvas)
        {
            if (!initialized || canvas.Document == null) return;
            var document = canvas.Document;
            document.SolutionStart -= BeforeSolution;
            document.SolutionStart += BeforeSolution;
            document.ObjectsAdded -= ObjectsAdded;
            document.ObjectsAdded += ObjectsAdded;
            foreach (var obj in document.Objects) Adapt(obj);
        }

        static void BeforeSolution(object sender, GH_SolutionEventArgs args)
        { foreach (var canvas in canvases) EndDisplayNames(canvas); }

        static void ObjectsAdded(object sender, GH_DocObjectEventArgs e)
        { foreach (var obj in e.Objects) Adapt(obj); }

        static void Adapt(IGH_DocumentObject obj)
        {
            var component = obj as GH_Component;
            if (component == null)
            {
                var parameter = obj as IGH_Param;
                if (parameter == null || parameter.Attributes == null) return;
                if (parameter.Attributes is ChineseParameterAttributes) { parameter.Attributes.ExpireLayout(); return; }
                string text, name, nick;
                if (parameter.Attributes.GetType() != typeof(GH_FloatingParamAttributes) || !Lookup(parameter, out text, out name, out nick)) return;
                var previousParameter = parameter.Attributes;
                parameter.Attributes = new ChineseParameterAttributes(parameter) { Pivot = previousParameter.Pivot, Selected = previousParameter.Selected };
                parameter.Attributes.ExpireLayout();
                return;
            }
            string translated, english, nickname;
            if (component.Attributes is ChineseAttributes) { component.Attributes.ExpireLayout(); return; }
            if (!Lookup(component, out translated, out english, out nickname) || component.Attributes == null || component.Attributes.GetType() != typeof(GH_ComponentAttributes)) return;
            var previous = component.Attributes;
            component.Attributes = new ChineseAttributes(component) { Pivot = previous.Pivot, Selected = previous.Selected };
            component.Attributes.ExpireLayout();
        }
    }

    internal sealed class ChineseParameterAttributes : GH_FloatingParamAttributes
    {
        internal ChineseParameterAttributes(IGH_Param owner) : base(owner) { }
        void WithText(Action action)
        {
            string text, name, nick;
            if (!Runtime.Lookup(Owner, out text, out name, out nick)) { action(); return; }
            var shown = Runtime.CanvasNickname(Owner.NickName, name, nick, text);
            using (new TextScope(() => Owner.Name, value => Owner.Name = value, text))
            using (new TextScope(() => Owner.NickName, value => Owner.NickName = value, shown)) action();
        }
        protected override void Layout() { WithText(delegate { base.Layout(); }); }
        protected override void Render(GH_Canvas canvas, Graphics graphics, GH_CanvasChannel channel)
        { WithText(delegate { base.Render(canvas, graphics, channel); }); }
        public override void SetupTooltip(PointF point, GH_TooltipDisplayEventArgs args)
        { WithText(delegate { base.SetupTooltip(point, args); }); }
    }

    // Replaces the standard text rendering itself, not an annotation above it.
    // All persistent component fields are restored before Layout/Render returns.
    internal sealed class ChineseAttributes : GH_ComponentAttributes
    {
        internal ChineseAttributes(GH_Component owner) : base(owner) { }
        void WithTranslatedText(Action action)
        {
            string translated, name, nickname;
            if (!Runtime.Lookup(Owner, out translated, out name, out nickname)) { action(); return; }
            var shown = Runtime.CanvasNickname(Owner.NickName, name, nickname, translated);
            var scopes = new List<TextScope>();
            try
            {
                scopes.Add(new TextScope(() => Owner.Name, value => Owner.Name = value, translated));
                scopes.Add(new TextScope(() => Owner.NickName, value => Owner.NickName = value, shown));
                Runtime.TranslatePortNames(Owner.Params.Input, scopes);
                Runtime.TranslatePortNames(Owner.Params.Output, scopes);
                action();
            }
            finally { for (int i = scopes.Count - 1; i >= 0; i--) scopes[i].Dispose(); }
        }
        protected override void Layout() { WithTranslatedText(delegate { base.Layout(); }); }
        protected override void Render(GH_Canvas canvas, Graphics graphics, GH_CanvasChannel channel)
        { WithTranslatedText(delegate { base.Render(canvas, graphics, channel); }); }
    }
}
