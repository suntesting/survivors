using Godot;
using System;
using System.Collections.Generic;

namespace Survivors
{
    /// <summary>
    /// Minimal choice-of-3 upgrade popup (GDD section 3). Built entirely via
    /// code -- see PlayerController.cs for why the alpha avoids hand-authored
    /// .tscn scene files. Swap for real UI art later without touching
    /// UpgradeManager's logic. Stays interactive while the game is paused
    /// (ProcessMode.Always) since showing this IS what pauses the game.
    /// </summary>
    public partial class UpgradeChoiceUI : CanvasLayer
    {
        private VBoxContainer _buttonList;
        private Action<UpgradeDefinition> _onChosen;

        public override void _Ready()
        {
            ProcessMode = ProcessModeEnum.Always;

            var panel = new Panel
            {
                AnchorLeft = 0.2f,
                AnchorRight = 0.8f,
                AnchorTop = 0.3f,
                AnchorBottom = 0.7f
            };
            AddChild(panel);

            var vbox = new VBoxContainer
            {
                AnchorLeft = 0f,
                AnchorRight = 1f,
                AnchorTop = 0f,
                AnchorBottom = 1f,
                OffsetLeft = 16,
                OffsetRight = -16,
                OffsetTop = 16,
                OffsetBottom = -16
            };
            panel.AddChild(vbox);

            var title = new Label { Text = "Choose an upgrade" };
            vbox.AddChild(title);

            _buttonList = new VBoxContainer();
            vbox.AddChild(_buttonList);

            Visible = false;
        }

        public void ShowChoices(List<UpgradeDefinition> choices, Action<UpgradeDefinition> onChosen)
        {
            _onChosen = onChosen;

            foreach (Node child in _buttonList.GetChildren())
            {
                child.QueueFree();
            }

            foreach (var choice in choices)
            {
                var button = new Button { Text = $"{choice.DisplayName} -- {choice.Description}" };
                button.Pressed += () => OnButtonPressed(choice);
                _buttonList.AddChild(button);
            }

            Visible = true;
            Sfx.Play(SoundId.UpgradeOffer);
        }

        private void OnButtonPressed(UpgradeDefinition choice)
        {
            Visible = false;
            _onChosen?.Invoke(choice);
        }
    }
}
