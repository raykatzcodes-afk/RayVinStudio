using GravityDebt.Core;
using UnityEngine;

namespace GravityDebt.Board
{
    /// <summary>
    /// How the skater rides the BMX: facing forward, hands on the grips and boots on the pedals. A flip whips the frame and a
    /// shove-it spins the bars, so the same flicks give bike tricks.
    /// </summary>
    public sealed partial class BoardVisual
    {
        float crankAngle, barAngle, tableLean;

        void PoseBike(float mirror, bool air, float dt)
        {
            float snap = air ? Bump(Mathf.Pow(Mathf.Clamp01(sincePop / 0.34f), 0.8f)) : 0f;
            float pitch = (nolliePop ? 26f : -30f) * snap, roll = -steer * (air ? 4f : 11f), low = 0f;
            if (air && !pose.Flipping) pitch += Mathf.Clamp(-pose.VerticalSpeed * 2.2f, -10f, 11f) * Mathf.Clamp01(sincePop * 3f - 0.6f);
            if (pose.Manual != 0) pitch = pose.Manual * 24f + pose.ManualBalance * 9f;
            if (pose.Grinding)
            {
                low = 0.2f;     // on the pegs, not the tyres
                switch (pose.Grind)
                {
                    case GrindType.Nosegrind: case GrindType.Crooked: case GrindType.Noseslide: pitch = 15f; break;
                    case GrindType.FiveO: case GrindType.Tailslide: pitch = -17f; break;
                    case GrindType.Smith: pitch = 9f; roll = -10f; break;
                    case GrindType.Feeble: pitch = -6f; roll = 10f; break;
                    default: roll = -pose.Balance * 8f; break;
                }
            }
            tableLean = Mathf.Lerp(tableLean, pose.Grab == GrabType.Stalefish ? 62f * mirror : 0f, 1f - Mathf.Exp(-9f * dt));
            sink = Mathf.Lerp(sink, low, 1f - Mathf.Exp(-14f * dt));
            Vector3 total = TrickNamer.FlipRotation(pose.Flip) * (pose.Flipping ? pose.FlipProgress : 0f);
            Quaternion goal = Quaternion.Euler(pitch, 0f, roll);
            boardLean = snap > 0f ? goal : Quaternion.Slerp(boardLean, goal, 1f - Mathf.Exp(-16f * dt));

            whole.localRotation = Quaternion.identity;
            whole.localPosition = Vector3.zero;
            Quaternion all = boardLean * Quaternion.Euler(0f, 0f, tableLean) * Quaternion.Euler(total.z, 0f, 0f);
            // Tips over the wheel that stays down, and turns about its middle in the air.
            var pivot = air ? new Vector3(0f, 0.42f, 0f) : new Vector3(0f, 0f, pitch < 0f ? -0.46f : pitch > 0f ? 0.46f : 0f);
            boardPivot.localRotation = all;
            boardPivot.localPosition = pivot - all * pivot + Vector3.down * sink;

            bool pedals = pose.PushCycle >= 0f;
            crankAngle = pedals ? pose.PushCycle * 360f : Mathf.MoveTowardsAngle(crankAngle, 0f, 420f * dt);
            barAngle = Mathf.Lerp(barAngle, pose.Grab == GrabType.Melon ? 150f * mirror : steer * (air ? 8f : 16f), 1f - Mathf.Exp(-12f * dt));
            // A half-turn shove is a whole turn of the bars, so they always come back straight.
            board.TurnBike(barAngle + total.y * 2f * mirror, total.x * mirror, crankAngle);
        }

        Vector3 OnBike(Vector3 spot, float mirror)
        {
            Vector3 v = Quaternion.Euler(0f, 0f, -leanNow) * (boardPivot.localPosition + boardPivot.localRotation * new Vector3(spot.x * mirror, spot.y, spot.z));
            return new Vector3(v.x * mirror, v.y, v.z);
        }

