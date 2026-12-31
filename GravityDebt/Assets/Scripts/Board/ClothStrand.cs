using UnityEngine;

namespace GravityDebt.Board
{
    /// <summary>
    /// A hanging chain of points: a coat panel, a scarf end or a weight on a chain. Points are measured from the rider, but
    /// speeds are world speeds, so moving through still air drags it back and it swings on turns, jumps and falls by itself.
    /// </summary>
    internal sealed class ClothStrand
    {
        public readonly Vector3[] Points;
        readonly Vector3[] before, speed;
        readonly float length, drag, calm, flutter, phase;
        Vector3 anchor;

        /// <summary>Drag is how much the air holds it back; calm is how quickly it stops swinging about the rider.</summary>
        public ClothStrand(int links, float length, float drag, float calm, float flutter, float phase)
        {
            Points = new Vector3[links + 1];
            before = new Vector3[links + 1];
            speed = new Vector3[links + 1];
            this.length = length;
            this.drag = drag;
            this.calm = calm;
            this.flutter = flutter;
            this.phase = phase;
        }

        public void Rest(Vector3 at, Vector3 along)
        {
            anchor = at;
            for (int i = 0; i < Points.Length; i++)
            {
                Points[i] = at + along * (length * i);
                speed[i] = Vector3.zero;
            }
        }

        /// <summary>Sewn cloth has a shape it falls back to.</summary>
        public void Pull(int point, Vector3 home, float stiffness, float step) => speed[point] += (home - Points[point]) * (stiffness * step);

        /// <summary>Pushes the points out of a limb, always the same way, so cloth never gets caught on the wrong side.</summary>
        public void PushOut(Vector3 a, Vector3 b, float radius, Vector3 way)
        {
            Vector3 axis = b - a;
            float size = Mathf.Max(1e-6f, axis.sqrMagnitude);
            for (int i = 1; i < Points.Length; i++)
            {
                Vector3 off = Points[i] - a - axis * Mathf.Clamp01(Vector3.Dot(Points[i] - a, axis) / size);
                float depth = radius * radius - off.sqrMagnitude;
                if (depth <= 0f) continue;
                float along = Vector3.Dot(off, way);
                Points[i] += way * (Mathf.Sqrt(along * along + depth) - along);
            }
            // The cloth between two points must clear the limb as well.
            for (int i = 1; i < Points.Length; i++)
            {
                Vector3 centre = (Points[i - 1] + Points[i]) * 0.5f;
                Vector3 off = centre - a - axis * Mathf.Clamp01(Vector3.Dot(centre - a, axis) / size);
                float depth = radius * radius - off.sqrMagnitude;
                if (depth <= 0f) continue;
                float along = Vector3.Dot(off, way);
                Vector3 push = way * (Mathf.Sqrt(along * along + depth) - along);
                Points[i] += i == 1 ? push * 2f : push;
                if (i > 1) Points[i - 1] += push;
            }
        }

        /// <summary>Share is how far through the frame this step ends, so a fast rider's anchor moves smoothly.</summary>
        public void Predict(Vector3 goal, float share, float step, float time, Vector3 travel)
        {
            Points[0] = Vector3.Lerp(anchor, goal, share);
            float keep = Mathf.Exp(-drag * step), settle = Mathf.Exp(-calm * step);
            for (int i = 1; i < Points.Length; i++)
            {
                before[i] = Points[i];
                float rush = Mathf.Min(speed[i].magnitude, 16f);
                float wave = Mathf.Sin(time * 17f + phase - i * 1.3f) * flutter * rush;
                Vector3 v = speed[i] + new Vector3(wave * 0.7f, wave * 0.8f - 9.8f, wave * 0.35f) * step;
                Points[i] += (v * keep - travel) * (settle * step);
            }
        }

        /// <summary>Keeps the links their length.</summary>
        public void Hold()
        {
            for (int i = 1; i < Points.Length; i++)
            {
                Vector3 span = Points[i] - Points[i - 1];
                float far = span.magnitude;
                Points[i] = Points[i - 1] + (far > 1e-5f ? span * (length / far) : Vector3.down * length);
            }
        }

        public void PushOut(Vector3 a, Vector3 b, float radius)
        {
            Vector3 axis = b - a;
            float size = Mathf.Max(1e-6f, axis.sqrMagnitude);
            for (int i = 1; i < Points.Length; i++)
            {
                Vector3 near = a + axis * Mathf.Clamp01(Vector3.Dot(Points[i] - a, axis) / size), away = Points[i] - near;
                float far = away.magnitude;
                if (far < radius && far > 1e-5f) Points[i] = near + away * (radius / far);
            }
        }

        /// <summary>Stops the points from passing behind a plane through at.</summary>
        public void StayAhead(Vector3 at, Vector3 normal)
        {
            for (int i = 1; i < Points.Length; i++)
            {
                float behind = Vector3.Dot(Points[i] - at, normal);
                if (behind < 0f) Points[i] -= normal * behind;
            }
        }

        public void Settle(float step, Vector3 travel)
        {
            for (int i = 1; i < Points.Length; i++) speed[i] = Vector3.ClampMagnitude((Points[i] - before[i]) / step + travel, 40f);
        }

        public void Shift(Vector3 by)
        {
            anchor += by;
            for (int i = 0; i < Points.Length; i++) Points[i] += by;
        }

        public void EndFrame(Vector3 goal) => anchor = goal;
    }
}
