using VirindiViewService.Controls;

namespace OracleOfDereth
{
    partial class MainView
    {
        // Status HUD
        public HudStaticText SummoningText { get; private set; }
        public HudStaticText LockpickText { get; private set; }
        public HudStaticText LifeText { get; private set; }
        public HudStaticText MeleeDText { get; private set; }
        public HudStaticText BuffsText { get; private set; }
        public HudStaticText BeersText { get; private set; }
        public HudStaticText HouseText { get; private set; }
        public HudStaticText PagesText { get; private set; }
        public HudStaticText RareText { get; private set; }
        public HudStaticText DestructionText { get; private set; }
        public HudStaticText RegenText { get; private set; }
        public HudStaticText ProtectionText { get; private set; }
        public HudStaticText CisText { get; private set; }

        private void InitStatusHud()
        {
            BuffsText = (HudStaticText)view["BuffsText"];
            BeersText = (HudStaticText)view["BeersText"];
            HouseText = (HudStaticText)view["HouseText"];
            PagesText = (HudStaticText)view["PagesText"];

            SummoningText = (HudStaticText)view["SummoningText"];
            LockpickText = (HudStaticText)view["LockpickText"];
            LifeText = (HudStaticText)view["LifeText"];
            MeleeDText = (HudStaticText)view["MeleeDText"];

            RareText = (HudStaticText)view["RareText"];
            DestructionText = (HudStaticText)view["DestructionText"];
            RegenText = (HudStaticText)view["RegenText"];
            ProtectionText = (HudStaticText)view["ProtectionText"];
            CisText = (HudStaticText)view["CisText"];

            textStyle.SetFontHeight(BuffsText, 10);
            textStyle.SetFontHeight(BeersText, 10);
            textStyle.SetFontHeight(HouseText, 10);
            textStyle.SetFontHeight(PagesText, 10);

            textStyle.SetFontHeight(SummoningText, 10);
            textStyle.SetFontHeight(LockpickText, 10);
            textStyle.SetFontHeight(LifeText, 10);
            textStyle.SetFontHeight(MeleeDText, 10);

            textStyle.SetFontHeight(RareText, 10);
            textStyle.SetFontHeight(DestructionText, 10);
            textStyle.SetFontHeight(RegenText, 10);
            textStyle.SetFontHeight(ProtectionText, 10);
            textStyle.SetFontHeight(CisText, 10);
        }

        public void UpdateHud()
        {
            BuffsText.Text = Hud.BuffsText();
            HouseText.Text = Hud.HouseText();
            BeersText.Text = Hud.BeersText();
            PagesText.Text = Hud.PagesText();

            LockpickText.Text = Hud.LockpickText();
            SummoningText.Text = Hud.SummoningText();
            LifeText.Text = Hud.LifeText();
            MeleeDText.Text = Hud.MeleeDText();

            RareText.Text = Hud.RareText();

            DestructionText.Text = Hud.DestructionText();
            RegenText.Text = Hud.RegenText();
            ProtectionText.Text = Hud.ProtectionText();
            CisText.Text = Hud.CisText();
        }
    }
}
