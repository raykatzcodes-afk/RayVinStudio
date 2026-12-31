using System.Collections.Generic;
using UnityEngine;

namespace GravityDebt.Board
{
    /// <summary>Makes parts and owns the meshes, textures and materials behind them, which Unity never frees by itself.</summary>
    internal sealed class LookKit
    {
        readonly List<Object> owned = new List<Object>();
        readonly int layer;
        readonly Texture2D shades;
        static Shader lit, flat;

        public LookKit(int layer)
        {
            this.layer = layer;
            shades = Own(FacetMesh.ShadeStrip());
        }

        public T Own<T>(T item) where T : Object { owned.Add(item); return item; }

        public void Release(Object item)
        {
            if (item == null) return;
            owned.Remove(item);
            Object.Destroy(item);
        }

        public void ReleaseAll()
        {
            foreach (Object item in owned) if (item != null) Object.Destroy(item);
            owned.Clear();
        }

        public Material Faceted(Color color) => Lit(color, shades);

        public Material Lit(Color color, Texture2D texture)
        {
            if (lit == null) lit = Shader.Find("Gravity Debt/Facet");
            if (lit == null) lit = Shader.Find("Standard");
            if (lit == null) lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) lit = Shader.Find("Sprites/Default");
            var m = new Material(lit) { color = color, mainTexture = texture };
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.05f);
            return Own(m);
        }

        public Material Glowing(Color color, float strength)
        {
            Material m = Faceted(color);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", color * strength);
            return m;
        }

        /// <summary>Unlit and see-through, for trails, particles and force fields.</summary>
        public Material Effect(Color color)
        {
            if (flat == null) flat = Shader.Find("Sprites/Default");
            return Own(flat != null ? new Material(flat) { color = color } : new Material(Lit(color, null)));
        }

        public Transform Empty(string name, Transform parent, Vector3 position = default)
        {
            var go = new GameObject(name) { layer = layer };
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            return go.transform;
        }

        public Transform Part(string name, Transform parent, Mesh mesh, Material material, Vector3 position = default)
        {
            Transform t = Empty(name, parent, position);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
            return t;
        }

        public Transform Part(string name, Transform parent, FacetMesh shape, Material material, Vector3 position = default)
            => Part(name, parent, Own(shape.Build(name)), material, position);
    }
}
