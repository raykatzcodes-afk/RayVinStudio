using System;
using System.Collections.Generic;
using GravityDebt.Core;
using UnityEngine;

namespace GravityDebt.Run
{
    /// <summary>
    /// The rules of a run, free of MonoBehaviours. Every call returns whether it did anything; calls that make no
    /// sense in the current phase change nothing.
    /// </summary>
    public sealed class RunLogic
    {
        /// <summary>One crash can be reported twice (a slam, then falling out of the level). It costs one health.</summary>
        public const float BailGrace = 1f;
        /// <summary>Health regained on entering each district after the first.</summary>
        public const int HealPerDistrict = 1;
        /// <summary>A landing at least this clean counts as clean for upgrades.</summary>
        public const float CleanLanding = 0.85f;
        /// <summary>"Early" and "low time" upgrades work in the first and last this many seconds.</summary>
        public const float EdgeSeconds = 30f;
        /// <summary>Most seconds upgrades can add per district, so that nobody skates in circles for ever.</summary>
        public const float MaxEarnedSeconds = 60f;
        /// <summary>Points for destroying an enemy, times the multiplier.</summary>
        public const int EnemyPoints = 250;
        const int NearMissPoints = 60;

        readonly HashSet<string> variety = new HashSet<string>();
        ChallengeBoard challenges;
        List<Upgrade> offered = new List<Upgrade>();
        float bailGraceLeft, districtTime, earnedSeconds, coinFraction;
        int bails;
        bool boosted, secondWindUsed, keeperUsed, spareLifeUsed, overdraftUsed;

        public RunState State { get; } = new RunState();
        public ComboTracker Combo { get; }
        /// <summary>Bests and recap, always up to date.</summary>
        public RunLog Log { get; private set; } = new RunLog(null);

        /// <summary>A short line for the player when an upgrade does something they might miss.</summary>
        public event Action<string> Notice;

        public RunLogic() { Combo = new ComboTracker(State.Perks); }

        public static bool IsEarnedTime(Perk perk) => perk == Perk.NearMissSeconds || perk == Perk.EnemySeconds
            || perk == Perk.GrindSeconds || perk == Perk.CleanSeconds || perk == Perk.CoinSeconds;

        /// <summary>Starts from the menu or from a finished run. Perks are the shop's permanent rule changes; records are
        /// the bests from before this run, and are not modified.</summary>
        public bool StartRun(int seed, BoardStats startingStats, PerkSet startingPerks = null, PlayerRecords records = null)
        {
            if (startingStats == null) throw new ArgumentNullException(nameof(startingStats));
            if (State.Phase == RunPhase.Riding || State.Phase == RunPhase.ChoosingUpgrade) return false;

            Log = new RunLog(records);
            State.Seed = seed;
            State.TotalScore = 0;
            State.Coins = 0;
            State.CleanDistrictBonus = 0f;
            State.OwnedStacks.Clear();
            State.CompletedSets.Clear();
            State.Perks.CopyFrom(startingPerks);
            State.Stats = startingStats.Copy();
            coinFraction = 0f;
            overdraftUsed = false;

            int starter = State.Perks.Int(Perk.StartingUpgrade);
            if (starter > 0)
            {
                var gift = OfferRoller.RollStarter(seed, starter > 1 ? Rarity.Rare : Rarity.Common, State.Stats);
                if (gift != null) Take(gift);
            }
            State.Health = MaxHealth;
            EnterDistrict(1);
            return true;
        }

        public bool Tick(float deltaTime)
        {
            if (State.Phase != RunPhase.Riding || !(deltaTime > 0f)) return false;

            districtTime += deltaTime;
            bailGraceLeft = Mathf.Max(0f, bailGraceLeft - deltaTime);
            int tricks = Combo.Tricks;
            Combo.Tick(deltaTime);
            if (Combo.Tricks == 0 && tricks > 0)
            {
                PayCombo(tricks);
                EndLine();
            }

            LoseTime(deltaTime);
            return true;
        }

