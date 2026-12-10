using System;
using System.Collections.Generic;
using System.Linq;
using VirindiViewService.Controls;

namespace OracleOfDereth
{
    partial class MainView
    {
        private static readonly List<int> CustomQuestTextColumns = new List<int> { 1, 2, 3, 4 };
        public HudList CustomQuestsList { get; private set; }
        public HudButton CustomQuestsRefresh { get; private set; }

        private void InitCustomQuests()
        {
            CustomQuestsRefresh = (HudButton)view["CustomQuestsRefresh"];
            CustomQuestsRefresh.Hit += QuestFlagsRefresh_Hit;

            CustomQuestsList = (HudList)view["CustomQuestsList"];
            CustomQuestsList.Click += CustomQuestsList_Click;
            CustomQuestsList.ClearRows();
            InitServerQuestTools();
        }

        private void DisposeCustomQuests()
        {
            DisposeServerQuestTools();
            if (CustomQuestsList != null) CustomQuestsList.Click -= CustomQuestsList_Click;
            if (CustomQuestsRefresh != null) CustomQuestsRefresh.Hit -= QuestFlagsRefresh_Hit;
        }

        public void UpdateCustomQuests()
        {
            if (!QuestState.HasRequestedRefresh) { QuestFlag.Refresh(); }
            UpdateServerQuestTools();
            UpdateCustomQuestsList();
        }

        private void UpdateCustomQuestsList()
        {
            if (pickingFlag) return;
            List<CustomQuest> customQuests = TrackedServerQuests().ToList();

            for (int x = 0; x < customQuests.Count; x++)
            {
                HudList.HudListRowAccessor row;

                if (x >= CustomQuestsList.RowCount)
                {
                    row = CustomQuestsList.AddRow();

                    ((HudStaticText)row[2]).TextAlignment = VirindiViewService.WriteTextFormats.Right;
                    ((HudStaticText)row[3]).TextAlignment = VirindiViewService.WriteTextFormats.Right;
                }
                else
                {
                    row = CustomQuestsList[x];
                }

                // Update
                CustomQuest customQuest = customQuests[x];
                QuestFlag.QuestFlags.TryGetValue(customQuest.Flag, out QuestFlag questFlag);

                AssignImage((HudPictureBox)row[0], customQuest.IsComplete());
                SetText(row, 1, customQuest.Name);

                if (questFlag == null)
                {
                    SetText(row, 2, "ready");
                    SetText(row, 3, "");
                }
                else
                {
                    SetText(row, 2, questFlag.NextAvailable());
                    SetText(row, 3, $"{questFlag.Solves}");
                }

                SetText(row, 4, customQuest.Flag);
                AssignSelected(row, string.Equals(customQuest.Flag, selectedServerQuestFlag, StringComparison.OrdinalIgnoreCase), CustomQuestTextColumns);
            }

            // Trim stale rows (e.g. if the list shrinks)
            while (CustomQuestsList.RowCount > customQuests.Count) { CustomQuestsList.RemoveRow(CustomQuestsList.RowCount - 1); }
        }

        private void CustomQuestsList_Click(object sender, int row, int col)
        {
            if (pickingFlag || row < 0 || row >= CustomQuestsList.RowCount) return;
            string flag = ((HudStaticText)CustomQuestsList[row][4]).Text;
            selectedServerQuestFlag = flag;
            UpdateCustomQuestsList();

            CustomQuest customQuest = TrackedServerQuests().FirstOrDefault(x => string.Equals(x.Flag, flag, StringComparison.OrdinalIgnoreCase));
            if (customQuest == null) { return; }

            QuestFlag.QuestFlags.TryGetValue(flag, out QuestFlag questFlag);

            // Quest URL
            if (col == 0 && customQuest.Url.Length > 0)
            {
                Util.ThinkQuestUrl($"{customQuest.Name}: {customQuest.Url}", customQuest.Url);
            }

            // Quest Hint
            if (col == 1 && customQuest.Hint.Length > 0)
            {
                Util.ThinkQuestDirections($"{customQuest.Name}: {customQuest.Hint}", customQuest.Hint);
            }

            // Quest Flag
            if (col >= 2)
            {
                if (questFlag == null)
                {
                    Util.Chat($"{flag}: Never completed", Util.ColorPink);
                }
                else
                {
                    Util.Chat($"{questFlag.ToString()}", Util.ColorPink);
                }
            }
        }
    }
}
