using Godot;
using System;
using System.Collections.Generic;
using System.Text.Json;

namespace Survivors
{
    /// <summary>
    /// Autoload singleton. Permanent progress, saved as JSON in user://save.json:
    /// each class's skill points and tree, the chosen class, and which stages have
    /// been won. Must come first in the autoload list, since others read it.
    /// </summary>
    public partial class SaveManager : Node
    {
        public static SaveManager Instance { get; private set; }

        // 1 (never written) had one shared tree, paid per XP. 2 has a tree per class, paid per win.
        private const int CurrentVersion = 2;
        private static readonly string SavePath = DebugOptions.SaveFile ?? "user://save.json";
        private static readonly string TempPath = SavePath + ".new";

        /// <summary>Points were earned or spent, or another class was chosen.</summary>
        [Signal] public delegate void SkillPointsChangedEventHandler(int available);

        private SaveData _data = NewSave();

        /// <summary>
        /// The first autoload is the last node to go, so by now the rest of the game is garbage. Clean it up before
        /// the engine closes: a clean-up still running at that moment can crash it.
        /// </summary>
        public override void _ExitTree()
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }

        /// <summary>The class being played. Everything below about points and ranks is for this class.</summary>
        public string SelectedClass => _data.SelectedClass;
        public int AvailableSkillPoints => Progress(SelectedClass).Available;
        public int PointsInvested => PointsInvestedIn(SelectedClass);

        /// <summary>The most points invested in any one class, which decides the stages that are open.</summary>
        public int BestInvestment
        {
            get
            {
                int best = 0;
                foreach (var info in ClassData.All) best = Math.Max(best, PointsInvestedIn(info.Id));
                return best;
            }
        }

        public float XPGainMultiplier => 1f + 0.10f * GetRank("scholar");

        public override void _EnterTree()
        {
            Instance = this;
            Load();
        }

        public void SelectClass(string classId)
        {
            if (ClassData.Find(classId) is not { Playable: true }) return;
            _data.SelectedClass = classId;
            Save();
            EmitSignal(SignalName.SkillPointsChanged, AvailableSkillPoints);
        }

        public int GetRank(string nodeId) => Progress(SelectedClass).Ranks.GetValueOrDefault(nodeId);

        public int PointsInvestedIn(string classId) =>
            SkillTreeData.PointsInvested(classId, id => Progress(classId).Ranks.GetValueOrDefault(id));

        public bool IsStageUnlocked(StageId stage) =>
            DebugOptions.UnlockAll || StageData.IsUnlocked(stage, BestInvestment);

        /// <summary>Winning a stage opens its shorter, denser modes.</summary>
        public bool HasWon(StageId stage) => DebugOptions.UnlockAll || _data.StagesWon.Contains(stage.ToString());

        /// <summary>Banks the reward for surviving a round.</summary>
        public void RecordWin(StageId stage)
        {
            if (!_data.StagesWon.Contains(stage.ToString())) _data.StagesWon.Add(stage.ToString());
            Progress(SelectedClass).Available += SkillTreeData.PointsPerWin;
            Save();
            EmitSignal(SignalName.SkillPointsChanged, AvailableSkillPoints);
        }

        /// <summary>Buys one rank. False, with nothing changed, if it can't be bought.</summary>
        public bool TrySpendPoint(string nodeId)
        {
            var node = SkillTreeData.Find(SelectedClass, nodeId);
            if (node == null || SkillTreeData.WhyNot(node, GetRank(nodeId), PointsInvested, AvailableSkillPoints) != null) return false;

            var progress = Progress(SelectedClass);
            progress.Available -= node.CostPerRank;
            progress.Ranks[nodeId] = GetRank(nodeId) + 1;
            Save();
            EmitSignal(SignalName.SkillPointsChanged, AvailableSkillPoints);
            return true;
        }

