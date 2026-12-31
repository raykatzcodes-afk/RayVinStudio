using UnityEngine;

namespace GravityDebt.Board
{
    /// <summary>
    /// The keyboard version of the right stick. Holding Space loads and letting go pops; the arrows held then pick the flip,
    /// E scoops further and Q makes it a nollie. In the air an arrow flips the board on its own.
    /// </summary>
    public sealed class KeyboardFlicks
    {
        const float FullHold = 0.4f;
        const float DiagonalMemory = 0.12f;     // two arrows are never let go in the same instant
        const float ArrowMemory = 0.1f;
        const float RefineTime = 0.08f;
        const float TapTime = 0.18f;            // up or down for longer than this is a manual, not a flip

        int lastX, lastY, recentX, recentY, diagonalX, diagonalY;
        float recentAt, diagonalAt, loadedAt, firedAt, verticalAt;
        bool loading, nollieHeld, firedPop, firedNollie, verticalTap;
        FlipType fired;

        public bool Loaded => loading;
        /// <summary>-1 manual, 1 nose manual, 0 neither.</summary>
        public int Manual { get; private set; }

        public KeyboardFlicks() { Reset(); }

        public void Reset()
        {
            lastX = lastY = Manual = 0;
            recentAt = diagonalAt = firedAt = verticalAt = -10f;
            loading = verticalTap = false;
        }

        public bool Feed(int x, int y, bool space, bool nollie, bool scoop, bool airborne, float time, out Flick flick)
        {
            flick = default;
            bool pressed = x != 0 && x != lastX || y != 0 && y != lastY;
            bool newVertical = y != 0 && y != lastY;
            bool released = x == 0 && y == 0 && (lastX != 0 || lastY != 0);
            lastX = x;
            lastY = y;
            if (x != 0 || y != 0) { recentX = x; recentY = y; recentAt = time; }
            if (x != 0 && y != 0) { diagonalX = x; diagonalY = y; diagonalAt = time; }
            if (newVertical) { verticalAt = time; verticalTap = !space; }
            UpdateManual(x, y, space, time);

            if (space)
            {
                if (!loading) { loading = true; loadedAt = time; nollieHeld = false; }
                nollieHeld |= nollie;
                return false;
            }
            if (loading)
            {
                loading = verticalTap = false;
                int pickX = 0, pickY = 0;
                if (time - diagonalAt < DiagonalMemory) { pickX = diagonalX; pickY = diagonalY; }
                else if (time - recentAt < ArrowMemory) { pickX = recentX; pickY = recentY; }
                float strength = Mathf.Lerp(0.4f, 1f, Mathf.Clamp01((time - loadedAt) / FullHold));
                Manual = 0;
                flick = Fire(new Flick(strength, TrickGuide.FromKeys(pickX, pickY, scoop), nollieHeld || nollie), time);
                return true;
            }

            if (pressed && time - firedAt <= RefineTime)
            {
                verticalTap = false;
                FlipType better = TrickGuide.FromKeys(x, y, scoop);
                if (better == fired) return false;
                fired = better;
                flick = new Flick(firedPop ? 1f : 0f, better, firedNollie, true);
                return true;
            }
            if (!airborne) return false;
            if (pressed && x != 0)
            {
                verticalTap = false;
                flick = Fire(new Flick(0f, TrickGuide.FromKeys(x, y, scoop)), time);
                return true;
            }
            if (released && verticalTap && time - verticalAt <= TapTime)
            {
                verticalTap = false;
                flick = Fire(new Flick(0f, TrickGuide.FromKeys(0, recentY, scoop)), time);
                return true;
            }
            return false;
        }

        Flick Fire(Flick value, float time)
        {
            fired = value.Flip;
            firedPop = value.IsPop;
            firedNollie = value.Nollie;
            firedAt = time;
            return value;
        }

        void UpdateManual(int x, int y, bool space, float time)
        {
            if (space && Manual != 0) return;       // loading a pop out of the manual
            Manual = !space && x == 0 && y != 0 && time - verticalAt > TapTime && time - firedAt > TapTime ? y : 0;
        }
    }
}
