using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.Serialization;
using System.Xml;
using OracleOfDereth;
using VirindiViewService;
using VirindiViewService.Controls;

internal static class ServerQuestPickerTests
{
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly Type ViewType = typeof(ItemList).Assembly.GetType("OracleOfDereth.MainView", true);

    public static void Run()
    {
        // Use the bundled VVS controls without acquiring a client window or Direct3D device.
        // Its group constructor registers with the live service, so initialize only collections.
        var group = (ControlGroup)Empty(typeof(ControlGroup));
        foreach (var field in typeof(ControlGroup).GetFields(Hidden))
            if (field.FieldType.IsGenericType)
                field.SetValue(group, Activator.CreateInstance(field.FieldType));
        var layout = new HudFixedLayout();
        typeof(ControlGroup).GetMethod("a", Hidden, null,
            new[] { typeof(HudControl), typeof(HudControl) }, null).Invoke(group, new object[] { layout, null });

        object view = Empty(ViewType);
        var query = (HudTextBox)Empty(typeof(HudTextBox));
        var save = new HudButton();
        var remove = new HudButton();
        var add = new HudButton();
        var matches = List(2, false);
        var quests = List(5, true);
        var picker = new HudControl[] { query, matches, save };
        var browse = new HudControl[] { quests, remove };
        var bounds = new Dictionary<HudControl, Rectangle>();
        foreach (HudControl control in new HudControl[] { query, save, remove, add, matches, quests })
        {
            var rectangle = control is HudList ? new Rectangle(5, 59, 425, 400) : new Rectangle(5, 32, 90, 22);
            layout.AddControl(control, rectangle);
            bounds.Add(control, rectangle);
        }
        Set(view, "questPickerControls", picker);
        Set(view, "questBrowseControls", browse);
        Set(view, "questControlBounds", bounds);
        Set(view, "questFlagQuery", query);
        Set(view, "questFlagMatches", matches);
        Set(view, "addQuest", add);
        Set(view, "trackedQuestFlags", new HashSet<string>(StringComparer.OrdinalIgnoreCase));
        Set(view, "serverQuestName", "PickerTest");
        Set(view, "visibleFlagMatches", new List<string>());
        Set(view, "questNames", new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["testflag"] = "Test Quest",
            ["testflagother"] = "Another Test Quest"
        });
        ViewType.GetProperty("CustomQuestsList").GetSetMethod(true).Invoke(view, new object[] { quests });
        var oldQuests = CustomQuest.CustomQuests;
        CustomQuest.CustomQuests = new List<CustomQuest>();

        var fileField = typeof(SettingsFile).GetField("_filePath", BindingFlags.Static | BindingFlags.NonPublic);
        var docField = typeof(SettingsFile).GetField("_doc", BindingFlags.Static | BindingFlags.NonPublic);
        object oldPath = fileField.GetValue(null), oldDoc = docField.GetValue(null);
        string path = Path.Combine(Path.GetTempPath(), "OracleQuestPicker-" + Guid.NewGuid().ToString("N") + ".xml");
        var settings = new XmlDocument();
        settings.LoadXml("<Settings><Other>keep</Other></Settings>");
        settings.Save(path);
        fileField.SetValue(null, path);
        docField.SetValue(null, settings);
        try
        {
            for (int pass = 0; pass < 2; pass++)
            {
                Invoke(view, "SetFlagPickerVisible", false);
                Assert(layout.GetControlRect(matches).IsEmpty && !matches.Visible, "Closed picker retains a clickable result list.");
                Invoke(view, "AddQuest_Hit", add, EventArgs.Empty);
                Assert(layout.GetControlRect(quests).IsEmpty && !quests.Visible, "Hidden quest list retains its hit rectangle.");
                Assert(layout.GetControlRect(matches) == bounds[matches] && matches.Visible, "Opening picker lost its list bounds.");

                query.Text = "Test Quest";
                Invoke(view, "QuestFlagQuery_Change", query, EventArgs.Empty);
                Assert(matches.RowCount == 2, "Query did not match quest names.");
                Invoke(view, "QuestFlagMatches_Click", matches, 0, 0);
                Assert((string)Get(view, "selectedPickerFlag") == "testflag", "Result click did not retain its flag.");
                Invoke(view, "CustomQuestsList_Click", quests, 0, 1);
                Assert(Get(view, "selectedServerQuestFlag") == null || pass == 1, "Hidden list acted on a picker click.");
                Invoke(view, "SaveQuestFlag_Hit", save, EventArgs.Empty);
                Assert(!(bool)Get(view, "pickingFlag") && quests.RowCount == 1, "Add Flag failed to restore the tracked list.");
                Assert(((HudStaticText)quests[0][4]).Text == "testflag", "Add Flag saved the search text instead of the selected flag.");
                Assert(layout.GetControlRect(matches).IsEmpty && layout.GetControlRect(quests) == bounds[quests],
                    "Add Flag did not restore exclusive hit rectangles.");
                settings.Load(path);
                Assert(settings.DocumentElement.InnerText.Contains("testflag") &&
                    settings.SelectSingleNode("/Settings/Other")?.InnerText == "keep", "Selected flag was not persisted.");
                Invoke(view, "QuestFlagMatches_Click", matches, 1, 0);
                Assert((string)Get(view, "selectedPickerFlag") == "testflag", "Hidden picker changed selection.");
            }
            Invoke(view, "SetFlagPickerVisible", true);
            query.Text = "testflagother";
            Invoke(view, "QuestFlagQuery_Change", query, EventArgs.Empty);
            Assert(Get(view, "selectedPickerFlag") == null, "Editing query retained the previous match.");
            Invoke(view, "SaveQuestFlag_Hit", save, EventArgs.Empty);
            Assert(quests.RowCount == 2, "Typing a flag ID could not add a second quest.");
        }
        finally
        {
            CustomQuest.CustomQuests = oldQuests;
            fileField.SetValue(null, oldPath);
            docField.SetValue(null, oldDoc);
            File.Delete(path);
        }
    }

    private static HudList List(int columns, bool icon)
    {
        var list = new HudList();
        for (int i = 0; i < columns; i++)
            list.AddColumn(icon && i == 0 ? typeof(HudPictureBox) : typeof(HudStaticText), 80, "Column" + i);
        return list;
    }

    private static object Empty(Type type)
    {
        object value = FormatterServices.GetUninitializedObject(type);
        GC.SuppressFinalize(value);
        return value;
    }

    private static void Set(object view, string name, object value) => ViewType.GetField(name, Hidden).SetValue(view, value);
    private static object Get(object view, string name) => ViewType.GetField(name, Hidden).GetValue(view);
    private static void Invoke(object view, string method, params object[] args) =>
        ViewType.GetMethod(method, Hidden).Invoke(view, args);
    private static void Assert(bool value, string message)
    {
        if (!value) throw new InvalidOperationException(message);
    }
}
