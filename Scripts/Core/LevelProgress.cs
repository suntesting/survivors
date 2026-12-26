namespace Survivors
{
    /// <summary>
    /// One player's XP bar for a round: coins fill it, and each time it is full the
    /// player gains a level and picks an ability. No Godot dependency.
    /// </summary>
    public sealed class LevelProgress
    {
        // Tuned so that collecting about 85% of a 20-minute round's coins gives about 40 levels.
        private const int FirstLevelCost = 20, ExtraCostPerLevel = 6;

        public int Level { get; private set; } = 1;
        public int XP { get; private set; }
        public int XPForNextLevel => CostOf(Level);
        public float Fraction => (float)XP / XPForNextLevel;

        /// <summary>XP needed to go from this level to the next.</summary>
        public static int CostOf(int level) => FirstLevelCost + ExtraCostPerLevel * (level - 1);

        /// <summary>Adds XP and returns how many levels that gained.</summary>
        public int Add(int xp)
        {
            int before = Level;
            XP += xp;
            while (XP >= XPForNextLevel)
            {
                XP -= XPForNextLevel;
                Level++;
            }
            return Level - before;
        }
    }
}
