using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace GravityDebt.Board
{
    public enum FlipType
    {
        None, Kickflip, Heelflip, ShoveIt, FrontsideShoveIt, VarialKickflip, VarialHeelflip, ThreeSixtyFlip,
        ThreeSixtyHeelflip, Hardflip, InwardHeelflip, Impossible, FrontsideThreeSixtyShoveIt, DoubleKickflip, DoubleHeelflip
    }
    public enum GrabType { None, Indy, Melon, Nose, Tail, Mute, Stalefish }
    public enum GrindType
    {
        FiftyFifty, Boardslide, Nosegrind, FiveO, Lipslide, Noseslide, Tailslide, Crooked, Smith, Feeble
    }

    /// <summary>Names, base scores and board rotation for single tricks.</summary>
    public static class TrickNamer
    {
        public const int OllieScore = 50;

        /// <summary>Nearest half turn, unsigned: 0, 180, 360...</summary>
        public static int RoundSpin(float degrees) => Mathf.FloorToInt(Mathf.Abs(degrees) / 180f + 0.5f) * 180;

        public static int SpinScore(int spin)
        {
            int halves = spin / 180;
            return halves * 100 + halves * (halves - 1) * 25;
        }

        readonly struct FlipInfo
        {
            public readonly string Name;
            public readonly int Score;
            public readonly Vector3 Turn;
            public readonly float Seconds;
            public FlipInfo(string name, int score, float roll, float yaw, float pitch, float seconds)
            { Name = name; Score = score; Turn = new Vector3(roll, yaw, pitch); Seconds = seconds; }
        }

        static FlipInfo Info(FlipType flip)
        {
            switch (flip)
            {
                case FlipType.Kickflip: return new FlipInfo("Kickflip", 150, 360f, 0f, 0f, 0.36f);
                case FlipType.Heelflip: return new FlipInfo("Heelflip", 150, -360f, 0f, 0f, 0.36f);
                case FlipType.ShoveIt: return new FlipInfo("Shove-it", 120, 0f, -180f, 0f, 0.32f);
                case FlipType.FrontsideShoveIt: return new FlipInfo("Frontside Shove-it", 120, 0f, 180f, 0f, 0.32f);
                case FlipType.VarialKickflip: return new FlipInfo("Varial Kickflip", 240, 360f, -180f, 0f, 0.42f);
                case FlipType.VarialHeelflip: return new FlipInfo("Varial Heelflip", 240, -360f, 180f, 0f, 0.42f);
                case FlipType.ThreeSixtyFlip: return new FlipInfo("360 Flip", 340, 360f, -360f, 0f, 0.48f);
                case FlipType.ThreeSixtyHeelflip: return new FlipInfo("360 Heelflip", 360, -360f, 360f, 0f, 0.48f);
                case FlipType.Hardflip: return new FlipInfo("Hardflip", 280, 360f, 180f, 0f, 0.42f);
                case FlipType.InwardHeelflip: return new FlipInfo("Inward Heelflip", 280, -360f, -180f, 0f, 0.42f);
                case FlipType.Impossible: return new FlipInfo("Impossible", 300, 0f, 0f, -360f, 0.44f);
                case FlipType.FrontsideThreeSixtyShoveIt:
                    return new FlipInfo("Frontside 360 Shove-it", 260, 0f, 360f, 0f, 0.44f);
                case FlipType.DoubleKickflip: return new FlipInfo("Double Kickflip", 380, 720f, 0f, 0f, 0.56f);
                case FlipType.DoubleHeelflip: return new FlipInfo("Double Heelflip", 380, -720f, 0f, 0f, 0.56f);
                default: return new FlipInfo("Ollie", 0, 0f, 0f, 0f, 0f);
            }
        }

        public static string FlipName(FlipType flip) => Info(flip).Name;
        public static int FlipScore(FlipType flip) => Info(flip).Score;
        /// <summary>Total board rotation for a regular rider, degrees: x is roll about its length, y is yaw, z is pitch.</summary>
        public static Vector3 FlipRotation(FlipType flip) => Info(flip).Turn;
        /// <summary>Seconds with air to spare. FlipClock goes faster when the ground is close.</summary>
        public static float FlipDuration(FlipType flip) => Info(flip).Seconds;

        public static string PopName(FlipType flip, bool nollie)
            => !nollie ? FlipName(flip) : flip == FlipType.None ? "Nollie" : "Nollie " + FlipName(flip);

        public static string GrabName(GrabType grab)
        {
            switch (grab)
            {
                case GrabType.Indy: return "Indy Grab";
                case GrabType.Melon: return "Melon Grab";
                case GrabType.Nose: return "Nose Grab";
                case GrabType.Tail: return "Tail Grab";
                case GrabType.Mute: return "Mute Grab";
                case GrabType.Stalefish: return "Stalefish Grab";
                default: return "";
            }
        }

        public static string GrindName(GrindType grind)
        {
            switch (grind)
            {
                case GrindType.FiftyFifty: return "50-50";
                case GrindType.FiveO: return "5-0";
                case GrindType.Crooked: return "Crooked Grind";
                case GrindType.Smith: return "Smith Grind";
                case GrindType.Feeble: return "Feeble Grind";
                default: return grind.ToString();
            }
        }

        public static int GrindScore(GrindType grind)
        {
            switch (grind)
            {
                case GrindType.FiftyFifty: return 100;
                case GrindType.Boardslide: return 150;
                case GrindType.Lipslide:
                case GrindType.Nosegrind:
                case GrindType.FiveO: return 170;
                default: return 210;
            }
        }

        /// <summary>True when the board lies across the rail.</summary>
        public static bool IsSlide(GrindType grind) => grind == GrindType.Boardslide || grind == GrindType.Lipslide
            || grind == GrindType.Noseslide || grind == GrindType.Tailslide;

        /// <summary>Picks a grind from how the board meets the rail and where the left stick leans.</summary>
        /// <param name="across">Degrees between board and rail, 0..90.</param>
        /// <param name="noseOver">The nose has crossed the rail, rather than the tail.</param>
        /// <param name="lean">-1 back .. 1 forward.</param>
        /// <param name="toward">-1 leaning away from the side the rider came from .. 1 leaning toward it.</param>
        public static GrindType PickGrind(float across, bool noseOver, float lean, float toward)
        {
            if (across > 40f)
                return lean > 0.5f ? GrindType.Noseslide : lean < -0.5f ? GrindType.Tailslide
                    : noseOver ? GrindType.Boardslide : GrindType.Lipslide;
            bool side = Mathf.Abs(toward) > 0.4f;
            if (lean > 0.4f) return side ? GrindType.Crooked : GrindType.Nosegrind;
            if (lean < -0.4f) return !side ? GrindType.FiveO : toward > 0f ? GrindType.Smith : GrindType.Feeble;
            return GrindType.FiftyFifty;
        }
    }

    /// <summary>Everything done between leaving the ground and rolling away. Rails, walls and manuals join air tricks into one line.</summary>
    public sealed class TrickCombo
    {
        const float GrabMinTime = 0.15f;
        const float BigAirTime = 1f;
        const float GlideMinTime = 0.8f;
        const float ManualMinTime = 0.3f;

        readonly List<string> names = new List<string>();
        readonly List<string> flips = new List<string>();
        readonly List<GrabType> grabs = new List<GrabType>();
        int score;
        bool inAir, popped, nollie, inGrind, inManual, noseManual;
        int flipPoints;
        float manualTime;
        float airTime, glideTime, spin;
        GrabType grab;
        float grabTime;
        GrindType grind;
        float grindTime;

        public int PartCount => names.Count;
        public string Name => string.Join(" + ", names);

        /// <summary>Base score with a quarter extra for every part after the first.</summary>
        public int Score => names.Count == 0 ? 0 : Mathf.RoundToInt(score * (1f + 0.25f * (names.Count - 1)));

        public void Clear()
        {
            names.Clear();
            score = 0;
            inAir = inGrind = inManual = false;
            ResetAir();
            grindTime = manualTime = 0f;
        }

        public void BeginAir(bool wasPopped, bool wasNollie = false)
        {
            CloseManual();
            CloseGrind();
            CloseAir();
            ResetAir();
            inAir = true;
            popped = wasPopped;
            nollie = wasPopped && wasNollie;
        }

        /// <summary>A finished move of its own in the middle of an air, such as a wall ride.</summary>
        public void AddMove(string name, int points)
        {
            BeginAir(false);
            names.Add(name);
            score += points;
        }

        public void BeginManual(bool nose)
        {
            Finish();
            inManual = true;
            noseManual = nose;
            manualTime = 0f;
        }

        public void HoldManual(float seconds) { if (inManual) manualTime += seconds; }

        public void AddFlip(FlipType flip, bool late = false)
        {
            if (!inAir || flip == FlipType.None) return;
            flips.Add(late ? "Late " + TrickNamer.FlipName(flip) : TrickNamer.FlipName(flip));
            flipPoints += TrickNamer.FlipScore(flip) + (late ? 60 : 0);
        }

        public void AddAir(float seconds, float spinDegrees, bool gliding)
        {
            if (!inAir) return;
            airTime += seconds;
            spin += spinDegrees;
            if (gliding) glideTime += seconds;
        }

        /// <summary>Call every step in the air, with None when nothing is held.</summary>
        public void HoldGrab(GrabType held, float seconds)
        {
            if (!inAir) return;
            if (held != grab) { CloseGrab(); grab = held; }
            if (grab != GrabType.None) grabTime += seconds;
        }

        public void BeginGrind(GrindType type)
        {
            Finish();
            grind = type;
            grindTime = 0f;
            inGrind = true;
        }

        public void HoldGrind(float seconds) { if (inGrind) grindTime += seconds; }

        /// <summary>Closes open parts. Name and Score are final after this.</summary>
        public void Finish()
        {
            CloseAir();
            CloseGrind();
            CloseManual();
        }

        void ResetAir()
        {
            flips.Clear();
            grabs.Clear();
            popped = nollie = false;
            flipPoints = 0;
            airTime = glideTime = spin = grabTime = heldGrabTime = 0f;
            grab = GrabType.None;
        }

        float heldGrabTime;

        void CloseGrab()
        {
            if (grab != GrabType.None && grabTime >= GrabMinTime)
            {
                heldGrabTime += grabTime;
                if (!grabs.Contains(grab)) grabs.Add(grab);
            }
            grab = GrabType.None;
            grabTime = 0f;
        }

        void CloseAir()
        {
            if (!inAir) return;
            inAir = false;
            CloseGrab();

            int turned = TrickNamer.RoundSpin(spin);
            int points = TrickNamer.SpinScore(turned);
            var text = new StringBuilder();
            points += flipPoints;
            foreach (string f in flips)
            {
                if (text.Length > 0) text.Append(" to ");
                text.Append(f);
            }
            foreach (GrabType g in grabs)
            {
                if (text.Length > 0) text.Append(' ');
                text.Append(TrickNamer.GrabName(g));
                points += 80;
            }
            points += Mathf.RoundToInt(heldGrabTime * 100f);
            if (glideTime >= GlideMinTime)
            {
                if (text.Length > 0) text.Append(' ');
                text.Append("Glide");
                points += Mathf.RoundToInt(glideTime * 40f);
            }

            bool bigAir = airTime >= BigAirTime;
            if (text.Length == 0)
            {
                if (popped) text.Append(nollie ? "Nollie" : "Ollie");
                else if (turned > 0) text.Append("Air");
                else if (bigAir) text.Append("Big Air");
            }
            if (text.Length == 0) return;

            if (popped) points += TrickNamer.OllieScore;
            if (bigAir) points += Mathf.RoundToInt((airTime - glideTime * 0.8f) * 60f);
            if (nollie)
            {
                points += 30;
                if (flips.Count > 0 || grabs.Count > 0) text.Insert(0, "Nollie ");
            }
            names.Add(turned > 0 ? turned + " " + text : text.ToString());
            score += Math.Max(points, 0);
        }

        void CloseManual()
        {
            if (!inManual) return;
            inManual = false;
            if (manualTime < ManualMinTime) return;
            names.Add(noseManual ? "Nose Manual" : "Manual");
            score += 60 + Mathf.RoundToInt(manualTime * 90f);
        }

        void CloseGrind()
        {
            if (!inGrind) return;
            inGrind = false;
            names.Add(TrickNamer.GrindName(grind));
            score += TrickNamer.GrindScore(grind) + Mathf.RoundToInt(grindTime * 120f);
        }
    }
}
