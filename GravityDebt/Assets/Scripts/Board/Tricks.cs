using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace GravityDebt.Board
{
    public enum FlipType { None, Kickflip, Heelflip, ShoveIt, FrontsideShoveIt, VarialKickflip, VarialHeelflip }
    public enum GrabType { None, Indy, Melon, Nose, Tail }
    public enum GrindType { FiftyFifty, Boardslide, Nosegrind, FiveO }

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

        public static string FlipName(FlipType flip)
        {
            switch (flip)
            {
                case FlipType.Kickflip: return "Kickflip";
                case FlipType.Heelflip: return "Heelflip";
                case FlipType.ShoveIt: return "Shove-it";
                case FlipType.FrontsideShoveIt: return "Frontside Shove-it";
                case FlipType.VarialKickflip: return "Varial Kickflip";
                case FlipType.VarialHeelflip: return "Varial Heelflip";
                default: return "Ollie";
            }
        }

        public static int FlipScore(FlipType flip)
        {
            switch (flip)
            {
                case FlipType.Kickflip:
                case FlipType.Heelflip: return 150;
                case FlipType.ShoveIt:
                case FlipType.FrontsideShoveIt: return 120;
                case FlipType.VarialKickflip:
                case FlipType.VarialHeelflip: return 240;
                default: return 0;
            }
        }

        /// <summary>Total board rotation: x is roll about its length, y is yaw. Degrees.</summary>
        public static Vector2 FlipRotation(FlipType flip)
        {
            switch (flip)
            {
                case FlipType.Kickflip: return new Vector2(360f, 0f);
                case FlipType.Heelflip: return new Vector2(-360f, 0f);
                case FlipType.ShoveIt: return new Vector2(0f, -180f);
                case FlipType.FrontsideShoveIt: return new Vector2(0f, 180f);
                case FlipType.VarialKickflip: return new Vector2(360f, -180f);
                case FlipType.VarialHeelflip: return new Vector2(-360f, 180f);
                default: return Vector2.zero;
            }
        }

        public static float FlipDuration(FlipType flip)
        {
            switch (flip)
            {
                case FlipType.None: return 0f;
                case FlipType.ShoveIt:
                case FlipType.FrontsideShoveIt: return 0.36f;
                case FlipType.VarialKickflip:
                case FlipType.VarialHeelflip: return 0.52f;
                default: return 0.44f;
            }
        }

        public static string GrabName(GrabType grab)
        {
            switch (grab)
            {
                case GrabType.Indy: return "Indy Grab";
                case GrabType.Melon: return "Melon Grab";
                case GrabType.Nose: return "Nose Grab";
                case GrabType.Tail: return "Tail Grab";
                default: return "";
            }
        }

        public static string GrindName(GrindType grind)
        {
            switch (grind)
            {
                case GrindType.Boardslide: return "Boardslide";
                case GrindType.Nosegrind: return "Nosegrind";
                case GrindType.FiveO: return "5-0";
                default: return "50-50";
            }
        }

        public static int GrindScore(GrindType grind)
        {
            switch (grind)
            {
                case GrindType.Boardslide: return 150;
                case GrindType.Nosegrind:
                case GrindType.FiveO: return 170;
                default: return 100;
            }
        }
    }

    /// <summary>Everything done between leaving the ground and rolling away. Rails join air tricks into one line.</summary>
    public sealed class TrickCombo
    {
        const float GrabMinTime = 0.15f;
        const float BigAirTime = 1f;
        const float GlideMinTime = 0.8f;

        readonly List<string> names = new List<string>();
        readonly List<FlipType> flips = new List<FlipType>();
        readonly List<GrabType> grabs = new List<GrabType>();
        int score;
        bool inAir, popped, inGrind;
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
            inAir = inGrind = false;
            ResetAir();
            grindTime = 0f;
        }

        public void BeginAir(bool wasPopped)
        {
            CloseGrind();
            CloseAir();
            ResetAir();
            inAir = true;
            popped = wasPopped;
        }

        public void AddFlip(FlipType flip) { if (inAir && flip != FlipType.None) flips.Add(flip); }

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
            CloseAir();
            CloseGrind();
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
        }

        void ResetAir()
        {
            flips.Clear();
            grabs.Clear();
            popped = false;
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
            foreach (FlipType f in flips)
            {
                if (text.Length > 0) text.Append(" to ");
                text.Append(TrickNamer.FlipName(f));
                points += TrickNamer.FlipScore(f);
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
                if (popped) text.Append("Ollie");
                else if (turned > 0) text.Append("Air");
                else if (bigAir) text.Append("Big Air");
            }
            if (text.Length == 0) return;

            if (popped) points += TrickNamer.OllieScore;
            if (bigAir) points += Mathf.RoundToInt((airTime - glideTime * 0.8f) * 60f);
            names.Add(turned > 0 ? turned + " " + text : text.ToString());
            score += Math.Max(points, 0);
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
