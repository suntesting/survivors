using System;

namespace Survivors
{
    /// <summary>Graphics and sound options. Opened from the title screen.</summary>
    public partial class SettingsScreen : MenuScreen
    {
        private Action _onBack;

        protected override void Build()
        {
            var column = CentredColumn(420);
            column.AddChild(MakeLabel("SETTINGS", 40, MenuTheme.Gold, true));
            column.AddChild(MakeButton("Back", () => { Visible = false; _onBack(); }));
        }

        public void Open(Action onBack)
        {
            _onBack = onBack;
            Visible = true;
        }
    }
}
