using System;
using System.Collections.Generic;
using System.Linq;

namespace GravityDebt.Run
{
    public enum ChallengeEventType { Trick, NearMiss, Booster, Coins, Bail, ComboEnded }

    /// <summary>Something that happened in the district, as challenges see it.</summary>
    public struct ChallengeEvent
    {
        public ChallengeEventType Type;
        public string Name;
        public TrickKind Kind;
        public bool Clean;
        /// <summary>Tricks in the combo, and their points so far.</summary>
        public int Combo, ComboScore;
        /// <summary>Coins picked up.</summary>
        public int Amount;
        /// <summary>Seconds since the district began.</summary>
        public float Time;

        public static ChallengeEvent Landed(string name, TrickKind kind, bool clean, int combo, int comboScore) =>
            new ChallengeEvent
            {
                Type = ChallengeEventType.Trick, Name = name ?? "", Kind = kind, Clean = clean, Combo = combo, ComboScore = comboScore
            };

        public static ChallengeEvent Of(ChallengeEventType type, int combo = 0, int amount = 0) =>
            new ChallengeEvent { Type = type, Name = "", Combo = combo, Amount = amount };
    }

    /// <summary>What one challenge remembers during its district.</summary>
    public sealed class ChallengeMemory
    {
        public readonly HashSet<string> Seen = new HashSet<string>();
        public int Count;
        public float Since = float.NegativeInfinity;
    }

    /// <summary>One entry in the catalog. Advance returns the new progress, which may also fall.</summary>
    public sealed class ChallengeRule
    {
        public string Id { get; }
        /// <summary>Challenges in one district come from different groups.</summary>
        public string Group { get; }
        public int FromDepth { get; }
        internal Func<ChallengeMemory, ChallengeEvent, int> Advance { get; }
        readonly string title;
        readonly Func<int, int> goal;

        internal ChallengeRule(string id, string group, int fromDepth, string title, Func<int, int> goal,
            Func<ChallengeMemory, ChallengeEvent, int> advance)
        { Id = id; Group = group; FromDepth = fromDepth; this.title = title; this.goal = goal; Advance = advance; }

        public int Goal(int depth) => goal(depth);
        public string Title(int depth) => string.Format(title, Goal(depth));
    }

    /// <summary>
    /// Every district challenge. All can be done on a plain skateboard, so a skipped tier-up never makes one impossible.
    /// </summary>
    public static class ChallengeCatalog
    {
        /// <summary>Seconds to follow a near miss or booster with a landed trick.</summary>
        const float FollowUp = 4f;

        public static IReadOnlyList<ChallengeRule> Rules { get; } = Build();

