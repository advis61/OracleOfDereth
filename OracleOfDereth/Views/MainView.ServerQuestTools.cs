using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using VirindiViewService.Controls;

namespace OracleOfDereth
{
    partial class MainView
    {
        private static readonly string[] KillTaskPages = { "All", "T8", "Selected" };
        private readonly Dictionary<string, string> questNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly HudList[] killTaskLists = new HudList[KillTaskPages.Length];
        private readonly HudButton[] killTaskSelect = new HudButton[KillTaskPages.Length];
        private readonly HudButton[] killTaskTier = new HudButton[KillTaskPages.Length];
        private readonly List<string> visibleKillTasks = new List<string>();
        private readonly List<string> visibleFlagMatches = new List<string>();
        private HashSet<string> trackedQuestFlags, selectedKillTasks, tierEightTasks;
        private static readonly Regex TierEightArea = new Regex(
            @"\b(?:hosh(?:ino fortress)?|rynthid|graveyard|neftet|frozen[\s-]*valley|tou[\s-]*tou)\b",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private readonly Dictionary<string, string> catalogTierEightTasks = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly HudTextBox[] killTaskSearch = new HudTextBox[KillTaskPages.Length];
        private HudTabView killTaskNotebook;
        private int renderedKillTaskRevision = -1;
        private HudButton addQuest, saveQuestFlag, removeQuest;
        private string selectedServerQuestFlag;
        private HudTextBox questFlagQuery;
        private HudList questFlagMatches;
        private string selectedKillTask;
        private int questToolsRevision = -1;
        private bool pickingFlag;
        private string selectedPickerFlag;
        private HudControl[] questPickerControls, questBrowseControls;
        private readonly Dictionary<HudControl, Rectangle> questControlBounds = new Dictionary<HudControl, Rectangle>();

        private string serverQuestName;

        private string ServerQuestSetting(string key) => key +
            BitConverter.ToString(Encoding.UTF8.GetBytes(serverQuestName.ToLowerInvariant())).Replace("-", "");

        private HashSet<string> LoadServerFlags(string key) => new HashSet<string>(
            SettingsFile.GetSetting(ServerQuestSetting(key), "").Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries),
            StringComparer.OrdinalIgnoreCase);

        private void SaveServerFlags(string key, IEnumerable<string> values) =>
            SettingsFile.PutSetting(ServerQuestSetting(key), string.Join("\n", values.OrderBy(value => value, StringComparer.OrdinalIgnoreCase)));

        private void InitServerQuestTools()
        {
            serverQuestName = Server.Name;
            trackedQuestFlags = LoadServerFlags("ServerTrackedQuests");
            selectedKillTasks = LoadServerFlags("ServerSelectedKillTasks");
            tierEightTasks = LoadServerFlags("ServerTierEightTasks");
            killTaskNotebook = (HudTabView)view["KillTaskNotebook"];
            addQuest = (HudButton)view["CustomQuestAdd"];
            removeQuest = (HudButton)view["CustomQuestRemove"];
            saveQuestFlag = (HudButton)view["CustomQuestSaveFlag"];
            questFlagQuery = (HudTextBox)view["CustomQuestFlagSearch"];
            questFlagMatches = (HudList)view["CustomQuestFlagMatches"];
            questPickerControls = new HudControl[] { questFlagQuery, questFlagMatches, saveQuestFlag };
            questBrowseControls = new HudControl[]
            {
                removeQuest, CustomQuestsList, view["CustomQuestsName"], view["CustomQuestsReady"], view["CustomQuestsSolves"]
            };
            foreach (var control in questPickerControls.Concat(questBrowseControls))
            {
                var layout = (HudFixedLayout)control.Group.ParentOf(control);
                questControlBounds.Add(control, layout.GetControlRect(control));
            }
            SetFlagPickerVisible(false);
            addQuest.Hit += AddQuest_Hit;
            removeQuest.Hit += RemoveQuest_Hit;
            saveQuestFlag.Hit += SaveQuestFlag_Hit;
            questFlagQuery.Change += QuestFlagQuery_Change;
            questFlagMatches.Click += QuestFlagMatches_Click;
            killTaskNotebook.OpenTabChange += ServerQuestTab_Change;
            for (int i = 0; i < KillTaskPages.Length; i++)
            {
                string page = KillTaskPages[i];
                killTaskLists[i] = (HudList)view["KillTaskList" + page];
                killTaskSearch[i] = (HudTextBox)view["KillTaskSearch" + page];
                killTaskSearch[i].Change += KillTaskSearch_Change;
                killTaskSelect[i] = (HudButton)view["KillTaskSelect" + page];
                killTaskTier[i] = (HudButton)view["KillTaskTier" + page];
                killTaskLists[i].Click += KillTaskList_Click;
                killTaskSelect[i].Hit += KillTaskSelect_Hit;
                killTaskTier[i].Hit += KillTaskTier_Hit;
            }
        }

