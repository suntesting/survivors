using Godot;
using System;
using System.Collections.Generic;

namespace Survivors
{
    /// <summary>The selected class's permanent tree: spend points, take them back.</summary>
    public partial class SkillTreeScreen : MenuScreen
    {
        private Action _onDone;
        private readonly Dictionary<string, Button> _buttons = new();

        protected override void Build()
        {
            var column = CentredColumn(560);
            column.AddChild(MakeLabel("SKILL TREE", 32, MenuTheme.Gold, true));
            foreach (var node in SkillTreeData.For(ClassData.DefaultId))
            {
                var button = MakeButton(node.DisplayName, () => SaveManager.Instance.TrySpendPoint(node.Id), 14);
                _buttons[node.Id] = button;
                column.AddChild(button);
            }
            column.AddChild(MakeButton("Done", () => { Visible = false; _onDone(); }));
        }

        public void Open(Action onDone)
        {
            _onDone = onDone;
            Visible = true;
        }
    }
}
