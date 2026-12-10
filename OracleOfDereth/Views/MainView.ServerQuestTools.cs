using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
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
        private HudTabView serverQuestNotebook, killTaskNotebook;
        private HudButton addQuest, saveQuestFlag;
        private HudTextBox questFlagQuery;
        private HudList questFlagMatches;
        private string selectedKillTask;
        private int questToolsRevision = -1;
        private bool pickingFlag;

        private static string ServerQuestSetting(string key) => key +
            BitConverter.ToString(Encoding.UTF8.GetBytes(Server.Name.ToLowerInvariant())).Replace("-", "");

        private static HashSet<string> LoadServerFlags(string key) => new HashSet<string>(
            SettingsFile.GetSetting(ServerQuestSetting(key), "").Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries),
            StringComparer.OrdinalIgnoreCase);

        private static void SaveServerFlags(string key, IEnumerable<string> values) =>
            SettingsFile.PutSetting(ServerQuestSetting(key), string.Join("\n", values.OrderBy(value => value, StringComparer.OrdinalIgnoreCase)));

        private void InitServerQuestTools()
        {
            trackedQuestFlags = LoadServerFlags("ServerTrackedQuests");
            selectedKillTasks = LoadServerFlags("ServerSelectedKillTasks");
            tierEightTasks = LoadServerFlags("ServerTierEightTasks");
            serverQuestNotebook = (HudTabView)view["ServerQuestNotebook"];
            killTaskNotebook = (HudTabView)view["KillTaskNotebook"];
            addQuest = (HudButton)view["CustomQuestAdd"];
            saveQuestFlag = (HudButton)view["CustomQuestSaveFlag"];
            questFlagQuery = (HudTextBox)view["CustomQuestFlagSearch"];
            questFlagMatches = (HudList)view["CustomQuestFlagMatches"];
            SetFlagPickerVisible(false);
            addQuest.Hit += AddQuest_Hit;
            saveQuestFlag.Hit += SaveQuestFlag_Hit;
            questFlagQuery.Change += QuestFlagQuery_Change;
            questFlagMatches.Click += QuestFlagMatches_Click;
            serverQuestNotebook.OpenTabChange += ServerQuestTab_Change;
            killTaskNotebook.OpenTabChange += ServerQuestTab_Change;
            for (int i = 0; i < KillTaskPages.Length; i++)
            {
                string page = KillTaskPages[i];
                killTaskLists[i] = (HudList)view["KillTaskList" + page];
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
            if (saveQuestFlag != null) saveQuestFlag.Hit -= SaveQuestFlag_Hit;
            if (questFlagQuery != null) questFlagQuery.Change -= QuestFlagQuery_Change;
            if (questFlagMatches != null) questFlagMatches.Click -= QuestFlagMatches_Click;
            if (serverQuestNotebook != null) serverQuestNotebook.OpenTabChange -= ServerQuestTab_Change;
            if (killTaskNotebook != null) killTaskNotebook.OpenTabChange -= ServerQuestTab_Change;
            for (int i = 0; i < KillTaskPages.Length; i++)
            {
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
                yield return new CustomQuest { Flag = flag, Name = FlagName(flag), Server = Server.Name };
            }
        }

        private string FlagName(string flag) =>
            questNames.TryGetValue(flag, out string name) && !string.IsNullOrWhiteSpace(name) ? name : flag;

        private void UpdateServerQuestTools()
        {
            if (serverQuestNotebook == null || questToolsRevision == QuestState.Revision) return;
            questToolsRevision = QuestState.Revision;
            questNames.Clear();
            foreach (var quest in QuestCatalog.Quests)
                if (!string.IsNullOrEmpty(quest.Flag)) questNames[quest.Flag] = quest.Name;
            foreach (var quest in CustomQuest.CustomQuests)
                questNames[quest.Flag] = quest.Name;
            foreach (var flag in QuestFlag.QuestFlags.Values)
                if (!questNames.ContainsKey(flag.Key) || string.IsNullOrWhiteSpace(questNames[flag.Key]))
                    questNames[flag.Key] = flag.Description;
            RenderServerQuestTool();
        }

        private void SetFlagPickerVisible(bool visible)
        {
            pickingFlag = visible;
            questFlagQuery.Visible = visible;
            questFlagMatches.Visible = visible;
            saveQuestFlag.Visible = visible;
            CustomQuestsList.Visible = !visible;
            view["CustomQuestsName"].Visible = !visible;
            view["CustomQuestsReady"].Visible = !visible;
            view["CustomQuestsSolves"].Visible = !visible;
            addQuest.Text = visible ? "Cancel" : "Add";
        }

        private void AddQuest_Hit(object sender, EventArgs e)
        {
            SetFlagPickerVisible(!pickingFlag);
            if (pickingFlag)
            {
                questFlagQuery.Text = "";
                RenderFlagMatches();
            }
        }

        private void SaveQuestFlag_Hit(object sender, EventArgs e)
        {
            string flag = questFlagQuery.Text.Trim();
            if (flag.Length == 0 || flag.Length > 160 || flag.Any(c => char.IsWhiteSpace(c) || char.IsControl(c)))
            {
                Util.Chat("Choose a match or enter a quest flag ID.", Util.ColorPink);
                return;
            }
            if (!CustomQuest.CustomQuests.Any(q => string.Equals(q.Flag, flag, StringComparison.OrdinalIgnoreCase)) &&
                trackedQuestFlags.Add(flag))
                SaveServerFlags("ServerTrackedQuests", trackedQuestFlags);
            SetFlagPickerVisible(false);
            UpdateCustomQuestsList();
        }

        private void QuestFlagQuery_Change(object sender, EventArgs e) => RenderFlagMatches();

        private void QuestFlagMatches_Click(object sender, int row, int column)
        {
            if (row >= 0 && row < visibleFlagMatches.Count)
                questFlagQuery.Text = visibleFlagMatches[row];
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
            }
            while (questFlagMatches.RowCount > visibleFlagMatches.Count) questFlagMatches.RemoveRow(questFlagMatches.RowCount - 1);
            questFlagMatches.ScrollPosition = 0;
        }

        private void ServerQuestTab_Change(object sender, EventArgs e) => RenderServerQuestTool();

        private void RenderServerQuestTool()
        {
            if (serverQuestNotebook.CurrentTab == 1) RenderKillTasks();
            else RenderFlagMatches();
        }

        private void RenderKillTasks()
        {
            int tab = killTaskNotebook.CurrentTab;
            if (tab < 0 || tab >= killTaskLists.Length || killTaskLists[tab] == null) return;
            var list = killTaskLists[tab];
            visibleKillTasks.Clear();
            visibleKillTasks.AddRange(questNames.Keys.Concat(selectedKillTasks).Concat(tierEightTasks)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Where(flag => QuestFlag.KillTaskRegex.IsMatch(flag.ToLowerInvariant()) ||
                    FlagName(flag).IndexOf("kill task", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    selectedKillTasks.Contains(flag) || tierEightTasks.Contains(flag))
                .Where(flag => tab == 0 || (tab == 1 ? tierEightTasks.Contains(flag) : selectedKillTasks.Contains(flag)))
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
                SetText(row, 3, tierEightTasks.Contains(flag) ? "T8" : "");
                AssignSelected(row, string.Equals(flag, selectedKillTask, StringComparison.OrdinalIgnoreCase), KillTaskColumns);
            }
            while (list.RowCount > visibleKillTasks.Count) list.RemoveRow(list.RowCount - 1);
            killTaskSelect[tab].Text = selectedKillTask != null && selectedKillTasks.Contains(selectedKillTask) ? "Unselect Task" : "Select Task";
            killTaskTier[tab].Text = selectedKillTask != null && tierEightTasks.Contains(selectedKillTask) ? "Clear T8" : "Mark T8";
        }

        private static readonly List<int> KillTaskColumns = new List<int> { 0, 1, 2, 3 };

        private void KillTaskList_Click(object sender, int row, int column)
        {
            if (row < 0 || row >= visibleKillTasks.Count) return;
            selectedKillTask = visibleKillTasks[row];
            RenderKillTasks();
        }

        private void KillTaskSelect_Hit(object sender, EventArgs e) =>
            ToggleKillTask(selectedKillTasks, "ServerSelectedKillTasks");

        private void KillTaskTier_Hit(object sender, EventArgs e) =>
            ToggleKillTask(tierEightTasks, "ServerTierEightTasks");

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
