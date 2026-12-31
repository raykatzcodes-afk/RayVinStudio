using System.Collections.Generic;
using UnityEngine;

namespace GravityDebt.World
{
    /// <summary>Owns a district's meshes, which Unity would otherwise keep after their objects are gone.</summary>
    [ExecuteAlways]
    public sealed class GeneratedMeshes : MonoBehaviour
    {
        readonly List<Mesh> meshes = new List<Mesh>();
        public int Count => meshes.Count;

        public Mesh Own(Mesh mesh)
        {
            meshes.Add(mesh);
            return mesh;
        }

        void OnDestroy()
        {
            foreach (var mesh in meshes)
            {
                if (mesh == null) continue;
                if (Application.isPlaying) Destroy(mesh);
                else DestroyImmediate(mesh);
            }
            meshes.Clear();
        }
    }
}
