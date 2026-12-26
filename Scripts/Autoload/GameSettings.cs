using Godot;
using System;

namespace Survivors
{
    /// <summary>
    /// Autoload. The graphics options: applies them at launch and whenever one
    /// changes, keeps them in user://settings.cfg, and shows the frame rate.
    /// Sfx keeps volume and mute in the same file, through Read and Write.
    /// Tests (--save-file) leave the player's file alone unless given --settings-file.
    /// </summary>
    public partial class GameSettings : Node
    {
        private const string DefaultFile = "user://settings.cfg";
        private const string Section = "graphics";

        private static GameSettings _instance;
        private static bool _fullscreen, _showFps;
        private static bool _vsync = true;
        private static float _renderScale = 1f;
        private static int _msaa; // samples: 0, 2 or 4

        private Label _fps;
        private double _untilFpsUpdate;

        public static bool Fullscreen
        {
            get => _fullscreen;
            set { _fullscreen = value; _instance?.ApplyWindowMode(); Save("fullscreen", value); }
        }

        public static bool VSync
        {
            get => _vsync;
            set { _vsync = value; _instance?.ApplyVSync(); Save("vsync", value); }
        }

        /// <summary>Resolution of the 3D picture as a fraction of the window's.</summary>
        public static float RenderScale
        {
            get => _renderScale;
            set { _renderScale = Mathf.Clamp(value, 0.25f, 1f); _instance?.ApplyQuality(); Save("render_scale", _renderScale); }
        }

        public static int Msaa
        {
            get => _msaa;
            set { _msaa = value; _instance?.ApplyQuality(); Save("msaa", value); }
        }

        public static bool ShowFps
        {
            get => _showFps;
            set { _showFps = value; _instance?.ApplyFps(); Save("show_fps", value); }
        }

        private static string FilePath =>
            DebugOptions.SettingsFile ?? (DebugOptions.SaveFile != null ? null : DefaultFile);

        /// <summary>The saved settings (empty if none yet), or null when settings aren't kept.</summary>
        public static ConfigFile Read()
        {
            string path = FilePath;
            if (path == null) return null;
            var file = new ConfigFile();
            if (Godot.FileAccess.FileExists(path)) file.Load(path);
            return file;
        }

        /// <summary>Changes some values in the settings file and leaves the rest as they were.</summary>
        public static void Write(Action<ConfigFile> change)
        {
            var file = Read();
            if (file == null) return;
            change(file);
            var error = file.Save(FilePath);
            if (error != Error.Ok) GD.PushWarning($"[GameSettings] Couldn't save the settings: {error}");
        }

        private static void Save(string key, Variant value) => Write(file => file.SetValue(Section, key, value));

        public override void _Ready()
        {
            _instance = this;
            ProcessMode = ProcessModeEnum.Always;

            var overlay = new CanvasLayer { Layer = 100 };
            AddChild(overlay);
            _fps = new Label
            {
                AnchorLeft = 1f, AnchorRight = 1f, AnchorTop = 1f, AnchorBottom = 1f,
                GrowHorizontal = Control.GrowDirection.Begin, GrowVertical = Control.GrowDirection.Begin,
                OffsetRight = -22f, OffsetBottom = -18f,
                HorizontalAlignment = HorizontalAlignment.Right,
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            _fps.AddThemeColorOverride("font_outline_color", Colors.Black);
            _fps.AddThemeConstantOverride("outline_size", 4);
            overlay.AddChild(_fps);

            var file = Read();
            if (file != null)
            {
                _fullscreen = (bool)file.GetValue(Section, "fullscreen", false);
                _vsync = (bool)file.GetValue(Section, "vsync", true);
                _renderScale = Mathf.Clamp((float)file.GetValue(Section, "render_scale", 1f), 0.25f, 1f);
                _msaa = (int)file.GetValue(Section, "msaa", 0);
                _showFps = (bool)file.GetValue(Section, "show_fps", false);
                // Only when saved, so command-line options still work on a fresh install.
                if (file.HasSectionKey(Section, "fullscreen")) ApplyWindowMode();
                if (file.HasSectionKey(Section, "vsync")) ApplyVSync();
                ApplyQuality();
            }
            ApplyFps();
        }

        public override void _Process(double delta)
        {
            _untilFpsUpdate -= delta;
            if (_untilFpsUpdate > 0) return;
            _untilFpsUpdate = 0.25;
            _fps.Text = $"{Engine.GetFramesPerSecond()} FPS";
        }

        private void ApplyWindowMode()
        {
            var mode = DisplayServer.WindowGetMode();
            bool isFull = mode is DisplayServer.WindowMode.Fullscreen or DisplayServer.WindowMode.ExclusiveFullscreen;
            if (isFull == _fullscreen) return; // a maximised window stays maximised
            DisplayServer.WindowSetMode(_fullscreen ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed);
        }

        private void ApplyVSync() =>
            DisplayServer.WindowSetVsyncMode(_vsync ? DisplayServer.VSyncMode.Enabled : DisplayServer.VSyncMode.Disabled);

        private void ApplyQuality()
        {
            var window = GetTree().Root;
            window.Scaling3DScale = _renderScale;
            window.Msaa3D = _msaa switch
            {
                4 => Viewport.Msaa.Msaa4X,
                2 => Viewport.Msaa.Msaa2X,
                _ => Viewport.Msaa.Disabled
            };
        }

        private void ApplyFps()
        {
            _fps.Visible = _showFps;
            SetProcess(_showFps);
            _untilFpsUpdate = 0;
        }
    }
}