        public bool LandTrick(TrickResult trick)
        {
            if (State.Phase != RunPhase.Riding) return false;
            var perks = State.Perks;
            var kind = TrickKinds.Of(trick.Name);
            bool clean = trick.Cleanliness >= CleanLanding;
            bool grind = (kind & TrickKind.Grind) != 0;

            // Raise the multiplier first, so that the trick that earned it also gets it.
            if (grind) Combo.AddBonus(perks[Perk.GrindMultiplier]);
            if (clean) Combo.AddBonus(perks[Perk.CleanMultiplier]);

            float percent = 0f;
            if ((kind & TrickKind.Spin) != 0) percent += perks[Perk.SpinPercent];
            if ((kind & TrickKind.Grab) != 0) percent += perks[Perk.GrabPercent];
            if ((kind & TrickKind.Flip) != 0) percent += perks[Perk.FlipPercent];
            if ((kind & TrickKind.Manual) != 0) percent += perks[Perk.ManualPercent];
            if (grind) percent += perks[Perk.GrindPercent];
            if (clean) percent += perks[Perk.CleanPercent];
            percent += (TrickKinds.PartsOf(trick.Name) - 1) * perks[Perk.LinePercent];
            if (districtTime <= EdgeSeconds) percent += perks[Perk.EarlyPercent];
            if (State.TimeLeft < EdgeSeconds) percent += perks[Perk.LowTimePercent];
            if (State.Health == 1) percent += perks[Perk.LastHealthPercent];
            if (Combo.Tricks == 0) percent += perks[Perk.FirstTrickPercent];
            if ((Combo.Tricks + 1) % 5 == 0 && perks[Perk.FifthTrickPercent] > 0f)
            {
                percent += perks[Perk.FifthTrickPercent];
                Notice?.Invoke("Fifth Beat!");
            }
            if (boosted) percent += perks[Perk.BoosterNextTrickPercent];
            boosted = false;

            int points = Combo.Land(trick, ScoreMultiplier * (1f + percent / 100f));
            Log.AddTrick(new TrickEntry
            {
                Name = trick.Name ?? "", Shown = trick.Shown == trick.Name ? "" : trick.Shown ?? "", BaseScore = Mathf.Max(0, trick.BaseScore), FinalScore = points,
                Multiplier = Combo.Multiplier, Cleanliness = float.IsNaN(trick.Cleanliness) ? 0f : Mathf.Clamp01(trick.Cleanliness)
            });
            AddPoints(points);
            int line = Log.LineScore, tricks = Combo.Tricks;

            if (grind)
            {
                Combo.AddSteps(perks.Int(Perk.GrindExtraSteps));
                GainCoins(perks.Int(Perk.GrindCoins));
                GainTime(perks[Perk.GrindSeconds]);
            }
            if (clean) GainTime(perks[Perk.CleanSeconds]);
            if (Combo.Tricks % 10 == 0) Heal(perks.Int(Perk.TenthTrickHealth));
            CountVariety(trick.Name ?? "");
            if (State.Score >= State.ScoreGoal) GainCoins(perks.Int(Perk.AfterGoalCoins));
            Tell(ChallengeEvent.Landed(trick.Name, kind, clean, tricks, line));
            return true;
        }

        /// <summary>Distance as in GameEvents.NearMiss: 0 a graze, 1 only just near. A closer one pays up to double.</summary>
        public bool NearMiss(float distance)
        {
            if (State.Phase != RunPhase.Riding) return false;
            var perks = State.Perks;
            Combo.Extend(1f);
            Combo.AddBonus(perks[Perk.NearMissMultiplier]);
            float close = float.IsNaN(distance) ? 0f : 1f - Mathf.Clamp01(distance);
            ScoreBonus(NearMissPoints * (1f + close) * (1f + perks[Perk.NearMissPercent] / 100f));
            GainCoins(perks.Int(Perk.NearMissCoins));
            GainTime(perks[Perk.NearMissSeconds]);
            Tell(ChallengeEvent.Of(ChallengeEventType.NearMiss, Combo.Tricks));
            return true;
        }

        public bool DestroyEnemy()
        {
            if (State.Phase != RunPhase.Riding) return false;
            Combo.Extend(2f);
            ScoreBonus(EnemyPoints);
            GainCoins(State.Perks.Int(Perk.EnemyCoins));
            GainTime(State.Perks[Perk.EnemySeconds]);
            return true;
        }

        public bool UseBooster()
        {
            if (State.Phase != RunPhase.Riding) return false;
            boosted = true;
            Combo.Extend(State.Perks[Perk.BoosterComboSeconds]);
            AddPoints(State.Perks.Int(Perk.BoosterPoints));
            GainCoins(State.Perks.Int(Perk.BoosterCoins));
            Tell(ChallengeEvent.Of(ChallengeEventType.Booster, Combo.Tricks));
            return true;
        }

        public bool Bail()
        {
            if (State.Phase != RunPhase.Riding || bailGraceLeft > 0f) return false;
            bailGraceLeft = BailGrace;
            bails++;
            boosted = false;
            variety.Clear();
            GainCoins(State.Perks.Int(Perk.BailCoins));

            if (State.Stats.Has(Ability.ComboKeeper) && !keeperUsed)
            {
                keeperUsed = true;
                if (Combo.Chain > 0) Notice?.Invoke("Combo kept!");
            }
            else
            {
                Combo.Drop();
                EndLine();
            }
            Tell(ChallengeEvent.Of(ChallengeEventType.Bail));

            if (State.Stats.Has(Ability.SecondWind) && !secondWindUsed)
            {
                secondWindUsed = true;
                Notice?.Invoke("Second Wind!");
            }
            else LoseHealth();

            if (State.Phase == RunPhase.Riding) LoseTime(State.Perks[Perk.BailSeconds]);
            return true;
        }

