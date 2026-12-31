using UnityEngine;

namespace GravityDebt.Board
{
    public readonly struct Flick
    {
        /// <summary>0..1, scales pop height. 0 is a flick without a load: it turns the board in the air but never pops.</summary>
        public readonly float Strength;
        public readonly FlipType Flip;
        public readonly bool Nollie;
        /// <summary>Corrects the flip of the flick just before it, instead of being a new one.</summary>
        public readonly bool Refines;

        /// <summary>1 straight at one of the flick directions, 0 halfway between two.</summary>
        public readonly float Accuracy;

        public bool IsPop => Strength > 0f;

        public Flick(float strength, FlipType flip, bool nollie = false, bool refines = false, float accuracy = 1f)
        { Strength = strength; Flip = flip; Nollie = nollie; Refines = refines; Accuracy = accuracy; }
    }

    /// <summary>
    /// Reads the right stick. Rest it on the bottom edge to load (top edge for nollies), then flick to another edge.
    /// The pop fires on the very sample that reaches the edge. If the stick is still turning just after that, a second
    /// flick marked Refines corrects which flip it is. Slow flicks pop too, only lower. TrickGuide holds the gestures.
    /// </summary>
    public sealed class FlickRecognizer
    {
        const float LoadCone = 70f;             // degrees either side of straight down (or up) that count as loaded
        const float SideLimit = 105f;           // flicks end no further round than this
        const float CornerAngle = 31f;          // loads further to the side than this are corner loads
        const float LoadMemory = 0.08f;         // s, so quick rolls round the edge still count from where the stick rested
        const float ReturnTime = 0.04f;
        const float RestMagnitude = 0.35f;
        const float RestTime = 0.25f;           // resting in the middle this long forgets the load
        const float HoldToLoad = 0.12f;
        const float FastFlick = 0.06f, SlowFlick = 0.35f, FullLoad = 0.12f;
        const float RefineTime = 0.06f, RefineLimit = 0.09f, StillTurning = 6f;
        const float ManualMin = 0.22f, ManualKeep = 0.14f, ManualCone = 40f, ManualDelay = 0.1f;

        enum Phase { Rest, Loaded, Leaving, Spent }

        Phase phase;
        bool loadUp, firedInAir, refining, middle;
        float loadAngle, loadedAt, leftAt, returnedAt, middleAt, lastTime;
        LoadSide side;
        float firedAt, firedAngle, lastAngle;
        FlipType fired;
        int manualSide;
        float manualSince;

        /// <summary>GameSettings.FlickSensitivity: 0.5 needs a big flick, 1.5 a small one.</summary>
        public float Sensitivity { get; set; } = 1f;
        /// <summary>Mirrors left and right.</summary>
        public bool Goofy { get; set; }

        public bool Loaded => phase == Phase.Loaded;
        /// <summary>-1 manual, 1 nose manual, 0 neither: the stick held slightly down or up.</summary>
        public int Manual { get; private set; }

        float EdgeMagnitude => 0.78f - (Mathf.Clamp(Sensitivity, 0.5f, 1.5f) - 1f) * 0.3f;
        float LoadMagnitude => 0.6f - (Mathf.Clamp(Sensitivity, 0.5f, 1.5f) - 1f) * 0.2f;

        public void Reset()
        {
            phase = Phase.Rest;
            refining = middle = firedInAir = false;
            Manual = manualSide = 0;
        }

        /// <summary>Feed every sample in time order. True when there is a flick to act on.</summary>
        public bool Feed(Vector2 stick, float time, bool airborne, out Flick flick)
        {
            flick = default;
            if (Goofy) stick.x = -stick.x;
            float dt = Mathf.Max(0f, time - lastTime);
            lastTime = time;
            float magnitude = stick.magnitude;
            float fromUp = magnitude > 0.01f ? Mathf.Atan2(stick.x, stick.y) * Mathf.Rad2Deg : 0f;
            UpdateManual(magnitude, fromUp, time);

            if (refining && Refine(magnitude, fromUp, time, out flick)) return true;

            bool pressed = magnitude >= LoadMagnitude;
            bool below = pressed && Mathf.Abs(fromUp) >= 180f - LoadCone;
            bool above = pressed && Mathf.Abs(fromUp) <= LoadCone;

            if (phase == Phase.Spent)
            {
                if (magnitude < EdgeMagnitude * 0.7f) phase = Phase.Rest;
                else if (refining) return false;
                // Straight across to load again, too fast to be seen in the middle.
                else if (Mathf.Abs(Mathf.DeltaAngle(fromUp, firedAngle)) > 60f && (below || above && !airborne)) Load(above, fromUp, time);
                // Held up since a flick in the air: the player is waiting to nollie.
                else if (firedInAir && above && time - firedAt >= HoldToLoad) Load(true, fromUp, time);
                else return false;
            }

            if (phase == Phase.Rest)
            {
                if (below) Load(false, fromUp, time);
                else if (airborne)
                {
                    if (magnitude < EdgeMagnitude) return false;
                    loadUp = false;
                    side = LoadSide.Middle;
                    flick = Fire(0f, fromUp, time, true);
                    return true;
                }
                else if (above) Load(true, fromUp, time);
                return false;
            }

            // Loaded or on the way out of it.
            float relative = loadUp ? MirrorVertically(fromUp) : fromUp;
            if (loadUp ? above : below)
            {
                // A flick across the corner can brush the load zone on its way out: only a real return moves the load.
                if (phase == Phase.Leaving) returnedAt = time;
                if (time - returnedAt >= ReturnTime) loadAngle += (SideOffset(relative) - loadAngle) * (1f - Mathf.Exp(-dt / LoadMemory));
                phase = Phase.Loaded;
                middle = false;
                return false;
            }
            if (phase == Phase.Loaded)
            {
                phase = Phase.Leaving;
                leftAt = time;
            }
            if (magnitude >= EdgeMagnitude && Mathf.Abs(relative) <= SideLimit)
            {
                side = loadAngle < -CornerAngle ? LoadSide.Left : loadAngle > CornerAngle ? LoadSide.Right : LoadSide.Middle;
                flick = Fire(StrengthOf(time - leftAt, leftAt - loadedAt), fromUp, time, false);
                return true;
            }
            if (magnitude >= RestMagnitude) middle = false;
            else if (!middle) { middle = true; middleAt = time; }
            else if (time - middleAt > RestTime) phase = Phase.Rest;
            return false;
        }

