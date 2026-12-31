using GravityDebt.Core;
using UnityEngine;

namespace GravityDebt.Board
{
    /// <summary>
    /// What each moment looks like. Rider space: chest toward +x, nose toward +z. The board lives in visual space, which is the
    /// same for a regular rider and mirrored left to right for a goofy one.
    /// </summary>
    public sealed partial class BoardVisual
    {
        float spotFront = FrontSpot, spotRear = RearSpot;      // where the boots stand along the deck

        const float StrokeTime = 0.7f;      // BoardTuning.PushPeriod

        bool PushesWithAFoot => kind == RideKind.Street && rider == RiderClass.Skater;     // the Moonboard floats out of reach of the ground

        static float Bump(float t) => t <= 0f || t >= 1f ? 0f : Mathf.Sin(t * Mathf.PI);

        void PoseBoard(float mirror, bool air, float dt)
        {
            // The tail (or nose) cracks down, then the sliding foot drags the deck level.
            float snap = air ? Bump(Mathf.Pow(Mathf.Clamp01(sincePop / 0.3f), 0.75f)) : 0f;
            float pitch = (nolliePop ? 38f : -38f) * snap;
            float roll = -steer * (air ? 3f : 14f), lift = 0f, low = 0f;
            if (air && !pose.Flipping) pitch += Mathf.Clamp(-pose.VerticalSpeed * 2.2f, -10f, 9f) * Mathf.Clamp01(sincePop * 3f - 0.6f);
            if (pose.Manual != 0) pitch = pose.Manual * 16f + pose.ManualBalance * 9f;
            if (pose.Grinding)
            {
                low = 0.055f;
                switch (pose.Grind)
                {
                    case GrindType.Nosegrind: pitch = 16f; break;
                    case GrindType.Crooked: pitch = 15f; roll = 10f; break;
                    case GrindType.FiveO: pitch = -17f; break;
                    case GrindType.Smith: pitch = 13f; roll = -14f; break;
                    case GrindType.Feeble: pitch = 10f; roll = 14f; break;
                    case GrindType.Noseslide: pitch = 9f; break;
                    case GrindType.Tailslide: pitch = -9f; break;
                    default: roll = -pose.Balance * 6f; break;
                }
            }
            // Every grab tweaks the board its own way: the held edge or end comes up to the hand.
            switch (pose.Grab)
            {
                case GrabType.Indy: roll += 17f * mirror; pitch -= 5f; break;
                case GrabType.Mute: roll += 14f * mirror; pitch += 9f; break;
                case GrabType.Melon: roll -= 20f * mirror; pitch -= 9f; break;
                case GrabType.Stalefish: roll -= 18f * mirror; pitch += 6f; break;
                case GrabType.Tail: pitch += 21f; break;
                case GrabType.Nose: pitch -= 21f; break;
            }
            if (sinceCatch < 0.14f) lift = 0.045f * Bump(sinceCatch / 0.14f);
            // The end that cracked rests on the ground until the jump has carried it up.
            if (snap > 0f) lift += Mathf.Max(0f, Mathf.Sin(Mathf.Abs(pitch) * Mathf.Deg2Rad) * 0.4f - Mathf.Max(0f, pose.VerticalSpeed) * sincePop);
            sink = Mathf.Lerp(sink, low, 1f - Mathf.Exp(-14f * dt));

            Quaternion goal = Quaternion.Euler(pitch, 0f, roll);
            boardLean = snap > 0f || pose.Flipping ? goal : Quaternion.Slerp(boardLean, goal, 1f - Mathf.Exp(-(pose.Grab != GrabType.None ? 9f : 20f) * dt));

            Quaternion turn = Quaternion.identity;
            if (pose.Flipping)
            {
                Vector3 total = TrickNamer.FlipRotation(pose.Flip) * pose.FlipProgress;
                turn = Quaternion.Euler(0f, total.y * mirror, 0f) * Quaternion.Euler(total.z, 0f, 0f) * Quaternion.Euler(0f, 0f, total.x * mirror);
            }
            if (board.Strapped)
            {
                // Bound feet: the rider goes round with the board.
                var middle = new Vector3(0f, WholeTurnHeight, 0f);
                whole.localRotation = turn;
                whole.localPosition = middle - turn * middle;
                turn = Quaternion.identity;
            }
            else
            {
                whole.localRotation = Quaternion.identity;
                whole.localPosition = Vector3.zero;
            }

            // Lean about the wheels still on the ground, flip about the deck's middle.
            float end = pitch < 0f ? -0.25f : 0.25f;
            var foot = new Vector3(0f, 0f, Mathf.Abs(pitch) > 1f && !air ? end : 0f);
            Vector3 position = foot - boardLean * foot;
            var center = new Vector3(0f, board.DeckTop, 0f);
            Quaternion all = boardLean * turn;
            if (turn != Quaternion.identity) position = center - all * center + Vector3.down * (0.06f * Bump(pose.FlipProgress));
            boardPivot.localRotation = all;
            boardPivot.localPosition = position + Vector3.up * (lift - sink);

            float wantFront = FrontSpot, wantRear = RearSpot;
            if (!board.Strapped)
            {
                if (pose.Crouch > 0.05f && !air) { wantFront = 0.15f; wantRear = -0.37f; }
                if (air && sincePop < 0.16f) { wantFront = nolliePop ? 0.38f : 0.17f + 0.9f * sincePop; wantRear = nolliePop ? -0.18f : -0.38f; }
                if (pose.Manual < 0) wantRear = -0.36f;
                if (pose.Manual > 0) wantFront = 0.34f;
            }
            float slide = 1f - Mathf.Exp(-16f * dt);
            spotFront = Mathf.Lerp(spotFront, wantFront, slide);
            spotRear = Mathf.Lerp(spotRear, wantRear, slide);
        }

