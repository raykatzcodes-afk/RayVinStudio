using UnityEngine;

namespace GravityDebt.Run
{
    /// <summary>Score goal and time limit per district. Depths count from 1.</summary>
    public static class DepthRules
    {
        static readonly int[] Goals = { 1500, 3000, 5000, 8000, 12000, 17000, 23000, 30000 };
        static readonly float[] Limits = { 120f, 130f, 140f, 150f, 160f, 165f, 170f, 180f };

        public static int DepthCount => Goals.Length;
        public static int ScoreGoal(int depth) => Goals[Mathf.Clamp(depth, 1, DepthCount) - 1];
        public static float TimeLimit(int depth) => Limits[Mathf.Clamp(depth, 1, DepthCount) - 1];
    }
}