        /// <summary>Takes every point back out of the selected class's tree, free of charge (GDD section 7).</summary>
        public void Respec()
        {
            int refund = PointsInvested;
            var progress = Progress(SelectedClass);
            progress.Available += refund;
            progress.Ranks.Clear();
            Save();
            EmitSignal(SignalName.SkillPointsChanged, AvailableSkillPoints);
        }

        private static SaveData NewSave() => new() { Version = CurrentVersion };

        private ClassProgress Progress(string classId)
        {
            if (!_data.Classes.TryGetValue(classId, out var progress)) _data.Classes[classId] = progress = new ClassProgress();
            return progress;
        }

        // Written beside the real save and then swapped in, so a crash can't leave half a file.
        private void Save()
        {
            if (!Write(TempPath, JsonSerializer.Serialize(_data))) return;
            var error = DirAccess.RenameAbsolute(ProjectSettings.GlobalizePath(TempPath), ProjectSettings.GlobalizePath(SavePath));
            if (error != Error.Ok) GD.PrintErr($"[SaveManager] Failed to replace {SavePath}: {error}");
        }

        private static bool Write(string path, string text)
        {
            var file = Godot.FileAccess.Open(path, Godot.FileAccess.ModeFlags.Write);
            if (file == null)
            {
                GD.PrintErr($"[SaveManager] Failed to open {path} for writing: {Godot.FileAccess.GetOpenError()}");
                return false;
            }
            bool written = file.StoreString(text);
            file.Close();
            return written;
        }

        private void Load()
        {
            // Only the new file is there if the game was cut off in the middle of swapping them.
            string path = Godot.FileAccess.FileExists(SavePath) ? SavePath : TempPath;
            if (!Godot.FileAccess.FileExists(path))
            {
                GD.Print("[SaveManager] No save file yet, starting fresh.");
                return;
            }
            string json = Godot.FileAccess.GetFileAsString(path);
            try
            {
                _data = JsonSerializer.Deserialize<SaveData>(json) ?? new SaveData();
                if (_data.Version < CurrentVersion) Upgrade(json);
                _data.Classes ??= new();
                _data.StagesWon ??= new();
                if (ClassData.Find(_data.SelectedClass) is not { Playable: true }) _data.SelectedClass = ClassData.DefaultId;
                foreach (var progress in _data.Classes.Values) progress.Ranks ??= new();
                GD.Print($"[SaveManager] Loaded save: {SelectedClass}, {AvailableSkillPoints} point(s) to spend, {PointsInvested} invested.");
            }
            catch (Exception e)
            {
                Write(SavePath + ".unreadable", json); // the next save would overwrite it
                GD.PushWarning($"[SaveManager] Save file was unreadable ({e.Message}). Kept a copy and starting fresh.");
                _data = NewSave();
            }
        }

        /// <summary>
        /// Moves a version 1 save over: bought ranks go to the Soldier. Unspent points
        /// don't, because they were earned about a hundred times faster. The old file is kept.
        /// </summary>
        private void Upgrade(string oldJson)
        {
            Write(SavePath + ".v1-backup", oldJson);
            _data = NewSave();
            var old = JsonSerializer.Deserialize<OldSaveData>(oldJson);
            foreach (var (id, rank) in old?.NodeRanks ?? new())
            {
                var node = SkillTreeData.Find(ClassData.DefaultId, id);
                if (node != null) Progress(ClassData.DefaultId).Ranks[id] = Math.Min(rank, node.MaxRank);
            }
            Save();
            GD.Print("[SaveManager] Converted an older save.");
        }

        private sealed class SaveData
        {
            public int Version { get; set; } // 0 when missing, as in the oldest saves
            public string SelectedClass { get; set; } = ClassData.DefaultId;
            public Dictionary<string, ClassProgress> Classes { get; set; } = new();
            public List<string> StagesWon { get; set; } = new();
        }

        private sealed class ClassProgress
        {
            public int Available { get; set; }
            public Dictionary<string, int> Ranks { get; set; } = new();
        }

        private sealed class OldSaveData
        {
            public Dictionary<string, int> NodeRanks { get; set; }
        }
    }
}