        static ChallengeRule[] Build() => new[]
        {
            New("flip_family", "Flip", 1, "Land {0} different flip tricks", d => d < 5 ? 3 : 4, Different(Flips)),
            New("flip_line", "Flip", 3, "Land {0} different flips in one combo", d => d < 6 ? 2 : 3, InOneCombo(Different(Flips))),
            New("nollies", "Flip", 1, "Land {0} nollie tricks", d => d < 5 ? 2 : 4, Tally(e => e.Name.Contains("Nollie"))),

            New("spins", "Spin", 1, "Land {0} tricks with a spin", d => 2 + d / 2, Tally(e => Has(e, TrickKind.Spin))),
            New("spin_flip", "Spin", 2, "Spin and flip in the same trick, {0}x", d => d < 6 ? 2 : 3,
                Tally(e => AnyPart(e, TrickKind.Spin | TrickKind.Flip))),

            New("grabs", "Grab", 1, "Land {0} grabs", d => d < 5 ? 2 : 4, Tally(e => Has(e, TrickKind.Grab))),
            New("grab_family", "Grab", 2, "Land {0} different grabs", d => d < 6 ? 2 : 3, Different(Grabs)),
            New("spin_grab", "Grab", 3, "Spin and grab in the same trick, {0}x", d => d < 6 ? 1 : 2,
                Tally(e => AnyPart(e, TrickKind.Spin | TrickKind.Grab))),

            New("grinds", "Grind", 1, "Land {0} grinds or slides", d => 2 + d / 3, Tally(e => Has(e, TrickKind.Grind))),
            New("grind_family", "Grind", 2, "Ride rails in {0} different ways", d => d < 6 ? 2 : 3, Different(Rails)),
            New("grind_out", "Grind", 2, "Pop from a grind into another trick, {0}x", d => d < 5 ? 1 : 2,
                Tally(e => Follows(e, TrickKind.Grind, k => (k & (TrickKind.Grind | TrickKind.Manual)) == 0))),
            New("flip_in", "Grind", 4, "Flip onto a rail, {0}x", d => d < 7 ? 1 : 2,
                Tally(e => Follows(e, TrickKind.Flip, k => (k & TrickKind.Grind) != 0))),

            New("manuals", "Manual", 1, "Land {0} manuals", d => d < 5 ? 2 : 3, Tally(e => Has(e, TrickKind.Manual))),
            New("manual_link", "Manual", 2, "Join a manual to another trick, {0}x", d => d < 6 ? 1 : 2,
                Tally(e => Has(e, TrickKind.Manual) && TrickKinds.PartsOf(e.Name) > 1)),

            New("joined", "Line", 1, "Join 2 or more tricks without rolling away, {0}x", d => 1 + d / 3,
                Tally(e => TrickKinds.PartsOf(e.Name) >= 2)),
            New("long_line", "Line", 4, "Join 3 tricks without rolling away, {0}x", d => d < 7 ? 1 : 2,
                Tally(e => TrickKinds.PartsOf(e.Name) >= 3)),

            New("combo_length", "Combo", 1, "Land {0} tricks in one combo", d => 4 + d / 2,
                InOneCombo((m, e) => IsTrick(e) ? e.Combo : m.Count)),
            New("combo_score", "Combo", 2, "Score {0} points in one combo", d => DepthRules.ScoreGoal(d) / 500 * 100,
                (m, e) => m.Count = e.Type == ChallengeEventType.ComboEnded ? 0 : IsTrick(e) ? e.ComboScore : m.Count),
            New("mixed_kinds", "Combo", 3, "Use {0} kinds of trick in one combo: flip, spin, grab, grind, manual", d => d < 6 ? 2 : 3,
                InOneCombo(Different(Kinds))),
            New("no_repeats", "Combo", 1, "Land {0} tricks in a row with no repeats", d => 3 + d / 3, NoRepeats),

            New("clean_streak", "Clean", 1, "Land {0} clean tricks in a row", d => d < 5 ? 3 : 4,
                (m, e) => m.Count = e.Type == ChallengeEventType.Bail || (IsTrick(e) && !e.Clean) ? 0 : IsTrick(e) ? m.Count + 1 : m.Count),
            New("no_bails", "Clean", 1, "Land {0} tricks without bailing", d => 7 + d / 2,
                (m, e) => m.Count = e.Type == ChallengeEventType.Bail ? 0 : IsTrick(e) ? m.Count + 1 : m.Count),

            New("near_misses", "Hazard", 1, "Slip past danger {0} times", d => d < 5 ? 2 : 3,
                (m, e) => m.Count += e.Type == ChallengeEventType.NearMiss ? 1 : 0),
            New("near_combo", "Hazard", 3, "Get a near miss during a combo, {0}x", d => d < 6 ? 1 : 2,
                (m, e) => m.Count += e.Type == ChallengeEventType.NearMiss && e.Combo > 0 ? 1 : 0),
            New("near_trick", "Hazard", 2, "Land a trick within 4 s of a near miss, {0}x", d => d < 5 ? 1 : 2,
                TrickAfter(ChallengeEventType.NearMiss)),
            New("boosters", "Hazard", 1, "Ride through {0} boosters", d => d < 5 ? 2 : 3,
                (m, e) => m.Count += e.Type == ChallengeEventType.Booster ? 1 : 0),
            New("booster_trick", "Hazard", 2, "Land a trick within 4 s of a booster, {0}x", d => d < 5 ? 1 : 2,
                TrickAfter(ChallengeEventType.Booster)),

            New("coins", "Coins", 1, "Pick up {0} coins", d => 6 + d / 2,
                (m, e) => m.Count += e.Type == ChallengeEventType.Coins ? e.Amount : 0),
        };

