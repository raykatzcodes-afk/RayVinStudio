using GravityDebt.Core;

namespace GravityDebt.Board
{
    /// <summary>
    /// How the plain board rides on plain ground: the numbers everything else builds on. Nothing changes them in play.
    /// Anything unreal is a RideModifier on top.
    /// </summary>
    public sealed class BasePhysics
    {
        public string Name;
        /// <summary>Physics steps a second.</summary>
        public int StepRate = 50;
        public BoardStats Stats = BoardStats.Default();
        public BoardTuning Tuning = new BoardTuning();

        /// <summary>The numbers the game had up to v5: high, long jumps and fast pushing.</summary>
        public static BasePhysics Arcade() => new BasePhysics { Name = "Arcade" };
    }
}