        public bool CollectCoins(int amount)
        {
            if (State.Phase != RunPhase.Riding || amount <= 0) return false;
            GainCoins(amount);
            AddPoints((int)Math.Min(int.MaxValue, (long)amount * State.Perks.Int(Perk.CoinPoints)));
            GainTime(amount * State.Perks[Perk.CoinSeconds]);
            Tell(ChallengeEvent.Of(ChallengeEventType.Coins, 0, amount));
            return true;
        }

        /// <summary>Does nothing until the score goal is met.</summary>
        public bool ReachExit()
        {
            if (State.Phase != RunPhase.Riding || State.Score < State.ScoreGoal) return false;

            PayCombo(Combo.Tricks);
            GainCoins(State.Perks.Int(Perk.ExitCoins));
            float secondsPerCoin = State.Perks[Perk.SecondsPerCoinLeft];
            if (secondsPerCoin > 0f) GainCoins(Mathf.FloorToInt(State.TimeLeft / secondsPerCoin));
            if (bails == 0) State.CleanDistrictBonus += State.Perks[Perk.CleanDistrictPercent];

            if (State.Depth >= DepthRules.DepthCount)
            {
                Finish(RunPhase.Victory);
                return true;
            }

            Combo.Reset();
            Log.EndLine();
            offered = OfferRoller.Roll(State.Seed, State.Depth, State.Stats, State.Owned, State.Perks.Int(Perk.OfferLuck));
            State.Offers = offered.ConvertAll(u =>
                u.ToOffer(u.Family.HasValue ? UpgradeCatalog.FamilyCount(u.Family.Value, State.Owned) : 0)).AsReadOnly();
            State.Phase = RunPhase.ChoosingUpgrade;
            return true;
        }

        public bool ChooseUpgrade(int index)
        {
            if (State.Phase != RunPhase.ChoosingUpgrade || index < 0 || index >= offered.Count) return false;

            int oldMax = MaxHealth;
            Take(offered[index]);
            int gained = Mathf.Max(0, MaxHealth - oldMax);
            State.Health = Mathf.Clamp(State.Health + gained + HealPerDistrict + State.Perks.Int(Perk.ExtraHealing), 1, MaxHealth);

            EnterDistrict(State.Depth + 1);
            return true;
        }

        /// <summary>Also abandons a run in progress. Coins stay readable until the next run starts.</summary>
        public bool ReturnToMenu()
        {
            if (State.Phase == RunPhase.Menu) return false;
            Finish(RunPhase.Menu);
            return true;
        }

        int MaxHealth => Mathf.Max(1, Mathf.RoundToInt(State.Stats[StatId.MaxHealth]));
        float ScoreMultiplier => State.Stats[StatId.ScoreMultiplier] * (1f + State.CleanDistrictBonus / 100f);

        /// <summary>Adds an upgrade to the build, and its family's set bonus if this was the third.</summary>
        void Take(Upgrade upgrade)
        {
            State.OwnedStacks.TryGetValue(upgrade.Id, out int stacks);
            State.OwnedStacks[upgrade.Id] = stacks + 1;
            Apply(upgrade);

            if (!upgrade.Family.HasValue) return;
            var family = upgrade.Family.Value;
            if (State.CompletedSets.Contains(family)) return;
            if (UpgradeCatalog.FamilyCount(family, State.Owned) < Upgrade.SetSize) return;
            State.CompletedSets.Add(family);
            Apply(UpgradeCatalog.SetBonus(family));
            Notice?.Invoke(family + " set complete!");
        }

        void Apply(Upgrade upgrade)
        {
            State.Stats = upgrade.ApplyTo(State.Stats);
            foreach (var perk in upgrade.Perks) State.Perks.Add(perk);
        }

