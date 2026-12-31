using System;
using System.Collections.Generic;
using System.Globalization;
using GravityDebt.Core;

namespace GravityDebt.Run
{
    /// <summary>The challenges of one district: which ones, how far along, and what they pay.</summary>
    public sealed class ChallengeBoard
    {
        public sealed class Entry
        {
            public ChallengeRule Rule { get; internal set; }
            public Challenge Challenge { get; internal set; }
            /// <summary>One of these is 0.</summary>
            public int Coins { get; internal set; }
            public int Points { get; internal set; }
            internal readonly ChallengeMemory Memory = new ChallengeMemory();
        }

        static readonly Entry[] None = Array.Empty<Entry>();

        readonly List<Entry> entries = new List<Entry>();
        readonly List<Challenge> challenges = new List<Challenge>();

        public IReadOnlyList<Entry> Entries => entries;
        /// <summary>The same objects for the whole district, updated in place.</summary>
        public IReadOnlyList<Challenge> Challenges => challenges;

        public ChallengeBoard(int seed, int depth)
        {
            var random = new SeededRandom(seed, 1000 + depth);
            foreach (var rule in Pick(seed, depth))
            {
                bool coins = random.Next(3) > 0;
                var entry = new Entry
                {
                    Rule = rule,
                    Coins = coins ? 8 + 2 * depth : 0,
                    Points = coins ? 0 : DepthRules.ScoreGoal(depth) / 500 * 50
                };
                entry.Challenge = new Challenge
                {
                    Id = rule.Id, Title = rule.Title(depth), Goal = rule.Goal(depth),
                    Reward = coins ? "+" + entry.Coins + " coins"
                        : "+" + entry.Points.ToString(CultureInfo.InvariantCulture) + " points"
                };
                entries.Add(entry);
                challenges.Add(entry.Challenge);
            }
        }

        public static int CountAt(int depth) => depth <= 2 ? 2 : 3;

        /// <summary>
        /// Depends on seed and depth only. Deals the shuffled catalog out over the run, so nothing repeats within one.
        /// </summary>
        static List<ChallengeRule> Pick(int seed, int depth)
        {
            var random = new SeededRandom(seed, 999);
            var deck = new List<ChallengeRule>(ChallengeCatalog.Rules);
            for (int i = deck.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (deck[i], deck[j]) = (deck[j], deck[i]);
            }

            var hand = new List<ChallengeRule>();
            for (int d = 1; d <= depth; d++)
            {
                hand.Clear();
                while (hand.Count < CountAt(d))
                {
                    var next = deck.Find(r => r.FromDepth <= d && !hand.Exists(h => h.Group == r.Group));
                    if (next == null) break;
                    hand.Add(next);
                    deck.Remove(next);
                }
            }
            return hand;
        }

        /// <summary>Returns the challenges this event completed. Finished ones stay finished.</summary>
        public IReadOnlyList<Entry> Update(ChallengeEvent what)
        {
            List<Entry> completed = null;
            foreach (var entry in entries)
            {
                var challenge = entry.Challenge;
                if (challenge.Done) continue;
                challenge.Progress = Math.Max(0, Math.Min(challenge.Goal, entry.Rule.Advance(entry.Memory, what)));
                if (challenge.Done) (completed ??= new List<Entry>()).Add(entry);
            }
            return completed ?? (IReadOnlyList<Entry>)None;
        }
    }
}