        /// <summary>A place on the deck in rider space, allowing for the whole rider's lean.</summary>
        Vector3 OnBoard(float x, float z, float mirror, bool leanOnly)
        {
            Quaternion turn = leanOnly ? boardLean : boardPivot.localRotation;
            Vector3 v = boardPivot.localPosition + turn * new Vector3(x * mirror, board.DeckTop + board.Rise(z), z);
            v = Quaternion.Euler(0f, 0f, -leanNow) * v;
            return new Vector3(v.x * mirror, v.y, v.z);
        }

        Quaternion BoardTurn(float mirror)
        {
            Quaternion q = Quaternion.Euler(0f, 0f, -leanNow) * boardLean;
            return mirror > 0f ? q : new Quaternion(q.x, -q.y, -q.z, q.w);
        }

        /// <summary>A boot whose toes point so far round toward the nose, tipped onto its toes (below 0) or heel.</summary>
        static Quaternion Toes(float towardNose, float tip = 0f) => Quaternion.Euler(0f, -towardNose, 0f) * Quaternion.Euler(0f, 0f, tip);

        FigurePose WantedPose(float mirror, bool air, FeetJob feet)
        {
            float speed = Mathf.Abs(pose.Speed), rush = Mathf.Clamp01(speed / 14f), face = pose.Facing < 0 ? -1f : 1f, deck = board.DeckTop;
            float side = steer * mirror, carve = Mathf.Abs(steer);      // side above 0 leans on the toes
            bool rising = pose.VerticalSpeed > 0.5f, still = !air && speed < 0.5f && pose.Crouch < 0.05f && squash < 0.05f;

            float crouch = 0.26f + 0.12f * rush + 0.2f * carve;
            if (still) crouch = 0.13f + 0.025f * Mathf.Sin(idle * 2.1f);
            if (pose.Grinding) crouch = 0.5f;
            if (pose.Manual != 0) crouch = 0.42f;
            if (pose.Sliding) crouch = 0.62f;
            if (pose.Boosting) crouch = 0.6f;
            if (air) crouch = feet == FeetJob.Flicking ? 0.62f : rising ? 0.72f : 0.4f;
            if (!air) crouch = Mathf.Lerp(crouch, 1f, pose.Crouch);
            if (squash > 0f) crouch = Mathf.Max(crouch, 0.25f + 0.75f * squash);
            // Exploding off the tail stretches the whole body before the knees come up.
            float spring = air && sincePop < 0.13f ? 1f - sincePop / 0.13f : 0f;
            crouch = Mathf.Lerp(crouch, -0.12f, spring);

            var p = new FigurePose
            {
                HipHeight = deck + Mathf.Lerp(0.83f, 0.43f, crouch),
                HipBack = -0.01f - 0.15f * Mathf.Max(0f, crouch),
                HipTwist = 18f * face,
                Bend = 7f + 44f * crouch,
                Twist = (40f - 10f * crouch) * face - 15f * side * face,
                Look = 80f * face,
                Nod = 4f + 8f * crouch,
                Tilt = (3f + 5f * rush) * face,
                Splay = 0.22f + 0.4f * crouch
            };
            Quaternion on = BoardTurn(mirror);
            p.FootFront = OnBoard(0f, spotFront, mirror, true);
            p.FootRear = OnBoard(0f, spotRear, mirror, true);
            p.TurnFront = on * Toes(24f);
            p.TurnRear = on * Toes(-4f, !air && pose.Crouch > 0.3f ? -10f * pose.Crouch : 0f);

            // Toe side drives the hips over the edge; heel side sits back into it.
            if (!air)
            {
                p.HipBack += side > 0f ? 0.05f * side : 0.1f * side;
                p.Bend += side > 0f ? -8f * side : -14f * side;
            }

            // Arms: loose when rolling, wider with speed, flung out when balance matters.
            float wide = still ? 0f : Mathf.Clamp01(0.35f + 0.35f * rush + 0.4f * carve);
            if (air || pose.Grinding || pose.Manual != 0 || pose.Gliding || pose.Sliding) wide = 1f;
            float fold = p.Bend * Mathf.Deg2Rad;
            var chestNow = new Vector3(p.HipBack + 0.4f * Mathf.Sin(fold), p.HipHeight + 0.16f + 0.24f * Mathf.Cos(fold), 0f);
            p.HandFront = chestNow + new Vector3(Mathf.Lerp(0.16f, 0.26f, wide), Mathf.Lerp(-0.42f, -0.08f, wide), Mathf.Lerp(0.36f, 0.58f, wide));
            p.HandRear = chestNow + new Vector3(Mathf.Lerp(0.14f, -0.36f, wide), Mathf.Lerp(-0.4f, -0.08f, wide), -Mathf.Lerp(0.36f, 0.5f, wide));
            float sway = Mathf.Sin(idle * 5.3f) * 0.025f * rush;
            p.HandFront += new Vector3(0.18f * side, -0.13f * side + sway, 0f);
            p.HandRear += new Vector3(-0.14f * side, 0.2f * side - sway, 0.04f * carve);

            if (still) Idle(ref p, face);
            if (!air && pose.Crouch > 0.05f)
            {
                // Wound up: both arms down and back, ready to throw.
                float k = pose.Crouch;
                p.HandFront = Vector3.Lerp(p.HandFront, chestNow + new Vector3(-0.02f, -0.36f, 0.42f), k);
                p.HandRear = Vector3.Lerp(p.HandRear, chestNow + new Vector3(-0.3f, -0.2f, -0.4f), k);
                p.HipShift = -0.03f * k;
                p.Tilt += 8f * face * k;
            }
            if (air) Air(ref p, chestNow, rising, spring, face);
            if (squash > 0.02f)
            {
                p.HandFront += new Vector3(0.1f, -0.34f, -0.04f) * squash;
                p.HandRear += new Vector3(0.04f, -0.26f, 0.02f) * squash;
                p.Bend += 14f * squash;
                p.Nod += 16f * squash;
                p.Splay += 0.4f * squash;
            }
            if (pose.Sliding)
            {
                // Sat right back against the slide.
                p.HipBack -= 0.12f;
                p.Bend = 34f;
                p.Twist = 58f * face;
                p.HandFront = chestNow + new Vector3(0.24f, 0.14f, 0.56f);
                p.HandRear = chestNow + new Vector3(-0.34f, -0.02f, -0.52f);
            }
            if (pose.Boosting)
            {
                p.Tilt = 20f * face;
                p.HipShift = -0.05f * face;
                p.HandFront = chestNow + new Vector3(-0.18f, -0.22f, 0.2f - 0.24f * face);
                p.HandRear = chestNow + new Vector3(0.1f, -0.2f, -0.24f - 0.22f * face);
            }
            if (pose.Gliding)
            {
                float bank = Mathf.Sin(idle * 1.7f) * 0.05f;
                p.HipHeight = deck + 0.6f;
                p.Bend = 26f;
                p.Tilt = 14f * face;
                p.HandFront = chestNow + new Vector3(0.05f, 0.12f + bank, 0.72f);
                p.HandRear = chestNow + new Vector3(-0.05f, 0.12f - bank, -0.72f);
            }
            if (pose.Manual != 0) Manual(ref p, chestNow, face);
            if (pose.Grinding) Grind(ref p, chestNow, mirror);
            if (feet == FeetJob.Flicking) Flick(ref p, deck);
            if (pose.PushCycle >= 0f) Push(ref p, feet, face);
            if (pose.Grab != GrabType.None) Grab(ref p, chestNow, deck, mirror);
            return p;
        }

