using System.Collections.Generic;
using GravityDebt.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace GravityDebt.World
{
    /// <summary>Puts a biome's scenery round a planned district. Looks only: nothing here collides.</summary>
    public static class BiomeDecorator
    {
        sealed class Shared
        {
            public Material Material;
            public Texture2D Colours, Lights;
            public int Users;
        }

        static readonly Dictionary<string, Shared> Cache = new Dictionary<string, Shared>();

        /// <summary>Biome materials alive right now.</summary>
        public static int MaterialCount => Cache.Count;

        /// <summary>Parent must have the district's own origin and axes. Everything made goes under it.</summary>
        public static void Decorate(Biome biome, DistrictPlan plan, int seed, Transform parent, GeneratedMeshes meshes) => Decorate(biome, plan, seed, parent, meshes, null);

        /// <summary>The same, standing on land that is already made.</summary>
        internal static void Decorate(Biome biome, DistrictPlan plan, int seed, Transform parent, GeneratedMeshes meshes, Land land)
        {
            var scene = BiomeDresser.Dress(biome, plan, seed, GameSettings.Quality, land);
            var root = new GameObject("Props - " + biome.Name).transform;
            root.SetParent(parent, false);
            var motion = root.gameObject.AddComponent<BiomeMotion>();
            var material = Take(biome);
            motion.Hold(biome.Id);

            for (int i = 0; i < scene.Near.Count; i++) Draw("Props " + i, scene.Near[i], root, meshes, material, true, biome);
            for (int i = 0; i < scene.Skyline.Count; i++) Draw("Skyline " + i, scene.Skyline[i], root, meshes, material, false);
            foreach (var mover in scene.Movers)
            {
                var part = Draw(mover.Kind + " part", mover.Mesh, root, meshes, material, false);
                part.localPosition = mover.Pivot;
                motion.Add(part, mover);
            }
        }

        static Transform Draw(string name, PropBuilder shape, Transform root, GeneratedMeshes meshes, Material material, bool shadows, Biome patterned = null)
        {
            var piece = new GameObject(name).transform;
            piece.SetParent(root, false);
            piece.gameObject.AddComponent<MeshFilter>().sharedMesh = meshes.Own(shape.ToMesh(name, patterned));
            var renderer = piece.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            renderer.receiveShadows = shadows;
            return piece;
        }

        // ---- one material per biome, its colours in a tiny texture ----

        internal static Material Take(Biome biome)
        {
            if (!Cache.TryGetValue(biome.Id, out var shared) || shared.Material == null)
            {
                shared = Make(biome);
                Cache[biome.Id] = shared;
            }
            shared.Users++;
            return shared.Material;
        }

        internal static void Release(string id)
        {
            if (!Cache.TryGetValue(id, out var shared) || --shared.Users > 0) return;
            Cache.Remove(id);
            Remove(shared.Material); Remove(shared.Colours); Remove(shared.Lights);
        }

        static void Remove(Object thing)
        {
            if (thing == null) return;
            if (Application.isPlaying) Object.Destroy(thing);
            else Object.DestroyImmediate(thing);
        }

        static Shared Make(Biome biome)
        {
            var colours = new Color[PropBuilder.Swatches * PropBuilder.Tints];
            var lights = new Color[colours.Length];
            for (int s = 0; s < PropBuilder.Swatches; s++)
            {
                Color basis = BiomeCatalog.ColourOf(biome, (Swatch)s);
                for (int t = 0; t < PropBuilder.Tints; t++)
                {
                    int i = t * PropBuilder.Swatches + s;
                    colours[i] = Tint(basis, t);
                    lights[i] = s == (int)Swatch.Glow ? colours[i] : Color.black;
                }
            }

            var shared = new Shared { Colours = Texture(biome.Name + " colours", colours) };
            var material = new Material(FindShader()) { name = biome.Name + " props", hideFlags = HideFlags.DontSave };
            material.mainTexture = shared.Colours;
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", shared.Colours);
            foreach (string gloss in new[] { "_Glossiness", "_Smoothness", "_Metallic" })
                if (material.HasProperty(gloss)) material.SetFloat(gloss, 0f);
            if (biome.Glow > 0f && material.HasProperty("_EmissionMap"))
            {
                shared.Lights = Texture(biome.Name + " lights", lights);
                material.EnableKeyword("_EMISSION");
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;
                material.SetTexture("_EmissionMap", shared.Lights);
                material.SetColor("_EmissionColor", Color.white * biome.Glow);
            }
            shared.Material = material;
            return shared;
        }

        /// <summary>Small steps lighter and darker, leaning warm one way and cool the other.</summary>
        static Color Tint(Color c, int step)
        {
            float t = step / (PropBuilder.Tints - 1f) * 2f - 1f, light = 1f + t * 0.12f;
            return new Color(Mathf.Clamp01(c.r * (light + t * 0.02f)), Mathf.Clamp01(c.g * light), Mathf.Clamp01(c.b * (light - t * 0.03f)), 1f);
        }

        static Texture2D Texture(string name, Color[] pixels)
        {
            var texture = new Texture2D(PropBuilder.Swatches, PropBuilder.Tints, TextureFormat.RGBA32, false)
            { name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            return texture;
        }

        /// <summary>Same choice as Palette, which keeps its own private.</summary>
        static Shader FindShader()
        {
            const string builtIn = "Standard", universal = "Gravity Debt/Facet";
            bool pipeline = GraphicsSettings.currentRenderPipeline != null;
            var shader = Shader.Find(pipeline ? universal : builtIn);
            if (shader == null) shader = Shader.Find(pipeline ? builtIn : universal);
            return shader != null ? shader : Shader.Find("Sprites/Default");
        }
    }
}
