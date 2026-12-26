using Godot;
using System.Globalization;

namespace Survivors
{
    /// <summary>
    /// Launch options for testing, passed after a bare "--" on the Godot command
    /// line. Ignored in release exports.
    ///   --round-seconds=30              play short rounds
    ///   --save-file=user://other.json   use a separate save file
    ///   --unlock-all                    open every stage and mode, without changing the save
    ///   --settings-file=user://x.cfg    use a separate settings file (with --save-file alone, none is used)
    /// </summary>
    public static class DebugOptions
    {
        /// <summary>Round length override, or null to use the selected mode's length.</summary>
        public static float? RoundSeconds =>
            float.TryParse(Find("--round-seconds="), NumberStyles.Float, CultureInfo.InvariantCulture, out float seconds) && seconds > 0f
                ? seconds
                : null;

        /// <summary>Save file override, or null to use the player's real save.</summary>
        public static string SaveFile => Find("--save-file=");

        /// <summary>Settings file override, or null.</summary>
        public static string SettingsFile => Find("--settings-file=");

        public static bool UnlockAll => Find("--unlock-all") != null;

        private static string Find(string prefix)
        {
            if (!OS.IsDebugBuild()) return null;
            foreach (string arg in OS.GetCmdlineUserArgs())
            {
                if (arg.StartsWith(prefix)) return arg.Substring(prefix.Length);
            }
            return null;
        }
    }
}
