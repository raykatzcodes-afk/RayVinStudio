using UnityEngine;

namespace GravityDebt.Run
{
    /// <summary>Score goal and time limit per district. Depths count from 1.</summary>
    public static class DepthRules
    {
        static readonly int[] Goals = { 4000, 5200, 6300, 7600, 8800, 10400, 12000, 14000 };
        static readonly float[] Limits = { 120f, 130f, 140f, 150f, 160f, 165f, 170f, 180f };

        public static int DepthCount => Goals.Length;
        public static int ScoreGoal(int depth) => Goals[Mathf.Clamp(depth, 1, DepthCount) - 1];
        public static float TimeLimit(int depth) => Limits[Mathf.Clamp(depth, 1, DepthCount) - 1];
    }
}
