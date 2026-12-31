using System;
using System.Collections.Generic;
using UnityEngine;
using static GravityDebt.World.Swatch;

namespace GravityDebt.World
{
    /// <summary>Distant shapes, drawn about 1 unit tall and 0.6 wide each way, then scaled up. Kept very plain.</summary>
    internal static class Skylines
    {
        static readonly Dictionary<string, Action<PropBuilder>> ByName = new Dictionary<string, Action<PropBuilder>>
        {
            ["peaks"] = k => { k.Post(Far, 0, 0, 0, 0.55f, 0.16f, 0.66f, 6, 0.04f); k.Post(FarCap, 0.04f, 0.66f, 0, 0.17f, 0f, 0.3f, 6); k.Post(Far, 0.3f, 0, 0.1f, 0.3f, 0f, 0.55f, 5); },
            ["fells"] = k => { k.Blob(Far, 0, 0, 0, 0.58f, 0.5f, 0.45f, 7); k.Blob(FarCap, 0.2f, 0, 0.15f, 0.35f, 0.36f, 0.35f); },
            ["mesas"] = k => { k.Post(Far, 0, 0, 0, 0.55f, 0.42f, 0.5f, 7); k.Post(FarCap, 0, 0.5f, 0, 0.4f, 0.36f, 0.28f, 7); },
            ["dunes"] = k => { k.Post(Far, 0, 0, 0, 0.58f, 0f, 0.5f, 5, 0.2f); k.Post(FarCap, -0.2f, 0, 0.15f, 0.36f, 0f, 0.34f, 4, 0.12f); },
            ["spires"] = k => { k.Post(Far, 0, 0, 0, 0.16f, 0.12f, 0.7f, 6); k.Post(FarCap, 0, 0.7f, 0, 0.17f, 0f, 0.3f, 6); k.Post(Far, 0.27f, 0, 0.1f, 0.12f, 0.1f, 0.45f, 5); k.Post(FarCap, 0.27f, 0.45f, 0.1f, 0.13f, 0f, 0.2f, 5); },
            ["towers"] = k => { for (int i = 0; i < 4; i++) k.Box(i % 2 == 0 ? Far : FarCap, -0.32f + i * 0.21f, 0, (i % 2) * 0.2f, 0.18f, k.R(0.4f, 1f), 0.2f); },
            ["litblocks"] = k => { for (int i = 0; i < 3; i++) { float x = -0.3f + i * 0.28f, h = k.R(0.45f, 1f); k.Box(Far, x, 0, 0, 0.22f, h, 0.22f, 0.9f); for (int j = 1; j < 5; j++) k.Box(Glow, x, h * j / 5, 0, 0.225f, 0.012f, 0.225f); } },
            ["gables"] = k => { for (int i = 0; i < 3; i++) { float h = k.R(0.35f, 0.6f), x = -0.33f + i * 0.31f; k.Box(Far, x, 0, 0, 0.28f, h, 0.35f); k.Post(FarCap, x, h, 0, 0.24f, 0f, 0.28f, 4); } },
            ["treeline"] = k => { for (int i = 0; i < 4; i++) { float x = -0.38f + i * 0.25f; k.Post(Far, x, 0, (i % 2) * 0.2f, 0.17f, 0f, k.R(0.55f, 1f), 5); } },
            ["canopy"] = k => { k.Post(Far, 0, 0, 0, 0.08f, 0.06f, 0.6f, 5); k.Blob(FarCap, 0, 0.72f, 0, 0.5f, 0.25f, 0.45f, 7); k.Blob(Far, 0.2f, 0.5f, 0.2f, 0.3f, 0.15f, 0.3f, 5); },
            ["cone"] = k => { k.Post(Far, 0, 0, 0, 0.58f, 0.15f, 0.8f, 8, 0, 0, Glow); k.Post(FarCap, 0.3f, 0, 0.2f, 0.25f, 0f, 0.35f, 5); },
            ["pillars"] = k => { k.Post(Far, 0, 0, 0, 0.2f, 0.12f, 0.5f, 6); k.Post(Far, 0, 0.5f, 0, 0.12f, 0.25f, 0.5f, 6); k.Post(FarCap, 0.35f, 0, 0.1f, 0.12f, 0f, 0.6f, 5); },
            ["caps"] = k => { k.Post(Far, 0, 0, 0, 0.1f, 0.07f, 0.65f, 6); k.Post(FarCap, 0, 0.62f, 0, 0.48f, 0.1f, 0.3f, 7); k.Post(Glow, 0, 0.6f, 0, 0.3f, 0.46f, 0.02f, 7); },
            ["shards"] = k => { for (int i = 0; i < 4; i++) k.Post(i % 2 == 0 ? Far : FarCap, -0.25f + i * 0.17f, 0, (i % 2) * 0.15f, 0.12f, 0f, k.R(0.5f, 1f), 5, -0.15f + i * 0.1f); },
            ["isles"] = k => { k.Post(FarCap, 0, 0.55f, 0, 0.5f, 0.42f, 0.08f, 7); k.Post(Far, 0, 0, 0, 0.03f, 0.5f, 0.55f, 7); },
            ["clouds"] = k => { k.Blob(FarCap, 0, 0.6f, 0, 0.45f, 0.22f, 0.3f, 7); k.Blob(Far, 0.25f, 0.52f, 0.1f, 0.33f, 0.16f, 0.28f); k.Blob(FarCap, -0.25f, 0.52f, 0, 0.32f, 0.15f, 0.25f); },
            ["arches"] = k => { k.Hoop(Far, 0, 0.25f, 0, 0.42f, 0.12f, 6, 0, 180); k.Post(Far, 0.42f, -0.3f, 0, 0.16f, 0.14f, 0.6f, 5); k.Post(Far, -0.42f, -0.3f, 0, 0.16f, 0.14f, 0.6f, 5); },
            ["chimneys"] = k => { k.Box(Far, 0, 0, 0, 0.7f, 0.3f, 0.4f); for (int i = 0; i < 3; i++) k.Post(FarCap, -0.22f + i * 0.22f, 0.3f, 0, 0.07f, 0.05f, k.R(0.35f, 0.7f), 6, 0, 0, Glow); },
            ["cogs"] = k => { k.Hoop(Far, 0, 0.5f, 0, 0.38f, 0.07f, 8); for (int i = 0; i < 4; i++) { float a = i * 0.785f, c = Mathf.Cos(a) * 0.52f, s = Mathf.Sin(a) * 0.52f; k.Bar(FarCap, c, 0.5f + s, 0, -c, 0.5f - s, 0, 0.04f); } },
            ["ribcage"] = k => { for (int i = 0; i < 4; i++) k.Hoop(i % 2 == 0 ? FarCap : Far, 0, 0, -0.35f + i * 0.23f, 0.5f - Mathf.Abs(i - 1.5f) * 0.07f, 0.035f, 6, 10, 170); },
            ["masts"] = k => { for (int i = 0; i < 3; i++) { float x = -0.3f + i * 0.3f; k.Post(Far, x, 0, 0, 0.03f, 0.015f, k.R(0.7f, 1f), 4); k.Bar(FarCap, x - 0.12f, 0.6f, 0, x + 0.12f, 0.62f, 0, 0.015f); } k.Box(Far, 0, 0, 0, 0.8f, 0.08f, 0.2f, 0.8f); },
            ["steps"] = k => { for (int i = 0; i < 5; i++) k.Box(i % 2 == 0 ? Far : FarCap, 0, i * 0.16f, 0, 0.8f - i * 0.14f, 0.16f, 0.8f - i * 0.14f); },
            ["mills"] = k => { k.Post(Far, 0, 0, 0, 0.16f, 0.1f, 0.55f, 7); k.Post(FarCap, 0, 0.55f, 0, 0.13f, 0f, 0.14f, 7); for (int i = 0; i < 2; i++) { float a = 0.5f + i * 1.571f, c = Mathf.Cos(a) * 0.36f, s = Mathf.Sin(a) * 0.36f; k.Bar(FarCap, c, 0.55f + s, 0.15f, -c, 0.55f - s, 0.15f, 0.025f); } },
        };

        public static bool Has(string name) => ByName.ContainsKey(name);
        public static void Draw(string name, PropBuilder k)
        {
            // A hanging root of rock, so the shape floats like the rest of the world instead of ending in a flat cut.
            if (name != "clouds" && name != "isles") k.Post(Far, 0f, -0.55f, 0f, 0.04f, 0.5f, 0.57f, 7);
            ByName[name](k);
        }
    }
}
