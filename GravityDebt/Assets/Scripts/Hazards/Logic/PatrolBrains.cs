using UnityEngine;

namespace GravityDebt.Hazards
{
    // Enemies that keep moving in plain sight. They have no sudden attack, so their steady motion is the warning.

    public sealed class LampBailiffBrain : Brain
    {
        float speed;

        protected override void Setup()
        {
            Dangers = new[] { new Danger { Radius = 0.45f, Live = true, Body = true, Shown = true, Facing = Vector3.back } };
            speed = Mathf.Lerp(1.8f, 3.4f, Depth01) / (W - 0.5f);
        }

        protected override void Tick(float dt, in Sense rider)
        {
            ref var body = ref Dangers[0];
            body.Live = true;
            float side = Mathf.Cos(Clock * speed);
            body.Place(new Vector3(Mathf.Sin(Clock * speed) * (W - 0.5f), 0.95f + 0.12f * Mathf.Sin(Clock * 3f), Mid));
            body.Facing = new Vector3(side * 0.8f, 0f, -1f);
        }
    }

    /// <summary>Dangers: 0 the weight, 1 the chain (only drawn).</summary>
    public sealed class ChainWeightBrain : Brain
    {
        const float PivotHeight = 5f, Arm = 4.1f;
        float reach, speed;

        protected override void Setup()
        {
            Dangers = new[]
            {
                new Danger { Radius = 0.5f, Live = true, Body = true, Shown = true, Facing = Vector3.back },
                new Danger { Radius = 0.07f, Shown = true }
            };
            reach = Mathf.Min(0.85f, (W - 0.5f) / Arm);
            speed = Mathf.Lerp(2.1f, 2.9f, Depth01);
        }

        protected override void Tick(float dt, in Sense rider)
        {
            float sin = reach * Mathf.Sin(Clock * speed), cos = Mathf.Sqrt(1f - sin * sin);
            var pivot = new Vector3(0f, PivotHeight, Mid);
            var bob = pivot + new Vector3(sin * Arm, -cos * Arm, 0f);
            Dangers[0].Live = true;
            Dangers[0].Place(bob);
            Dangers[1].A = pivot;
            Dangers[1].B = bob;
        }
    }

    /// <summary>Two panels with a doorway between them that slides to and fro.</summary>
    public sealed class PartitionBrain : Brain
    {
        const float Thick = 0.3f, Height = 0.75f;
        float door, speed;

        protected override void Setup()
        {
            Dangers = new[] { new Danger { Radius = Thick }, new Danger { Radius = Thick } };
            door = Mathf.Max(2.3f, W * Mathf.Lerp(0.95f, 0.7f, Depth01));
            float swing = Mathf.Max(0.2f, W - door * 0.5f);
            speed = Mathf.Lerp(0.9f, 1.7f, Depth01) / swing;
        }

        protected override void Tick(float dt, in Sense rider)
        {
            float centre = Mathf.Sin(Clock * speed) * (W - door * 0.5f);
            Panel(0, -W, centre - door * 0.5f);
            Panel(1, centre + door * 0.5f, W);
        }

        void Panel(int index, float from, float to)
        {
            ref var panel = ref Dangers[index];
            panel.Live = panel.Shown = to - from > Thick * 2f + 0.05f;
            panel.A = new Vector3(from + Thick, Height, Mid);
            panel.B = new Vector3(Mathf.Max(from, to - Thick), Height, Mid);
        }
    }

    public sealed class CompounderBrain : Brain
    {
        const float Bar = 0.16f;
        float arm, travel, speed, turn;

        protected override void Setup()
        {
            Dangers = new[] { new Danger { Radius = Bar, Body = true, Shown = true } };
            arm = Mathf.Min(1.5f, W - 1.8f);
            travel = W - arm - Bar;
            speed = Mathf.Lerp(1f, 1.8f, Depth01) / travel;
            turn = Mathf.Lerp(2.2f, 3.6f, Depth01) * Random.Sign();
        }

        protected override void Tick(float dt, in Sense rider)
        {
            var hub = new Vector3(Mathf.Sin(Clock * speed) * travel, 0.75f, Mid);
            var along = new Vector3(Mathf.Cos(Clock * turn), 0f, Mathf.Sin(Clock * turn)) * arm;
            Dangers[0].Live = true;
            Dangers[0].A = hub - along;
            Dangers[0].B = hub + along;
        }
    }
}
