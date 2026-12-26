using System;

namespace Survivors
{
    /// <summary>The first screen: Start, Settings, Quit.</summary>
    public partial class TitleScreen : MenuScreen
    {
        private Action _onStart, _onSettings;

        protected override void Build()
        {
            var column = CentredColumn(320);
            column.AddChild(MakeLabel("SURVIVORS", 64, MenuTheme.Gold, true));
            column.AddChild(MakeButton("Start", () => { Visible = false; _onStart(); }));
            column.AddChild(MakeButton("Settings", () => { Visible = false; _onSettings(); }));
            column.AddChild(MakeButton("Quit", () => GetTree().Quit()));
        }

        public void Open(Action onStart, Action onSettings)
        {
            (_onStart, _onSettings) = (onStart, onSettings);
            Visible = true;
        }
    }
}