        static ChallengeRule New(string id, string group, int fromDepth, string title, Func<int, int> goal,
            Func<ChallengeMemory, ChallengeEvent, int> advance) => new ChallengeRule(id, group, fromDepth, title, goal, advance);

        static bool IsTrick(ChallengeEvent e) => e.Type == ChallengeEventType.Trick;
        static bool Has(ChallengeEvent e, TrickKind kind) => (e.Kind & kind) != 0;

        /// <summary>True if a single part of the line was all of these at once.</summary>
        static bool AnyPart(ChallengeEvent e, TrickKind all) =>
            TrickKinds.Split(e.Name).Any(p => (TrickKinds.Of(p) & all) == all);

        /// <summary>True if a part of the first kind is directly followed by one that fits.</summary>
        static bool Follows(ChallengeEvent e, TrickKind first, Predicate<TrickKind> next)
        {
            string[] parts = TrickKinds.Split(e.Name);
            for (int i = 1; i < parts.Length; i++)
                if ((TrickKinds.Of(parts[i - 1]) & first) != 0 && next(TrickKinds.Of(parts[i]))) return true;
            return false;
        }

        static Func<ChallengeMemory, ChallengeEvent, int> Tally(Predicate<ChallengeEvent> counts) =>
            (m, e) => m.Count += IsTrick(e) && counts(e) ? 1 : 0;

        static Func<ChallengeMemory, ChallengeEvent, int> Different(Func<ChallengeEvent, IEnumerable<string>> names) => (m, e) =>
        {
            if (IsTrick(e)) m.Seen.UnionWith(names(e));
            return m.Seen.Count;
        };

        /// <summary>Starts over when the combo ends.</summary>
        static Func<ChallengeMemory, ChallengeEvent, int> InOneCombo(Func<ChallengeMemory, ChallengeEvent, int> rule) => (m, e) =>
        {
            if (e.Type == ChallengeEventType.ComboEnded) { m.Seen.Clear(); return m.Count = 0; }
            return m.Count = rule(m, e);
        };

        static Func<ChallengeMemory, ChallengeEvent, int> TrickAfter(ChallengeEventType first) => (m, e) =>
        {
            if (e.Type == first) m.Since = e.Time;
            else if (IsTrick(e) && e.Time - m.Since <= FollowUp)
            {
                m.Count++;
                m.Since = float.NegativeInfinity;
            }
            return m.Count;
        };

        static int NoRepeats(ChallengeMemory m, ChallengeEvent e)
        {
            if (e.Type == ChallengeEventType.Bail) m.Seen.Clear();
            if (IsTrick(e) && !m.Seen.Add(e.Name))
            {
                m.Seen.Clear();
                m.Seen.Add(e.Name);
            }
            return m.Seen.Count;
        }

        /// <summary>Flip names without spins, grabs or "Late", so that each flip counts once.</summary>
        static IEnumerable<string> Flips(ChallengeEvent e)
        {
            foreach (string part in TrickKinds.Split(e.Name))
            {
                if ((TrickKinds.Of(part) & TrickKind.Flip) == 0) continue;
                string[] words = part.Split(' ');
                int from = words.Length > 1 && int.TryParse(words[0], out _) && !part.StartsWith("360 Flip") ? 1 : 0;
                int to = Array.FindLastIndex(words, w => (TrickKinds.Of(w) & TrickKind.Flip) != 0);
                yield return string.Join(" ", words.Skip(from).Take(to - from + 1).Where(w => w != "Late" && w != "Nollie"));
            }
        }

        /// <summary>The word before each "Grab".</summary>
        static IEnumerable<string> Grabs(ChallengeEvent e)
        {
            string[] words = e.Name.Split(' ');
            for (int i = 1; i < words.Length; i++)
                if (words[i] == "Grab") yield return words[i - 1];
        }

        static IEnumerable<string> Rails(ChallengeEvent e) =>
            TrickKinds.Split(e.Name).Where(p => (TrickKinds.Of(p) & TrickKind.Grind) != 0);

        static IEnumerable<string> Kinds(ChallengeEvent e)
        {
            foreach (TrickKind kind in Enum.GetValues(typeof(TrickKind)))
                if (kind != TrickKind.None && Has(e, kind)) yield return kind.ToString();
        }
    }
}
