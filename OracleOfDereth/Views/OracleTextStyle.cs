using System;
using System.Collections.Generic;
using System.Reflection;
using System.Xml;
using VirindiViewService;
using VirindiViewService.Controls;
using VirindiViewService.Themes;

namespace OracleOfDereth
{
    internal sealed class OracleTextStyle
    {
        private const string SizeSetting = "OracleTextSize";
        private const string BoldSetting = "OracleBoldText";
        private static readonly int[] Offsets = { 0, 2, 4 };
        private readonly List<HudView> views = new List<HudView>();
        private readonly Dictionary<HudStaticText, int> labels = new Dictionary<HudStaticText, int>();
        private readonly Dictionary<HudList, int> rows = new Dictionary<HudList, int>();

        public int Size { get; private set; }
        public bool Bold { get; private set; }

        public OracleTextStyle()
        {
            if (int.TryParse(SettingsFile.GetSetting(SizeSetting, "0"), out int size) &&
                size >= 0 && size < Offsets.Length)
                Size = size;
            Bold = bool.TryParse(SettingsFile.GetSetting(BoldSetting, "false"), out bool bold) && bold;
        }

        public void Track(HudView view) => views.Add(view);

        public void SetSize(int size)
        {
            if (size < 0 || size >= Offsets.Length || size == Size) return;
            Size = size;
            SettingsFile.PutSetting(SizeSetting, size.ToString());
            Apply();
        }

        public void SetBold(bool bold)
        {
            if (bold == Bold) return;
            Bold = bold;
            SettingsFile.PutSetting(BoldSetting, bold.ToString());
            Apply();
        }

        public void SetFontHeight(HudStaticText label, int baseHeight)
        {
            labels[label] = baseHeight;
            // Inactive tabs can own labels before VVS attaches a theme. Set the explicit height directly.
            label.FontHeight = baseHeight + Offsets[Size];
        }

        public void Apply()
        {
            int offset = Offsets[Size];
            foreach (HudView view in views)
            {
                var original = (view.Theme as TypographyTheme)?.Original ?? view.Theme;
                HudViewDrawStyle theme = offset == 0 && !Bold ? original : new TypographyTheme(original, offset, Bold);
                if (!ReferenceEquals(view.Theme, theme)) view.Theme = theme;
                ResizeRows(view.Controls, view.Controls.HeadControl, offset);
            }

            foreach (var entry in labels)
                entry.Key.FontHeight = entry.Value + offset;
        }

        private void ResizeRows(ControlGroup group, HudControl control, int offset)
        {
            if (control is HudList list)
            {
                if (!rows.TryGetValue(list, out int baseHeight))
                    rows.Add(list, baseHeight = list.ControlHeight);
                if (list.ControlHeight != baseHeight + offset)
                    list.ControlHeight = baseHeight + offset;
            }
            else if (control != null && group.HasChildren(control))
            {
                foreach (HudControl child in group.ChildrenOf(control))
                    ResizeRows(group, child, offset);
            }
        }

        private sealed class TypographyTheme : XMLThemeLoader
        {
            private static readonly MethodInfo SetThemeValue =
                typeof(HudViewDrawStyle).GetMethod("SetVal", BindingFlags.Instance | BindingFlags.NonPublic);

            public HudViewDrawStyle Original { get; }

            public TypographyTheme(HudViewDrawStyle original, int offset, bool bold)
                : base(CreateThemeHeader(original.Name), "")
            {
                Original = original;
                foreach (string key in original.GetValList())
                {
                    object value = original.GetValObject(key);
                    if (value == null) continue;
                    Type type = value.GetType();
                    if (value is HudConsole.IConsoleColorScheme && original.HasVal(key, typeof(HudConsole.IConsoleColorScheme)))
                        type = typeof(HudConsole.IConsoleColorScheme);
                    SetThemeValue.MakeGenericMethod(type).Invoke(this, new[] { key, value });
                }

                SetVal("DefaultTextFontSize", original.GetVal<int>("DefaultTextFontSize") + offset);
                SetVal("TooltipTextFontSize", original.GetVal<int>("TooltipTextFontSize") + offset);
                foreach (string key in new[] { "TextBoxTextFontSize", "TabTextFontSize_Selected",
                    "TabTextFontSize_Deselected", "TitleFontSize", "TitleFontSize_Selected", "ConsoleTextFontSize" })
                    SetVal(key, original.GetVal<float>(key) + offset);
                SetVal("TabHeight", original.GetVal<int>("TabHeight") + offset);

                if (bold)
                    foreach (string key in new[] { "DefaultTextFontWeight", "ViewTextFontWeight", "ListTextFontWeight",
                        "TextBoxTextFontWeight", "TabTextFontWeight_Selected", "TabTextFontWeight_Deselected",
                        "TitleFontWeight", "TitleFontWeight_Selected", "ConsoleTextFontWeight" })
                        SetVal(key, 700);
            }

            private static XmlDocument CreateThemeHeader(string name)
            {
                var document = new XmlDocument();
                var root = document.CreateElement("vvstheme");
                root.SetAttribute("name", name);
                document.AppendChild(root);
                return document;
            }
        }
    }
}
