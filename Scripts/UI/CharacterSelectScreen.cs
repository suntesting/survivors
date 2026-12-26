using System;

namespace Survivors
{
    /// <summary>Pick a contestant. Those that aren't playable yet are shown but can't be picked.</summary>
    public partial class CharacterSelectScreen : MenuScreen
    {
        private Action _onPlay, _onSkillTree, _onBack;

        protected override void Build()
        {
            var column = CentredColumn(420);
            column.AddChild(MakeLabel("CHOOSE YOUR CONTESTANT", 32, MenuTheme.Gold, true));
            foreach (var info in ClassData.All)
            {
                var button = MakeButton(info.Name, () => SaveManager.Instance.SelectClass(info.Id));
                button.Disabled = !info.Playable;
                column.AddChild(button);
            }
            column.AddChild(MakeButton("Choose Stage", () => { Visible = false; _onPlay(); }));
            column.AddChild(MakeButton("Skill Tree", () => { Visible = false; _onSkillTree(); }));
            column.AddChild(MakeButton("Back", () => { Visible = false; _onBack(); }));
        }

        public void Open(Action onPlay, Action onSkillTree, Action onBack)
        {
            (_onPlay, _onSkillTree, _onBack) = (onPlay, onSkillTree, onBack);
            Visible = true;
        }
    }
}
