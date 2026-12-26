using Godot;
using System;
using System.Collections.Generic;

namespace Survivors
{
    /// <summary>Pick a stage and a round length, then start the show. Sets GameModeConfig.</summary>
    public partial class StageSelectScreen : MenuScreen
    {
        private Action _onStart, _onBack;
        private readonly List<(StageInfo Stage, Button Button)> _stages = new();

        protected override void Build()
        {
            var column = CentredColumn(420);
            column.AddChild(MakeLabel("CHOOSE YOUR STAGE", 32, MenuTheme.Gold, true));
            foreach (var stage in StageData.All)
            {
                var button = MakeButton(stage.Name, () => GameModeConfig.Instance.CurrentStage = stage.Id);
                _stages.Add((stage, button));
                column.AddChild(button);
            }
            column.AddChild(MakeButton("Start Show", () => { Visible = false; _onStart(); }));
            column.AddChild(MakeButton("Back", () => { Visible = false; _onBack(); }));
        }

        public void Open(Action onStart, Action onBack)
        {
            (_onStart, _onBack) = (onStart, onBack);
            foreach (var (stage, button) in _stages) button.Disabled = !SaveManager.Instance.IsStageUnlocked(stage.Id);
            Visible = true;
        }
    }
}