        /// <summary>Waiting: weight on one leg, one fist on the hip, and a look round now and then.</summary>
        void Idle(ref FigurePose p, float face)
        {
            float breath = Mathf.Sin(idle * 2.1f), glance = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Sin(idle * 0.55f) * 3f - 1.6f));
            p.HipShift = -0.05f;
            p.HipBack = 0.01f;
            p.Bend = 5f - breath * 1.5f;
            p.Tilt = -3f * face;
            p.Twist = 26f * face;
            p.HipTwist = 14f * face;
            p.Look = Mathf.Lerp(62f, -12f, glance) * face;
            p.Nod = 2f + breath * 1.5f;
            p.HandFront = new Vector3(0.14f, p.HipHeight - 0.05f + 0.01f * breath, 0.4f);
            p.HandRear = new Vector3(0.09f, p.HipHeight + 0.06f, -0.29f);
        }

        void Air(ref FigurePose p, Vector3 chestNow, bool rising, float spring, float face)
        {
            if (rising)
            {
                // Hands thrown up with the jump, knees coming to meet the chest.
                p.HandFront = chestNow + new Vector3(0.34f, 0.2f + 0.2f * spring, 0.5f);
                p.HandRear = chestNow + new Vector3(-0.46f, 0.08f + 0.2f * spring, -0.4f);
                p.Bend = Mathf.Lerp(38f, 2f, spring);
            }
            else
            {
                // Hanging, legs reaching for the ground.
                float drop = Mathf.Clamp01(-pose.VerticalSpeed / 7f), paddle = Mathf.Sin(idle * 9f) * 0.07f * drop;
                p.HandFront = chestNow + new Vector3(0.32f, 0.12f + 0.18f * drop + paddle, 0.54f);
                p.HandRear = chestNow + new Vector3(-0.48f, 0.06f + 0.16f * drop - paddle, -0.42f);
                p.Bend = 22f;
                p.Nod = 14f + 8f * drop;
            }
            p.Twist = 50f * face;       // open shoulders, so both arms show from behind
            if (sincePop < 0.12f) p.HipShift = nolliePop ? 0.07f : -0.05f;
            p.Tilt = (nolliePop ? 5f : -4f) * spring + 4f * face;
        }

        void Manual(ref FigurePose p, Vector3 chestNow, float face)
        {
            float over = pose.Manual, tip = pose.ManualBalance;
            p.HipShift = over * 0.15f - tip * 0.07f;
            p.Tilt = -over * 11f + tip * 9f;
            p.Bend = 24f;
            float wave = Mathf.Sin(idle * 7f) * 0.05f;
            p.HandFront = chestNow + new Vector3(0.32f, 0.12f + 0.24f * tip + wave, 0.56f);
            p.HandRear = chestNow + new Vector3(-0.46f, 0.1f - 0.24f * tip - wave, -0.46f);
        }

        void Grind(ref FigurePose p, Vector3 chestNow, float mirror)
        {
            float tip = pose.Balance * mirror;
            switch (pose.Grind)
            {
                case GrindType.Nosegrind: case GrindType.Crooked: case GrindType.Noseslide: p.HipShift = 0.13f; p.Tilt = -7f; break;
                case GrindType.FiveO: case GrindType.Tailslide: p.HipShift = -0.13f; p.Tilt = 8f; break;
                case GrindType.Smith: case GrindType.Feeble: p.HipShift = -0.07f; p.Bend += 8f; break;
            }
            p.HipBack -= 0.1f * tip;        // hips go one way, hands the other
            p.Bend += 16f * tip;
            float wave = Mathf.Sin(idle * 8f) * (0.02f + 0.05f * Mathf.Abs(tip));
            p.HandFront = chestNow + new Vector3(0.36f - 0.2f * tip, 0.1f + 0.2f * Mathf.Abs(tip) + wave, 0.5f);
            p.HandRear = chestNow + new Vector3(-0.44f - 0.14f * tip, 0.08f + 0.16f * Mathf.Abs(tip) - wave, -0.42f);
        }

        /// <summary>One boot flicks off the edge, both clear the spinning deck, then stamp it down at the end of the flip.</summary>
        void Flick(ref FigurePose p, float deck)
        {
            float t = pose.FlipProgress, up = Bump(t), flick = Bump(t / 0.55f), scoop = Bump(t / 0.5f);
            // Every path starts and ends at rest: up fast, a long hang, and a soft stamp.
            float clear = 1f - (1f - up * up) * (1f - up * up);
            flick *= flick;
            scoop *= scoop;
            Vector3 total = TrickNamer.FlipRotation(pose.Flip);
            float edge = Mathf.Abs(total.x) > 1f ? -Mathf.Sign(total.x) : 0f, sweep = Mathf.Abs(total.y) > 1f ? Mathf.Sign(total.y) : 0f;
            float tuck = 0.27f * clear;
            Vector3 front = p.FootFront, rear = p.FootRear;
            Vector3 kicking = new Vector3(0.3f * edge * flick, tuck + 0.03f * flick, 0.17f * flick), scooping = new Vector3(-0.24f * sweep * scoop, tuck * 0.95f, -0.05f * scoop);
            Quaternion kickTurn = Toes(24f + 26f * flick * -edge, -24f * flick), scoopTurn = Toes(-4f - 20f * scoop * sweep, -16f * scoop);
            if (nolliePop)
            {
                // Popped off the nose, so the feet swap jobs.
                p.FootRear = rear + new Vector3(kicking.x, kicking.y, -kicking.z);
                p.FootFront = front + new Vector3(scooping.x, scooping.y, -scooping.z);
                p.TurnRear = Toes(-4f, -24f * flick);
                p.TurnFront = Toes(24f, -16f * scoop);
            }
            else
            {
                p.FootFront = front + kicking;
                p.FootRear = rear + scooping;
                p.TurnFront = kickTurn;
                p.TurnRear = scoopTurn;
            }
            p.HipHeight = deck + 0.6f + 0.1f * clear;
            p.Bend = 34f + 8f * clear;
            p.Nod = 26f;        // eyes on the board
            p.Splay = 0.75f;
        }

        void Push(ref FigurePose p, FeetJob feet, float face)
        {
            float t = pose.PushCycle;
            if (!PushesWithAFoot)
            {
                // No loose foot on snow or sand: throw the weight forward and hop the board along.
                float a = t * Mathf.PI * 2f, hop = Mathf.Max(0f, Mathf.Sin(a)), swing = Mathf.Cos(a);
                p.HipShift += 0.15f * swing * face;
                p.HipHeight += 0.12f * hop - 0.05f;
                boardPivot.localPosition += Vector3.up * (0.09f * hop);
                p.FootFront.y += 0.09f * hop;
                p.FootRear.y += 0.09f * hop;
                p.HandFront += new Vector3(0.05f, 0.24f * hop - 0.12f, 0.2f * swing);
                p.HandRear += new Vector3(0.05f, 0.24f * hop - 0.12f, 0.2f * swing);
                return;
            }
            bool front = feet == FeetJob.PushFront;
            float beside = (front ? -0.27f : 0.27f) * face;     // hips face forward, so each leg has its own side of the board
            float reach, high, tip;
            // The boot stays on the ground only as long as the ground takes to pass under one stride, so it does not skate.
            float contact = Mathf.Clamp(0.88f / Mathf.Max(0.1f, Mathf.Abs(pose.Speed) * StrokeTime), 0.17f, 0.5f);
            if (t < contact)
            {
                // Plant ahead, drive back, roll off the toes.
                float u = t / contact;
                reach = Mathf.Lerp(0.36f, -0.52f, u);
                high = 0.07f * Mathf.Clamp01(u * 4f - 3f);
                tip = Mathf.Lerp(10f, -46f, Mathf.Clamp01(u * 1.6f - 0.6f));
            }
            else
            {
                float u = (t - contact) / (1f - contact);
                reach = Mathf.Lerp(-0.52f, 0.36f, Mathf.SmoothStep(0f, 1f, u));
                high = 0.07f * (1f - u) + 0.2f * Bump(u);
                tip = Mathf.Lerp(-46f, 10f, u);
            }
            float drive = Bump(t / contact), swingArms = Mathf.Cos(t * Mathf.PI * 2f);
            var step = new Vector3(beside, 0.005f + high, reach * face);
            Quaternion on = BoardTurn(MirrorNow), stand = on * Toes(66f * face), stepTurn = Toes(84f * face, tip);
            if (front) { p.FootFront = step; p.TurnFront = stepTurn; p.FootRear.z = Mathf.Lerp(p.FootRear.z, -0.02f, 0.75f); p.TurnRear = stand; }
            else { p.FootRear = step; p.TurnRear = stepTurn; p.FootFront.z = Mathf.Lerp(p.FootFront.z, 0.12f, 0.75f); p.TurnFront = stand; }
            p.HipHeight = board.DeckTop + 0.63f - 0.05f * drive + 0.04f * Bump((t - contact) / (1f - contact));
            p.HipBack = beside * 0.32f;
            p.HipShift = (front ? -0.02f : 0.05f) * face;
            p.HipTwist = 74f * face;
            p.Twist = (70f + (front ? 1f : -1f) * 13f * swingArms) * face;
            p.Bend = 5f;
            p.Tilt = (22f + 7f * drive) * face;
            p.Look = 86f * face;
            p.Nod = 6f;
            p.Splay = 0.05f;
            // Arms and legs swing against each other.
            float s = (front ? -1f : 1f) * swingArms;
            float y = p.HipHeight + 0.22f, ahead = p.HipShift + 0.12f * face;
            p.HandFront = new Vector3(p.HipBack - 0.33f * face, y + 0.1f * Mathf.Max(0f, s), ahead + 0.36f * s * face);
            p.HandRear = new Vector3(p.HipBack + 0.33f * face, y + 0.1f * Mathf.Max(0f, -s), ahead - 0.36f * s * face);
        }

        static float MirrorNow => GameSettings.Goofy ? -1f : 1f;

        void Grab(ref FigurePose p, Vector3 chestNow, float deck, float mirror)
        {
            float end = board.HalfLength * 0.93f, edge = board.HalfWidth + 0.025f;
            p.HipHeight = deck + 0.45f;
            p.Nod = 16f;
            p.Splay = 0.7f;
            var high = new Vector3(-0.12f, 0.42f, 0.5f);        // the other arm is thrown up
            switch (pose.Grab)
            {
                case GrabType.Indy:
                    grabRear = OnBoard(edge, -0.02f, mirror, true);
                    p.Bend = 56f; p.Twist = 34f; p.Tilt = -9f; p.HipBack = -0.17f;
                    p.HandFront = chestNow + high;
                    break;
                case GrabType.Stalefish:
                    grabRear = OnBoard(-edge, -0.05f, mirror, true);
                    p.Bend = 26f; p.Twist = -34f; p.HipTwist = 8f; p.Tilt = -20f; p.HipBack = 0.05f; p.HipShift = 0.07f;
                    p.HandFront = chestNow + new Vector3(0.3f, 0.3f, 0.5f);
                    break;
                case GrabType.Tail:
                    grabRear = OnBoard(0f, -end, mirror, true);
                    p.Bend = 26f; p.Tilt = -30f; p.HipShift = -0.13f; p.Twist = 6f;
                    p.HandFront = chestNow + new Vector3(0.05f, 0.42f, 0.42f);
                    break;
                case GrabType.Melon:
                    grabFront = OnBoard(-edge, 0.03f, mirror, true);
                    p.Bend = 26f; p.Twist = 62f; p.HipTwist = 6f; p.Tilt = 20f; p.HipBack = 0.05f; p.HipShift = -0.07f;
                    p.HandRear = chestNow + new Vector3(0.1f, 0.44f, -0.44f);
                    break;
                case GrabType.Mute:
                    grabFront = OnBoard(edge, 0.08f, mirror, true);
                    p.Bend = 54f; p.Twist = -14f; p.Tilt = 14f; p.HipBack = -0.17f;
                    p.HandRear = chestNow + new Vector3(-0.3f, 0.36f, -0.46f);
                    break;
                case GrabType.Nose:
                    grabFront = OnBoard(0f, end, mirror, true);
                    p.Bend = 28f; p.Tilt = 30f; p.HipShift = 0.13f; p.Twist = 24f;
                    p.HandRear = chestNow + new Vector3(-0.05f, 0.42f, -0.42f);
                    break;
            }
        }
    }
}
