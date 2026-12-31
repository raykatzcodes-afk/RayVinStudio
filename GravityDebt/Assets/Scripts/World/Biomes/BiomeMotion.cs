using System.Collections.Generic;
using UnityEngine;

namespace GravityDebt.World
{
    /// <summary>Moves every animated prop of a district, and gives its material back when the district goes.</summary>
    [ExecuteAlways]
    public sealed class BiomeMotion : MonoBehaviour
    {
        struct Mover
        {
            public Transform Part;
            public MotionKind Kind;
            public Vector3 Home, Axis;
            public float Speed, Amount, Phase;
        }

        readonly List<Mover> movers = new List<Mover>();
        string material;

        internal void Hold(string key) => material = key;

        internal void Add(Transform part, MovingPart from) => movers.Add(new Mover
        {
            Part = part, Kind = from.Kind, Home = from.Pivot, Axis = from.Axis, Speed = from.Speed, Amount = from.Amount,
            Phase = movers.Count * 1.7f
        });

        void Update()
        {
            if (!Application.isPlaying) return;
            float time = Time.time;
            for (int i = 0; i < movers.Count; i++)
            {
                var m = movers[i];
                float t = time * m.Speed;
                switch (m.Kind)
                {
                    case MotionKind.Spin:
                        m.Part.localRotation = Quaternion.AngleAxis(t % 360f, m.Axis);
                        break;
                    case MotionKind.Sway:
                        m.Part.localRotation = Quaternion.AngleAxis(Mathf.Sin(t + m.Phase) * m.Amount, m.Axis);
                        break;
                    case MotionKind.Bob:
                        m.Part.localPosition = m.Home + Vector3.up * (Mathf.Sin(t + m.Phase) * m.Amount);
                        break;
                    case MotionKind.Traffic:
                        if (m.Amount <= 0f) break;
                        // One way along its stretch, shrinking out at the far end and back in at the near one.
                        float at = Mathf.Repeat(t + m.Phase * 9f, m.Amount * 2f) - m.Amount;
                        m.Part.localPosition = m.Home + m.Axis * at;
                        m.Part.localScale = Vector3.one * Mathf.Clamp01((m.Amount - Mathf.Abs(at)) / 4f);
                        break;
                }
            }
        }

        void OnDestroy()
        {
            if (material != null) BiomeDecorator.Release(material);
            material = null;
        }
    }
}