        private void DisposeServerQuestTools()
        {
            if (addQuest != null) addQuest.Hit -= AddQuest_Hit;
            if (removeQuest != null) removeQuest.Hit -= RemoveQuest_Hit;
            if (saveQuestFlag != null) saveQuestFlag.Hit -= SaveQuestFlag_Hit;
            if (questFlagQuery != null) questFlagQuery.Change -= QuestFlagQuery_Change;
            if (questFlagMatches != null) questFlagMatches.Click -= QuestFlagMatches_Click;
            if (killTaskNotebook != null) killTaskNotebook.OpenTabChange -= ServerQuestTab_Change;
            for (int i = 0; i < KillTaskPages.Length; i++)
            {
                if (killTaskSearch[i] != null) killTaskSearch[i].Change -= KillTaskSearch_Change;
                if (killTaskLists[i] != null) killTaskLists[i].Click -= KillTaskList_Click;
                if (killTaskSelect[i] != null) killTaskSelect[i].Hit -= KillTaskSelect_Hit;
                if (killTaskTier[i] != null) killTaskTier[i].Hit -= KillTaskTier_Hit;
            }
        }

        private IEnumerable<CustomQuest> TrackedServerQuests()
        {
            foreach (var quest in CustomQuest.CustomQuests) yield return quest;
            if (trackedQuestFlags == null) yield break;
            foreach (string flag in trackedQuestFlags.OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
            {
                if (CustomQuest.CustomQuests.Any(q => string.Equals(q.Flag, flag, StringComparison.OrdinalIgnoreCase))) continue;
                yield return new CustomQuest { Flag = flag, Name = FlagName(flag), Server = serverQuestName };
            }
        }

        private string FlagName(string flag) =>
            questNames.TryGetValue(flag, out string name) && !string.IsNullOrWhiteSpace(name) ? name : flag;

        private void UpdateServerQuestTools()
        {
            if (killTaskNotebook == null || questToolsRevision == QuestState.Revision) return;
            questToolsRevision = QuestState.Revision;
            questNames.Clear();
            catalogTierEightTasks.Clear();
            foreach (var quest in QuestCatalog.Quests)
            {
                if (string.IsNullOrEmpty(quest.Flag)) continue;
                questNames[quest.Flag] = quest.Name;
                NoteTierEightTask(quest.Flag, quest.Name, quest.Info + " " + quest.Hint);
            }
            foreach (var quest in CustomQuest.CustomQuests)
            {
                questNames[quest.Flag] = quest.Name;
                NoteTierEightTask(quest.Flag, quest.Name, quest.Hint);
            }
            foreach (var flag in QuestFlag.QuestFlags.Values)
                if (!questNames.ContainsKey(flag.Key) || string.IsNullOrWhiteSpace(questNames[flag.Key]))
                    questNames[flag.Key] = flag.Description;
            RenderFlagMatches();
        }

        private void SetFlagPickerVisible(bool visible)
        {
            pickingFlag = visible;
            SetQuestControlsVisible(questPickerControls, visible);
            SetQuestControlsVisible(questBrowseControls, !visible);
            addQuest.Text = visible ? "Cancel" : "Add";
        }

        private void SetQuestControlsVisible(IEnumerable<HudControl> controls, bool visible)
        {
            foreach (var control in controls)
            {
                control.Visible = visible;
                // VVS fixed layouts route input by rectangle even when a child is hidden.
                var layout = (HudFixedLayout)control.Group.ParentOf(control);
                layout.SetControlRect(control, visible ? questControlBounds[control] : Rectangle.Empty);
            }
        }

        private void AddQuest_Hit(object sender, EventArgs e)
        {
            SetFlagPickerVisible(!pickingFlag);
            if (pickingFlag)
            {
                selectedPickerFlag = null;
                questFlagQuery.Text = "";
                RenderFlagMatches();
            }
        }

        private void RemoveQuest_Hit(object sender, EventArgs e)
        {
            if (pickingFlag) return;
            if (selectedServerQuestFlag == null || !trackedQuestFlags.Remove(selectedServerQuestFlag))
            {
                Util.Chat("Click a quest flag that you added, then click Remove.", Util.ColorPink);
                return;
            }
            SaveServerFlags("ServerTrackedQuests", trackedQuestFlags);
            selectedServerQuestFlag = null;
            UpdateCustomQuestsList();
        }

        private void SaveQuestFlag_Hit(object sender, EventArgs e)
        {
            if (!pickingFlag) return;
            string flag = selectedPickerFlag ?? questFlagQuery.Text.Trim();
            if (flag.Length == 0 || flag.Length > 160 || flag.Any(c => char.IsWhiteSpace(c) || char.IsControl(c)))
            {
                Util.Chat("Choose a match or enter a quest flag ID.", Util.ColorPink);
                return;
            }
            if (!CustomQuest.CustomQuests.Any(q => string.Equals(q.Flag, flag, StringComparison.OrdinalIgnoreCase)) &&
                trackedQuestFlags.Add(flag))
                SaveServerFlags("ServerTrackedQuests", trackedQuestFlags);
            selectedServerQuestFlag = flag;
            SetFlagPickerVisible(false);
            UpdateCustomQuestsList();
            CustomQuestsList.ScrollPosition = TrackedServerQuests().ToList().FindIndex(quest =>
                string.Equals(quest.Flag, flag, StringComparison.OrdinalIgnoreCase));
        }

        private void QuestFlagQuery_Change(object sender, EventArgs e)
        {
            if (!pickingFlag) return;
            selectedPickerFlag = null;
            RenderFlagMatches();
            questFlagMatches.ScrollPosition = 0;
        }

        private void QuestFlagMatches_Click(object sender, int row, int column)
        {
            if (!pickingFlag || row < 0 || row >= visibleFlagMatches.Count) return;
            selectedPickerFlag = visibleFlagMatches[row];
            RenderFlagMatches();
        }

        private void RenderFlagMatches()
        {
            if (!pickingFlag) return;
            string query = questFlagQuery.Text.Trim();
            visibleFlagMatches.Clear();
            visibleFlagMatches.AddRange(questNames.Keys
                .Where(flag => flag.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    FlagName(flag).IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                .OrderByDescending(flag => flag.StartsWith(query, StringComparison.OrdinalIgnoreCase))
                .ThenBy(flag => flag, StringComparer.OrdinalIgnoreCase).Take(200));
            for (int i = 0; i < visibleFlagMatches.Count; i++)
            {
                string flag = visibleFlagMatches[i];
                var row = i < questFlagMatches.RowCount ? questFlagMatches[i] : questFlagMatches.AddRow();
                SetText(row, 0, flag);
                SetText(row, 1, FlagName(flag));
                AssignSelected(row, string.Equals(flag, selectedPickerFlag, StringComparison.OrdinalIgnoreCase), QuestPickerColumns);
            }
            while (questFlagMatches.RowCount > visibleFlagMatches.Count) questFlagMatches.RemoveRow(questFlagMatches.RowCount - 1);
        }

        private static readonly List<int> QuestPickerColumns = new List<int> { 0, 1 };

        private static bool IsKillTask(string flag, string name) =>
            QuestFlag.KillTaskRegex.IsMatch(flag.ToLowerInvariant()) ||
            (name?.IndexOf("kill task", StringComparison.OrdinalIgnoreCase) ?? -1) >= 0;

        private void NoteTierEightTask(string flag, string name, string details)
        {
            if (!IsKillTask(flag, name)) return;
            var area = TierEightArea.Match(flag + " " + name + " " + details);
            if (area.Success) catalogTierEightTasks[flag] = area.Value;
        }

        private bool IsTierEightTask(string flag) =>
            tierEightTasks.Contains(flag) || catalogTierEightTasks.ContainsKey(flag);

        private void UpdateKillTasks()
        {
            if (!QuestState.HasRequestedRefresh) QuestFlag.Refresh();
            UpdateServerQuestTools();
            if (renderedKillTaskRevision != QuestState.Revision) RenderKillTasks();
        }

        private void ServerQuestTab_Change(object sender, EventArgs e) => RenderKillTasks();

        private void KillTaskSearch_Change(object sender, EventArgs e)
        {
            RenderKillTasks();
            int tab = killTaskNotebook.CurrentTab;
            if (tab >= 0 && tab < killTaskLists.Length) killTaskLists[tab].ScrollPosition = 0;
        }

        private void RenderKillTasks()
        {
            int tab = killTaskNotebook.CurrentTab;
            if (tab < 0 || tab >= killTaskLists.Length || killTaskLists[tab] == null) return;
            var list = killTaskLists[tab];
            renderedKillTaskRevision = QuestState.Revision;
            string query = killTaskSearch[tab].Text.Trim();
            visibleKillTasks.Clear();
            visibleKillTasks.AddRange(questNames.Keys.Concat(selectedKillTasks).Concat(tierEightTasks)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Where(flag => IsKillTask(flag, FlagName(flag)) ||
                    selectedKillTasks.Contains(flag) || tierEightTasks.Contains(flag))
                .Where(flag => tab == 0 || (tab == 1 ? IsTierEightTask(flag) : selectedKillTasks.Contains(flag)))
                .Where(flag => flag.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    FlagName(flag).IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    (catalogTierEightTasks.TryGetValue(flag, out string area) && area.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0))
                .OrderBy(FlagName, StringComparer.OrdinalIgnoreCase).ThenBy(flag => flag, StringComparer.OrdinalIgnoreCase));
            if (!visibleKillTasks.Contains(selectedKillTask, StringComparer.OrdinalIgnoreCase)) selectedKillTask = null;
            for (int i = 0; i < visibleKillTasks.Count; i++)
            {
                string flag = visibleKillTasks[i];
                var row = i < list.RowCount ? list[i] : list.AddRow();
                QuestFlag.QuestFlags.TryGetValue(flag, out QuestFlag data);
                SetText(row, 0, FlagName(flag));
                SetText(row, 1, data == null ? "" : data.MaxSolves > 0 ? $"{data.Solves}/{data.MaxSolves}" : data.Solves.ToString());
                SetText(row, 2, selectedKillTasks.Contains(flag) ? "Selected" : "");
                SetText(row, 3, IsTierEightTask(flag) ? "T8" : "");
                AssignSelected(row, string.Equals(flag, selectedKillTask, StringComparison.OrdinalIgnoreCase), KillTaskColumns);
            }
            while (list.RowCount > visibleKillTasks.Count) list.RemoveRow(list.RowCount - 1);
            killTaskSelect[tab].Text = selectedKillTask != null && selectedKillTasks.Contains(selectedKillTask) ? "Unselect Task" : "Select Task";
            killTaskTier[tab].Text = (selectedKillTask != null && catalogTierEightTasks.ContainsKey(selectedKillTask)) ? "T8 Area" :
                tierEightTasks.Contains(selectedKillTask) ? "Clear T8" : "Mark T8";
        }

        private static readonly List<int> KillTaskColumns = new List<int> { 0, 1, 2, 3 };

        private void KillTaskList_Click(object sender, int row, int column)
        {
            if (row < 0 || row >= visibleKillTasks.Count) return;
            selectedKillTask = visibleKillTasks[row];
            RenderKillTasks();
            ShowKillTaskDirections(selectedKillTask);
        }

        private void ShowKillTaskDirections(string flag)
        {
            var custom = CustomQuest.CustomQuests.FirstOrDefault(quest =>
                string.Equals(quest.Flag, flag, StringComparison.OrdinalIgnoreCase));
            var catalog = QuestCatalog.Quests.FirstOrDefault(quest =>
                string.Equals(quest.Flag, flag, StringComparison.OrdinalIgnoreCase));
            string directions = !string.IsNullOrWhiteSpace(custom?.Hint) ? custom.Hint : catalog?.Hint;
            string title = $"{FlagName(flag)} [{flag}]";
            string info = catalog?.Info;
            if (!string.IsNullOrWhiteSpace(directions))
            {
                string details = string.IsNullOrWhiteSpace(info) ? directions : $"{info} {directions}";
                Util.ThinkQuestDirections($"{title}: {details}", directions);
                return;
            }

            if (string.IsNullOrWhiteSpace(info) && QuestFlag.QuestFlags.TryGetValue(flag, out var discovered))
                info = discovered.Description;
            string url = !string.IsNullOrWhiteSpace(custom?.Url) ? custom.Url : catalog?.Url;
            string message = string.IsNullOrWhiteSpace(info)
                ? $"{title}: No flagging or hunting directions recorded."
                : $"{title}: {info} No route coordinates recorded.";
            if (string.IsNullOrWhiteSpace(url)) Util.Think(message);
            else Util.ThinkQuestUrl($"{message} {url}", url);
        }

        private void KillTaskSelect_Hit(object sender, EventArgs e) =>
            ToggleKillTask(selectedKillTasks, "ServerSelectedKillTasks");

        private void KillTaskTier_Hit(object sender, EventArgs e)
        {
            if ((selectedKillTask != null && catalogTierEightTasks.ContainsKey(selectedKillTask)))
            {
                Util.Chat("This task matches a T8 area in the quest catalog.", Util.ColorPink);
                return;
            }
            ToggleKillTask(tierEightTasks, "ServerTierEightTasks");
        }

        private void ToggleKillTask(HashSet<string> flags, string key)
        {
            if (selectedKillTask == null)
            {
                Util.Chat("Click a kill task first.", Util.ColorPink);
                return;
            }
            if (!flags.Remove(selectedKillTask)) flags.Add(selectedKillTask);
            SaveServerFlags(key, flags);
            RenderKillTasks();
        }
    }
}