        void EnterDistrict(int depth)
        {
            var perks = State.Perks;
            offered.Clear();
            State.ClearOffers();
            Combo.Reset();
            variety.Clear();
            bailGraceLeft = districtTime = earnedSeconds = 0f;
            bails = 0;
            boosted = secondWindUsed = keeperUsed = spareLifeUsed = false;
            State.Depth = depth;
            State.Score = 0;
            float goal = DepthRules.ScoreGoal(depth) * (1f + perks[Perk.GoalRaisePercent] / 100f)
                * (1f - perks[Perk.GoalCutPercent] / 100f);
            State.ScoreGoal = Mathf.RoundToInt(goal / 50f) * 50;
            State.TimeLeft = DepthRules.TimeLimit(depth) * (1f - perks[Perk.ClockCutPercent] / 100f) + perks[Perk.ClockSeconds];
            challenges = new ChallengeBoard(State.Seed, depth);
            State.Challenges = challenges.Challenges;
            Log.EndLine();
            Log.ReachDistrict(depth);
            State.Phase = RunPhase.Riding;
        }

        void EndLine()
        {
            Log.EndLine();
            Tell(ChallengeEvent.Of(ChallengeEventType.ComboEnded));
        }

        /// <summary>Moves the challenges on and pays the ones this completed, once each.</summary>
        void Tell(ChallengeEvent what)
        {
            if (State.Phase != RunPhase.Riding) return;
            what.Time = districtTime;
            foreach (var done in challenges.Update(what))
            {
                GainCoins(done.Coins);
                AddPoints(done.Points);
                Notice?.Invoke("Challenge done: " + done.Challenge.Title + " (" + done.Challenge.Reward + ")");
            }
        }

        void LoseHealth()
        {
            State.Health--;
            if (State.Health > 0) return;

            int price = State.Perks.Int(Perk.SpareLifeCost);
            if (price > 0 && !spareLifeUsed && State.Coins >= price)
            {
                spareLifeUsed = true;
                State.Coins -= price;
                State.Health = 1;
                Notice?.Invoke("Life on Credit: -" + price + " coins");
                return;
            }
            State.Health = 0;
            Finish(RunPhase.GameOver);
        }

        void Heal(int amount)
        {
            if (amount <= 0 || State.Health >= MaxHealth) return;
            State.Health = Mathf.Min(State.Health + amount, MaxHealth);
            Notice?.Invoke("+" + amount + " health");
        }

        void LoseTime(float seconds)
        {
            State.TimeLeft = Mathf.Max(0f, State.TimeLeft - Mathf.Max(0f, seconds));
            if (State.TimeLeft > 0f) return;

            if (State.Perks[Perk.OverdraftSeconds] > 0f && !overdraftUsed)
            {
                overdraftUsed = true;
                State.TimeLeft = State.Perks[Perk.OverdraftSeconds];
                Notice?.Invoke("Overdraft: +" + State.Perks.Int(Perk.OverdraftSeconds) + " s");
                return;
            }
            Finish(RunPhase.GameOver);
        }

        void GainTime(float seconds)
        {
            seconds = Mathf.Min(seconds, MaxEarnedSeconds - earnedSeconds);
            if (!(seconds > 0f)) return;
            earnedSeconds += seconds;
            State.TimeLeft += seconds;
        }

        /// <summary>Fractions of a coin from percentage bonuses are carried over rather than lost.</summary>
        void GainCoins(int amount)
        {
            if (amount <= 0) return;
            double exact = amount * (1.0 + State.Perks[Perk.CoinPercent] / 100.0) + coinFraction;
            int whole = (int)Math.Min(int.MaxValue, Math.Floor(exact + 0.0001));
            coinFraction = Mathf.Clamp01((float)(exact - whole));
            State.Coins = AddClamped(State.Coins, whole);
        }

        void PayCombo(int tricks)
        {
            int perTrick = State.Perks.Int(Perk.ComboCoins);
            if (tricks < 3 || perTrick <= 0) return;
            GainCoins(tricks * perTrick);
            Notice?.Invoke("Payday: " + tricks + " tricks");
        }

        void CountVariety(string name)
        {
            int prize = State.Perks.Int(Perk.VarietyCoins);
            if (prize <= 0) return;
            if (!variety.Add(name))
            {
                variety.Clear();
                variety.Add(name);
            }
            if (variety.Count < 3) return;
            variety.Clear();
            GainCoins(prize);
            Notice?.Invoke("Mixed Bag!");
        }

        void ScoreBonus(float basePoints) => AddPoints(Mathf.RoundToInt(basePoints * Combo.Multiplier * ScoreMultiplier));

        void AddPoints(int points)
        {
            if (points <= 0) return;
            State.Score = AddClamped(State.Score, points);
            State.TotalScore = AddClamped(State.TotalScore, points);
            Log.SetRunScore(State.TotalScore);
        }

        void Finish(RunPhase phase)
        {
            offered.Clear();
            State.ClearOffers();
            Combo.Reset();
            Log.EndLine();
            State.Phase = phase;
        }

        static int AddClamped(int a, int b) => (int)Math.Min(int.MaxValue, (long)a + b);
    }
}
