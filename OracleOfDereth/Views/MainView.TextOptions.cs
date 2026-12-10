using System;
using VirindiViewService.Controls;

namespace OracleOfDereth
{
    partial class MainView
    {
        private HudButton textOptions;
        private HudCombo textSize;
        private HudCheckBox boldText;

        private void InitTextOptions()
        {
            textOptions = (HudButton)view["OracleTextOptions"];
            textSize = (HudCombo)view["OracleTextSize"];
            boldText = (HudCheckBox)view["OracleBoldText"];
            textSize.AddItem("Default", "Default");
            textSize.AddItem("Large", "Large");
            textSize.AddItem("Extra Large", "Extra Large");
            textSize.Current = textStyle.Size;
            boldText.Checked = textStyle.Bold;
            textSize.Visible = false;
            boldText.Visible = false;
            textOptions.Hit += TextOptions_Hit;
            textSize.Change += TextSize_Change;
            boldText.Change += BoldText_Change;
        }

        private void DisposeTextOptions()
        {
            if (textOptions != null) textOptions.Hit -= TextOptions_Hit;
            if (textSize != null) textSize.Change -= TextSize_Change;
            if (boldText != null) boldText.Change -= BoldText_Change;
        }

        private void TextOptions_Hit(object sender, EventArgs e)
        {
            bool show = !textSize.Visible;
            textSize.Visible = show;
            boldText.Visible = show;
            textOptions.Text = show ? "Hide Text Settings" : "I'm Blind";
        }

        private void TextSize_Change(object sender, EventArgs e) => textStyle.SetSize(textSize.Current);

        private void BoldText_Change(object sender, EventArgs e) => textStyle.SetBold(boldText.Checked);
    }
}