        FigurePose BikePose(float mirror, bool air)
        {
            float rush = Mathf.Clamp01(Mathf.Abs(pose.Speed) / (1.08f * RidePace.Cruise)), t = pose.Flipping ? pose.FlipProgress : 0f;
            bool still = !air && Mathf.Abs(pose.Speed) < 0.5f && pose.Crouch < 0.05f && squash < 0.05f, pedals = pose.PushCycle >= 0f;
            float crouch = still ? 0.12f + 0.02f * Mathf.Sin(idle * 2.1f) : 0.3f + 0.2f * rush;
            if (air) crouch = pose.VerticalSpeed > 0.5f ? 0.75f : 0.5f;
            if (pose.Grinding || pose.Manual != 0) crouch = 0.5f;
            if (pose.Boosting || pose.Sliding) crouch = 0.75f;
            if (!air) crouch = Mathf.Lerp(crouch, 1f, Mathf.Max(pose.Crouch, squash));
            float bob = pedals ? Mathf.Sin(pose.PushCycle * Mathf.PI * 4f) * 0.025f : 0f;
            var saddle = OnBike(new Vector3(0f, BoardModel.CrankHeight, -0.13f), mirror);
            var p = new FigurePose
            {
                HipHeight = saddle.y + Mathf.Lerp(0.68f, 0.42f, crouch) + bob,
                HipShift = saddle.z - 0.08f - 0.1f * crouch,
                HipBack = saddle.x + (pedals ? Mathf.Sin(pose.PushCycle * Mathf.PI * 2f) * 0.035f : 0f),
                HipTwist = 90f, Twist = 90f, Bend = 0f,
                Tilt = 30f + 20f * crouch,
                Look = pose.Facing < 0 ? 160f : 90f,
                Nod = -4f - 6f * crouch,
                Splay = 0.35f + 0.3f * crouch
            };
            Quaternion on = BoardTurn(mirror) * Toes(90f);
            p.TurnFront = p.TurnRear = on;
            p.FootFront = OnBike(BoardModel.Pedal(-1f, crankAngle), mirror);
            p.FootRear = OnBike(BoardModel.Pedal(1f, crankAngle), mirror);
            p.HandFront = OnBike(board.Grip(-1f), mirror);
            p.HandRear = OnBike(board.Grip(1f), mirror);

            Vector3 total = TrickNamer.FlipRotation(pose.Flip);
            if (t > 0f && Mathf.Abs(total.x) > 1f)
            {
                // The frame swings under the rider: both boots off, up and back until it has come round.
                float clear = Mathf.Sqrt(Bump(t));
                p.FootFront = Vector3.Lerp(p.FootFront, saddle + new Vector3(-0.17f, 0.3f, -0.12f), clear);
                p.FootRear = Vector3.Lerp(p.FootRear, saddle + new Vector3(0.17f, 0.36f, -0.04f), clear);
                p.HipHeight += 0.12f * clear;
            }
            if (t > 0f && Mathf.Abs(total.y) > 1f)
            {
                float open = Mathf.Sqrt(Bump(t));
                p.HandFront = Vector3.Lerp(new Vector3(-0.3f, 0.9f, 0.22f), new Vector3(-0.46f, 1.02f, 0.16f), open);
                p.HandRear = Vector3.Lerp(new Vector3(0.3f, 0.9f, 0.22f), new Vector3(0.46f, 1.02f, 0.16f), open);
                p.Tilt -= 10f * open;
            }
            var chestNow = new Vector3(p.HipBack, p.HipHeight + 0.35f, p.HipShift + 0.15f);
            switch (pose.Grab)
            {
                case GrabType.Indy:
                    p.HandFront = chestNow + new Vector3(-0.58f, 0.16f, 0.06f);
                    p.HandRear = chestNow + new Vector3(0.58f, 0.16f, 0.06f);
                    p.Tilt = 6f;
                    break;
                case GrabType.Mute: p.HandFront = chestNow + new Vector3(-0.5f, 0.34f, 0.12f); p.Tilt = 20f; break;
                case GrabType.Tail: p.HandRear = OnBike(new Vector3(0.05f, 0.63f, -0.14f), mirror); p.HandFront = OnBike(board.Grip(-1f), mirror); p.Tilt = 14f; break;
                case GrabType.Nose:
                    // Stretched out flat behind the bars.
                    p.HipHeight = saddle.y + 0.58f; p.HipShift = -0.42f; p.Tilt = 72f; p.Nod = -34f;
                    p.FootFront = new Vector3(-0.12f, p.HipHeight - 0.06f, -1.02f);
                    p.FootRear = new Vector3(0.12f, p.HipHeight - 0.1f, -1.02f);
                    p.TurnFront = p.TurnRear = Toes(90f, -60f);
                    break;
            }
            if (pose.Manual != 0) p.HipShift += pose.Manual < 0 ? -0.16f : 0.12f;
            return p;
        }
    }
}
