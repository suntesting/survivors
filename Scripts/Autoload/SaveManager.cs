using Godot;
using System;
using System.Collections.Generic;
using System.Text.Json;

namespace Survivors
{
    /// <summary>
    /// Autoload singleton. Persists meta-progression between rounds (GDD section 7):
    /// how many skill points the player has banked, how many are already spent into
    /// each skill-tree node, and lifetime XP earned (kept as a stat, not currently
    /// spent on anything). Saved to a single JSON file at user://save.json.
    ///
    /// Uses Godot.FileAccess (Open/GetAsText/StoreString/Close) rather than C#'s
    /// System.IO or a `using`/IDisposable pattern -- RefCounted disposal semantics
    /// for Godot's FileAccess aren't something to guess at, so this sticks to the
    /// explicit Open/.../Close calls the way the rest of the codebase does things.
    /// Serialization is System.Text.Json, which ships in net8.0 -- no extra NuGet
    /// package needed.
    ///
    /// Register as an autoload named "SaveManager" in project.godot. Should load
    /// BEFORE anything that reads it at startup (skill tree UI, XPManager), so it's
    /// placed first in the autoload list.
    /// </summary>
    public partial class SaveManager : Node
    {
        public static SaveManager Instance { get; private set; }

        private static readonly string SavePath = DebugOptions.SaveFile ?? "user://save.json";

        [Signal] public delegate void SkillPointsChangedEventHandler(int available);

        public int AvailableSkillPoints { get; private set; } = 0;
        public int LifetimeXPEarned { get; private set; } = 0;

        private Dictionary<string, int> _nodeRanks = new();

        /// <summary>Multiplier applied to XP as it's earned -- consulted directly by XPManager.AddXP so "scholar" doesn't need a PlayerStats field.</summary>
        public float XPGainMultiplier => 1f + 0.10f * GetRank("scholar");

        public override void _EnterTree()
        {
            Instance = this;
            Load();
        }

        public int GetRank(string nodeId)
        {
            return _nodeRanks.TryGetValue(nodeId, out int rank) ? rank : 0;
        }

        /// <summary>
        /// GDD section 3, step 5 / section 7: converts the round's shared XP total
        /// into skill points at the placeholder rate in SkillTreeData.XPPerSkillPoint,
        /// and banks them for spending on the skill tree screen. Call this once, at
        /// round end (RoundManager already calls XPManager.AwardRoundEndXP() there;
        /// XPManager forwards into this).
        /// </summary>
        public void AwardSkillPointsFromXP(int roundXP)
        {
            LifetimeXPEarned += roundXP;
            int earnedPoints = roundXP / SkillTreeData.XPPerSkillPoint;
            if (earnedPoints > 0)
            {
                AvailableSkillPoints += earnedPoints;
                EmitSignal(SignalName.SkillPointsChanged, AvailableSkillPoints);
            }
            Save();
            GD.Print($"[SaveManager] Round awarded {roundXP} XP -> +{earnedPoints} skill point(s). " +
                      $"Available: {AvailableSkillPoints}, lifetime XP: {LifetimeXPEarned}.");
        }

        /// <summary>
        /// Spends one point into the given node, if the player can afford it and the
        /// node isn't already maxed. Returns false (no state change) otherwise, so
        /// the UI can just ignore a false result rather than needing to pre-validate.
        /// </summary>
        public bool TrySpendPoint(string nodeId)
        {
            var node = SkillTreeData.Find(nodeId);
            if (node == null) return false;

            int currentRank = GetRank(nodeId);
            if (currentRank >= node.MaxRank) return false;
            if (AvailableSkillPoints < node.CostPerRank) return false;

            AvailableSkillPoints -= node.CostPerRank;
            _nodeRanks[nodeId] = currentRank + 1;
            EmitSignal(SignalName.SkillPointsChanged, AvailableSkillPoints);
            Save();
            return true;
        }

        private void Save()
        {
            var data = new SaveData
            {
                AvailableSkillPoints = AvailableSkillPoints,
                LifetimeXPEarned = LifetimeXPEarned,
                NodeRanks = _nodeRanks
            };

            string json = JsonSerializer.Serialize(data);

            var file = Godot.FileAccess.Open(SavePath, Godot.FileAccess.ModeFlags.Write);
            if (file == null)
            {
                GD.PrintErr($"[SaveManager] Failed to open {SavePath} for writing: {Godot.FileAccess.GetOpenError()}");
                return;
            }
            file.StoreString(json);
            file.Close();
        }

        private void Load()
        {
            if (!Godot.FileAccess.FileExists(SavePath))
            {
                GD.Print("[SaveManager] No save file yet -- starting fresh (0 skill points).");
                return;
            }

            var file = Godot.FileAccess.Open(SavePath, Godot.FileAccess.ModeFlags.Read);
            if (file == null)
            {
                GD.PrintErr($"[SaveManager] Failed to open {SavePath} for reading: {Godot.FileAccess.GetOpenError()}");
                return;
            }
            string json = file.GetAsText();
            file.Close();

            try
            {
                var data = JsonSerializer.Deserialize<SaveData>(json);
                if (data != null)
                {
                    AvailableSkillPoints = data.AvailableSkillPoints;
                    LifetimeXPEarned = data.LifetimeXPEarned;
                    _nodeRanks = data.NodeRanks ?? new Dictionary<string, int>();
                    GD.Print($"[SaveManager] Loaded save: {AvailableSkillPoints} skill point(s) available, " +
                              $"{LifetimeXPEarned} lifetime XP, {_nodeRanks.Count} node(s) with ranks.");
                }
            }
            catch (Exception e)
            {
                GD.PrintErr($"[SaveManager] Save file was unreadable ({e.Message}) -- starting fresh rather than crashing.");
                AvailableSkillPoints = 0;
                LifetimeXPEarned = 0;
                _nodeRanks = new Dictionary<string, int>();
            }
        }

        private class SaveData
        {
            public int AvailableSkillPoints { get; set; }
            public int LifetimeXPEarned { get; set; }
            public Dictionary<string, int> NodeRanks { get; set; }
        }
    }
}
