using Godot;
using System.Collections.Generic;

namespace Survivors
{
    /// <summary>
    /// The show's host: a short line that slides in under the clock at big moments.
    /// One at a time, never while the game is paused, and it never takes the mouse.
    /// </summary>
    public partial class Announcer : Control
    {
        private const float ShowSeconds = 2f, SlideSeconds = 0.22f, StaleSeconds = 5f;
        private const float Top = 122f, LowHealth = 0.3f, HealthRearm = 0.55f;
        private const float LowHealthRestSeconds = 20f;

        private readonly record struct Line(string Text, Color Color, bool Urgent, bool Cheer);

        private readonly List<(Line Line, float Waited)> _waiting = new();
        private readonly HashSet<EnemyKind> _met = new();
        private PanelContainer _banner;
        private Label _label;
        private Color _color;
        private float _age = -1f; // below zero: nothing on screen
        private float _untilLook, _healthRest, _secondsLeft;
        private int _nextKills;
        private bool _lowArmed, _minuteSaid, _finalSaid;

        public override void _Ready()
        {
            ProcessMode = ProcessModeEnum.Always; // so that it can get out of the way of a pause
            MouseFilter = MouseFilterEnum.Ignore;
            SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            ClipContents = false;

            _banner = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore, Visible = false };
            AddChild(_banner);
            _label = new Label { MouseFilter = MouseFilterEnum.Ignore, HorizontalAlignment = HorizontalAlignment.Center };
            _label.AddThemeFontSizeOverride("font_size", 34);
            _label.AddThemeConstantOverride("outline_size", 8);
            _label.AddThemeColorOverride("font_outline_color", MenuTheme.Night);
            _banner.AddChild(_label);

            RoundManager.Instance.RoundStarted += OnRoundStarted;
            RoundManager.Instance.TimeRemainingChanged += OnTimeRemaining;
            XPManager.Instance.LeveledUp += OnLeveledUp;
        }

        private void OnRoundStarted()
        {
            _waiting.Clear();
            _met.Clear();
            _age = -1f;
            _banner.Visible = false;
            _nextKills = 50;
            _healthRest = 0f;
            _lowArmed = true;
            _secondsLeft = RoundManager.Instance.RoundLengthSeconds;
            _minuteSaid = _secondsLeft <= 75f; // too short a round to make a fuss about
            _finalSaid = false;
            Say(Pick("LIGHTS! CAMERA! SURVIVE!", "YOU'RE ON THE AIR!", "LET'S MAKE SOME MONEY!"), MenuTheme.Gold, cheer: true);
        }

        private void OnTimeRemaining(float seconds)
        {
            _secondsLeft = seconds;
            if (!_minuteSaid && seconds <= 60f)
            {
                _minuteSaid = true;
                Say("ONE MINUTE ON THE CLOCK!", MenuTheme.Cyan, urgent: true);
            }
            if (!_finalSaid && seconds <= 10f && seconds > 0f)
            {
                _finalSaid = true;
                Say("TEN SECONDS! STAY ALIVE!", MenuTheme.Bad, urgent: true);
            }
        }

        private void OnLeveledUp(int levels)
        {
            int level = XPManager.Instance.Level;
            if (level % 4 != 2) return; // now and then, not every time
            Say(Pick($"LEVEL {level}! THE FANS LOVE IT!", $"LEVEL {level}! WHAT A CONTESTANT!", $"LEVEL {level}! RATINGS ARE UP!"),
                MenuTheme.Good, cheer: true);
        }

        public void OnHealth(float current, float max)
        {
            float fraction = max > 0f ? current / max : 0f;
            if (fraction > HealthRearm) _lowArmed = true;
            if (!_lowArmed || _healthRest > 0f || fraction >= LowHealth || current <= 0f) return;
            _lowArmed = false;
            _healthRest = LowHealthRestSeconds;
            Say(Pick("THIS COULD BE THE END!", "SOMEBODY CALL A MEDIC!", "HANG IN THERE, SUPERSTAR!"), MenuTheme.Bad, urgent: true);
        }

