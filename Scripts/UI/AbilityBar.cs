using Godot;

namespace Survivors
{
    /// <summary>The skill slots at the bottom of the screen: key, name, and a shade that drains as the cooldown ends.</summary>
    public partial class AbilityBar : HBoxContainer
    {
        private const float SlotWidth = 112f, SlotHeight = 60f;

        private static readonly Color ReadyColor = new("e0822f"), WaitingColor = new("5b6068");

        private PlayerAbilities _abilities;
        private readonly ColorRect[] _slots = new ColorRect[AbilityData.All.Count];
        private readonly ColorRect[] _shades = new ColorRect[AbilityData.All.Count];
        private readonly Label[] _status = new Label[AbilityData.All.Count];
        private readonly Label[] _keys = new Label[AbilityData.All.Count];

        public void Show(PlayerAbilities abilities)
        {
            _abilities = abilities;
            for (int i = 0; i < AbilityData.All.Count; i++) _slots[i].Visible = abilities.IsUnlocked(i);
            Size = Vector2.Zero; // shrinks back to the visible slots,
            SetAnchorsAndOffsetsPreset(LayoutPreset.CenterBottom, LayoutPresetMode.Minsize, 16); // and re-centres
        }

        public override void _Ready()
        {
            SetAnchorsAndOffsetsPreset(LayoutPreset.CenterBottom, LayoutPresetMode.Minsize, 16);
            GrowHorizontal = GrowDirection.Both;
            GrowVertical = GrowDirection.Begin;
            MouseFilter = MouseFilterEnum.Ignore;
            AddThemeConstantOverride("separation", 10);

            for (int i = 0; i < AbilityData.All.Count; i++)
            {
                var slot = new ColorRect
                {
                    CustomMinimumSize = new Vector2(SlotWidth, SlotHeight),
                    Color = new Color(0.08f, 0.09f, 0.11f, 0.8f),
                    MouseFilter = MouseFilterEnum.Ignore
                };
                AddChild(slot);
                _slots[i] = slot;
                _shades[i] = new ColorRect { Color = new Color(0f, 0f, 0f, 0.55f), MouseFilter = MouseFilterEnum.Ignore };
                slot.AddChild(_shades[i]);
                _keys[i] = Text(slot, AbilityData.All[i].Key.ToString(), 24, new Vector2(10, 2));
                _status[i] = Text(slot, "", 16, new Vector2(SlotWidth - 40, 8));
                Text(slot, AbilityData.All[i].Name, 14, new Vector2(10, 35));
            }
        }

        public override void _Process(double delta)
        {
            if (!IsInstanceValid(_abilities)) return;
            for (int i = 0; i < AbilityData.All.Count; i++)
            {
                float remaining = _abilities.CooldownRemaining(i);
                float height = SlotHeight * _abilities.CooldownFraction(i);
                _shades[i].Position = new Vector2(0, SlotHeight - height);
                _shades[i].Size = new Vector2(SlotWidth, height);
                _status[i].Text = remaining > 0f ? Mathf.CeilToInt(remaining).ToString() : "";
                _keys[i].Modulate = remaining > 0f ? WaitingColor : ReadyColor;
            }
        }

        private static Label Text(Control parent, string text, int size, Vector2 position)
        {
            var label = new Label { Text = text, Position = position };
            label.AddThemeFontSizeOverride("font_size", size);
            parent.AddChild(label);
            return label;
        }
    }
}
