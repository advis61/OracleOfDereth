using Decal.Adapter;
using Decal.Adapter.Wrappers;
using Decal.Filters;
using MyClasses.MetaViewWrappers;
using MyClasses.MetaViewWrappers.DecalControls;
using MyClasses.MetaViewWrappers.VirindiViewServiceHudControls;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Authentication.ExtendedProtection.Configuration;
using System.Text;
using System.Threading.Tasks;
using VirindiViewService;
using VirindiViewService.Controls;

namespace OracleOfDereth
{
    class TargetView : IDisposable
    {
        readonly VirindiViewService.ViewProperties properties;
        readonly VirindiViewService.ControlGroup controls;
        readonly VirindiViewService.HudView view;
        private readonly OracleTextStyle textStyle;

        public HudStaticText TargetName { get; private set; }
        public HudList BuffsList { get; private set; }

        // Corrosion
        public HudFixedLayout CorrosionLayout { get; private set; }
        public HudPictureBox CorrosionIcon { get; private set; }
        public HudStaticText CorrosionText { get; private set; }

        // Corruption
        public HudFixedLayout CorruptionLayout { get; private set; }
        public HudPictureBox CorruptionIcon { get; private set; }
        public HudStaticText CorruptionText { get; private set; }
        
        // Curse
        public HudFixedLayout CurseLayout { get; private set; }
        public HudPictureBox CurseIcon { get; private set; }
        public HudStaticText CurseText { get; private set; }

        // Dest
        public HudFixedLayout DestLayout { get; private set; }
        public HudPictureBox DestIcon { get; private set; }
        public HudStaticText DestText { get; private set; }

        // Track last target
        private int LastTargetId = 0;

        public TargetView(OracleTextStyle textStyle)
        {
            this.textStyle = textStyle;
            try
            {
                // Create the view
                VirindiViewService.XMLParsers.Decal3XMLParser parser = new VirindiViewService.XMLParsers.Decal3XMLParser();
                parser.ParseFromResource("OracleOfDereth.targetView.xml", out properties, out controls);

                // Display the view
                view = new VirindiViewService.HudView(properties, controls);
                textStyle.Track(view);

                // Hide from Decal bar
                view.ShowInBar = false;

                // Corrosion
                CorrosionIcon = new HudPictureBox();
                CorrosionIcon.Image = 100691559; //  Corrosion icon
                CorrosionLayout = (HudFixedLayout)view["CorrosionIcon"];
                CorrosionLayout.AddControl(CorrosionIcon, new Rectangle(0, 3, 32, 32));

                CorrosionText = (HudStaticText)view["CorrosionText"];
                textStyle.SetFontHeight(CorrosionText, 10);
                CorrosionText.TextAlignment = VirindiViewService.WriteTextFormats.Center;

                // Corruption
                CorruptionIcon = new HudPictureBox();
                CorruptionIcon.Image = 100691561; // Corruption icon
                CorruptionLayout = (HudFixedLayout)view["CorruptionIcon"];
                CorruptionLayout.AddControl(CorruptionIcon, new Rectangle(0, 1, 28, 28));

                CorruptionText = (HudStaticText)view["CorruptionText"];
                textStyle.SetFontHeight(CorruptionText, 10);
                CorruptionText.TextAlignment = VirindiViewService.WriteTextFormats.Center;

                // Curse
                CurseIcon = new HudPictureBox();
                CurseIcon.Image = 100691551; // Curse icon
                CurseLayout = (HudFixedLayout)view["CurseIcon"];
                CurseLayout.AddControl(CurseIcon, new Rectangle(0, 1, 28, 28));

                CurseText = (HudStaticText)view["CurseText"];
                textStyle.SetFontHeight(CurseText, 10);
                CurseText.TextAlignment = VirindiViewService.WriteTextFormats.Center;

                // Dest
                DestIcon = new HudPictureBox();
                DestIcon.Image = 100670995; // Dest icon
                DestLayout = (HudFixedLayout)view["DestIcon"];
                DestLayout.AddControl(DestIcon, new Rectangle(0, 1, 28, 28));

                DestText = (HudStaticText)view["DestText"];
                DestText.TextAlignment = VirindiViewService.WriteTextFormats.Center;
                DestText.TextColor = Target.DestructionColor;
                textStyle.SetFontHeight(DestText, 11);

                Update();
            }
            catch
            {
                // A failed constructor is never assigned to PluginCore, so clean up here.
                try { Dispose(); }
                catch (Exception cleanupError) { Util.Log(cleanupError); }
                throw;
            }
        }
        public void Update()
        {
            // Turned off in Settings — hide it and do no further work. Checked before the skill so
            // the window stays away on a void character too, and takes effect on the next tick
            // rather than needing a relog.
            if (Setting.VoidTargetWindow.IsNo) { view.Visible = false; return; }

            Skill skill = new Skill(CharFilterSkillType.VoidMagic);
            if(skill.IsUnKnown()) { view.Visible = false; return; }

            UpdateVisibility();
            if(view.Visible == false) { return; }

            UpdateSpells();
        }

        public void UpdateVisibility()
        {
            view.Visible = Target.GetCurrent().IsTarget();
        }

        // Track last-known colors locally to avoid reading HudStaticText.TextColor (throws NullReferenceException)
        private Color lastCorrosionColor = Color.White;
        private Color lastCorruptionColor = Color.White;
        private Color lastCurseColor = Color.White;

        public void UpdateSpells()
        {
            Target target = Target.GetCurrent();

            // Texts
            CorrosionText.Text = target.CorrosionText();
            CorruptionText.Text = target.CorruptionText();
            CurseText.Text = target.CurseText();
            DestText.Text = target.DestructionText();

            // Snapshot previous colors from our local tracking
            int before = new[] { lastCorrosionColor, lastCorruptionColor, lastCurseColor }.Count(color => color == Target.DestructionColor);

            // Compute new colors
            Color corrosionColor = target.CorrosionColor();
            Color corruptionColor = target.CorruptionColor();
            Color curseColor = target.CurseColor();

            // Apply colors
            CorrosionText.TextColor = corrosionColor;
            CorruptionText.TextColor = corruptionColor;
            CurseText.TextColor = curseColor;

            textStyle.SetFontHeight(CorrosionText, (corrosionColor == Target.DestructionColor ? 11 : 10));
            textStyle.SetFontHeight(CorruptionText, (corruptionColor == Target.DestructionColor ? 11 : 10));
            textStyle.SetFontHeight(CurseText, (curseColor == Target.DestructionColor ? 11 : 10));

            // Store for next tick
            lastCorrosionColor = corrosionColor;
            lastCorruptionColor = corruptionColor;
            lastCurseColor = curseColor;

            int after = new[] { corrosionColor, corruptionColor, curseColor }.Count(color => color == Target.DestructionColor);

            // Nice
            if(target.Id == LastTargetId && DestText.Text != "" && before == 2 && after == 3)
            {
                CorrosionText.Text = "N";
                CorruptionText.Text = "I";
                CurseText.Text = "C";
                DestText.Text = "E";
            }

            LastTargetId = target.Id;
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }
        protected virtual void Dispose(bool disposing)
        {
            if (disposing) view?.Dispose();
        }
    }
}