        void Load(bool up, float fromUp, float time)
        {
            phase = Phase.Loaded;
            loadUp = up;
            loadedAt = time;
            returnedAt = time - ReturnTime;
            loadAngle = SideOffset(up ? MirrorVertically(fromUp) : fromUp);
            middle = refining = false;
        }

        Flick Fire(float strength, float fromUp, float time, bool inAir)
        {
            phase = Phase.Spent;
            firedInAir = inAir;
            firedAt = time;
            firedAngle = lastAngle = fromUp;
            fired = TrickGuide.FromStick(side, EndOf(loadUp ? MirrorVertically(fromUp) : fromUp));
            refining = true;
            Manual = manualSide = 0;
            return new Flick(strength, fired, loadUp, false, AccuracyOf(loadUp ? MirrorVertically(fromUp) : fromUp));
        }

        bool Refine(float magnitude, float fromUp, float time, out Flick flick)
        {
            flick = default;
            if (magnitude < EdgeMagnitude * 0.9f) { refining = false; return false; }   // on its way back
            float age = time - firedAt;
            bool turning = Mathf.Abs(Mathf.DeltaAngle(lastAngle, fromUp)) >= StillTurning;
            lastAngle = fromUp;
            if (age > RefineLimit || age > RefineTime && !turning) { refining = false; return false; }
            float relative = loadUp ? MirrorVertically(fromUp) : fromUp;
            if (Mathf.Abs(relative) > SideLimit) return false;
            firedAngle = fromUp;
            FlipType now = TrickGuide.FromStick(side, EndOf(relative));
            if (now == fired) return false;
            fired = now;
            flick = new Flick(firedInAir ? 0f : 1f, now, loadUp, true);
            return true;
        }

        void UpdateManual(float magnitude, float fromUp, float time)
        {
            float off = Mathf.Abs(fromUp);
            int now = off <= ManualCone ? 1 : off >= 180f - ManualCone ? -1 : 0;
            if (Manual != 0)
            {
                // Pressing on to the edge loads a pop out of the manual, so that keeps it up.
                if (magnitude < ManualKeep || (off <= 90f ? 1 : -1) != Manual) Manual = manualSide = 0;
                return;
            }
            if (magnitude < ManualMin || magnitude >= LoadMagnitude - 0.04f || phase == Phase.Spent) now = 0;
            if (now != manualSide) { manualSide = now; manualSince = time; }
            if (now != 0 && time - manualSince >= ManualDelay) Manual = now;
        }

        static float MirrorVertically(float fromUp) => fromUp >= 0f ? 180f - fromUp : -180f - fromUp;

        /// <summary>Degrees from straight down, positive to the right.</summary>
        static float SideOffset(float fromUp) => MirrorVertically(fromUp);

        static FlickEnd EndOf(float degreesFromAhead)
        {
            float a = Mathf.Abs(degreesFromAhead);
            bool left = degreesFromAhead < 0f;
            if (a < 22.5f) return FlickEnd.Ahead;
            if (a < 67.5f) return left ? FlickEnd.AheadLeft : FlickEnd.AheadRight;
            return left ? FlickEnd.Left : FlickEnd.Right;
        }

        /// <summary>Directions are 45 degrees apart; a little miss is free.</summary>
        static float AccuracyOf(float degreesFromAhead)
        {
            float off = Mathf.Abs(Mathf.DeltaAngle(0f, degreesFromAhead)) % 45f;
            return 1f - Mathf.InverseLerp(6f, 22.5f, Mathf.Min(off, 45f - off));
        }

        static float StrengthOf(float flickTime, float loadTime)
        {
            float snap = Mathf.Lerp(1f, 0.35f, Mathf.InverseLerp(FastFlick, SlowFlick, flickTime));
            float load = Mathf.Lerp(0.8f, 1f, Mathf.Clamp01(loadTime / FullLoad));
            return snap * load;
        }
    }
}