        private void Say(string text, Color color, bool urgent = false, bool cheer = false)
        {
            var line = new Line(text, color, urgent, cheer);
            if (urgent)
            {
                _waiting.Insert(0, (line, 0f));
                if (_age >= 0f) _age = -1f; // cut in, rather than pile on top
            }
            else if (_waiting.Count < 3)
            {
                _waiting.Add((line, 0f));
            }
        }

        public override void _Process(double delta)
        {
            bool live = !GetTree().Paused && RoundManager.Instance.IsRoundActive;
            Visible = live;
            if (!live) return;

            float dt = (float)delta;
            _healthRest -= dt;
            _untilLook -= dt;
            if (_untilLook <= 0f)
            {
                _untilLook = 0.4f;
                LookAround();
            }

            for (int i = _waiting.Count - 1; i >= 0; i--)
            {
                var (line, waited) = _waiting[i];
                if (waited + dt > StaleSeconds && !line.Urgent) _waiting.RemoveAt(i); // old news
                else _waiting[i] = (line, waited + dt);
            }

            if (_age < 0f)
            {
                _banner.Visible = false;
                if (_waiting.Count == 0) return;
                Present(_waiting[0].Line);
                _waiting.RemoveAt(0);
            }
            _age += dt;
            if (_age >= ShowSeconds)
            {
                _age = -1f;
                _banner.Visible = false;
                return;
            }
            Slide();
        }

        private void Present(Line line)
        {
            _age = 0f;
            _color = line.Color;
            _label.Text = line.Text;
            _label.AddThemeColorOverride("font_color", line.Color);
            var box = MenuTheme.Box(new Color(MenuTheme.Panel, 0.82f), line.Color, 3, 10, 6);
            box.ContentMarginLeft = box.ContentMarginRight = 28f;
            _banner.AddThemeStyleboxOverride("panel", box);
            _banner.ResetSize();
            _banner.Visible = true;
            if (line.Cheer) Sfx.Play(SoundId.Crowd);
        }

        // In from the left, a short hold in the middle, out to the right.
        private void Slide()
        {
            float width = Size.X, own = _banner.Size.X, middle = (width - own) / 2f;
            float x = middle;
            if (_age < SlideSeconds) x = Mathf.Lerp(-own, middle, Mathf.Ease(_age / SlideSeconds, 0.35f));
            else if (_age > ShowSeconds - SlideSeconds) x = Mathf.Lerp(middle, width, Mathf.Ease((_age - ShowSeconds + SlideSeconds) / SlideSeconds, 2.5f));
            _banner.Position = new Vector2(x, Top);
        }

        // New kinds of enemy, and kill milestones.
        private void LookAround()
        {
            if (_met.Count < 3)
            {
                foreach (Node node in GetTree().GetNodesInGroup("enemies"))
                {
                    if (node is not EnemyBase enemy || !_met.Add(enemy.Kind)) continue;
                    string name = EnemyData.Of(enemy.Stage, enemy.Kind).Name.ToUpperInvariant();
                    Say(enemy.Kind switch
                    {
                        EnemyKind.Runner => $"SPEED ROUND! HERE COMES THE {name}!",
                        EnemyKind.Brute => $"BIG TROUBLE: THE {name} IS HERE!",
                        _ => $"SAY HELLO TO THE {name}!"
                    }, enemy.Kind == EnemyKind.Brute ? MenuTheme.Pink : MenuTheme.Cyan);
                }
            }

            int kills = RoundManager.Instance.Record.TotalKills;
            if (kills < _nextKills) return;
            int reached = _nextKills;
            _nextKills = reached == 50 ? 100 : reached + 100;
            Say(reached switch
            {
                50 => "50 DOWN! THE CROWD GOES WILD!",
                100 => "100 KILLS! JACKPOT!",
                _ => $"{reached} KILLS! UNSTOPPABLE!"
            }, MenuTheme.Gold, cheer: true);
        }

        private static string Pick(params string[] lines) => lines[GD.Randi() % lines.Length];
    }
}
