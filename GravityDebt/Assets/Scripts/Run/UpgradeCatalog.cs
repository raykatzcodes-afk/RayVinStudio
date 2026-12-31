using System.Collections.Generic;
using GravityDebt.Core;

namespace GravityDebt.Run
{
    /// <summary>Every upgrade in the game. Ids are stable; titles and numbers may be tuned freely.</summary>
    public static class UpgradeCatalog
    {
        const BoardTier Rocket = BoardTier.Rocketboard, Hover = BoardTier.Hoverboard, Glide = BoardTier.Glider;

        /// <summary>Ordinary upgrades, without tier-ups and set bonuses.</summary>
        public static IReadOnlyList<Upgrade> Upgrades { get; } = BuildUpgrades();

        /// <summary>In order: Rocketboard, Hoverboard, Glider.</summary>
        public static IReadOnlyList<Upgrade> TierUps { get; } = BuildTierUps();

        static readonly Upgrade[] setBonuses = BuildSetBonuses();
        static readonly Dictionary<string, Upgrade> byId = Index();

        public static Upgrade SetBonus(Family family) => setBonuses[(int)family];

        /// <summary>An ordinary upgrade or tier-up, or null.</summary>
        public static Upgrade Find(string id) => id != null && byId.TryGetValue(id, out var upgrade) ? upgrade : null;

        /// <summary>The upgrade to the very next tier, or null for a Glider.</summary>
        public static Upgrade NextTierUp(BoardTier current)
        {
            int index = (int)current;
            return index >= 0 && index < TierUps.Count ? TierUps[index] : null;
        }

        /// <summary>Picks taken from a family, counting every stack.</summary>
        public static int FamilyCount(Family family, IReadOnlyDictionary<string, int> owned)
        {
            int count = 0;
            foreach (var pair in owned)
                if (Find(pair.Key)?.Family == family) count += pair.Value;
            return count;
        }

        /// <summary>True if the upgrade is allowed now and would do something for this rider.</summary>
        public static bool IsAvailable(Upgrade upgrade, int clearedDepth, BoardStats stats,
            IReadOnlyDictionary<string, int> owned)
        {
            if (upgrade.IsTierUp) return (int)upgrade.GrantsTier.Value == (int)stats.Tier + 1;
            if (stats.Tier < upgrade.MinTier || clearedDepth > upgrade.LastDepth) return false;
            if (owned.TryGetValue(upgrade.Id, out int stacks) && stacks >= upgrade.MaxStacks) return false;
            if (!stats.Has(upgrade.Needs)) return false;
            if ((stats.Abilities & upgrade.Grants) != 0) return false;

            // The selling point must still have room to grow, and health cannot be spent twice.
            if (upgrade.Changes.Count > 0)
            {
                var headline = upgrade.Changes[0];
                var after = stats.Copy();
                headline.ApplyTo(after);
                if (after[headline.Stat] == stats[headline.Stat]) return false;
            }
            foreach (var change in upgrade.Changes)
                if (change.Stat == StatId.MaxHealth && stats[StatId.MaxHealth] + change.Value < 1f) return false;
            return true;
        }

        static Dictionary<string, Upgrade> Index()
        {
            var index = new Dictionary<string, Upgrade>();
            foreach (var upgrade in Upgrades) index.Add(upgrade.Id, upgrade);
            foreach (var upgrade in TierUps) index.Add(upgrade.Id, upgrade);
            return index;
        }

        // Small helpers so that each entry below reads as one line of rules.
        static Upgrade Common(string id, string title, Family family, string text) =>
            new Upgrade(id, title, family, Rarity.Common, text).Stacks(2);
        static Upgrade Rare(string id, string title, Family family, string text) =>
            new Upgrade(id, title, family, Rarity.Rare, text);
        static Upgrade Epic(string id, string title, Family family, string text) =>
            new Upgrade(id, title, family, Rarity.Epic, text);
        static Upgrade Legendary(string id, string title, Family family, string text) =>
            new Upgrade(id, title, family, Rarity.Legendary, text);
        static Upgrade TierUp(string id, string title, BoardTier tier, string text)
        {
            var upgrade = new Upgrade(id, title, null, Rarity.Legendary, text).From(tier - 1);
            upgrade.GrantsTier = tier;
            return upgrade;
        }

        static Upgrade Stacks(this Upgrade u, int count) { u.MaxStacks = count; return u; }
        static Upgrade From(this Upgrade u, BoardTier tier) { u.MinTier = tier; return u; }
        static Upgrade Until(this Upgrade u, int depth) { u.LastDepth = depth; return u; }
        static Upgrade Gives(this Upgrade u, Ability ability) { u.Grants |= ability; return u; }
        static Upgrade After(this Upgrade u, Ability ability) { u.Needs |= ability; return u; }
        static Upgrade Add(this Upgrade u, StatId stat, float value)
        { u.changes.Add(new StatChange(stat, StatOp.Add, value)); return u; }
        static Upgrade Mul(this Upgrade u, StatId stat, float value)
        { u.changes.Add(new StatChange(stat, StatOp.Multiply, value)); return u; }
        static Upgrade With(this Upgrade u, Perk perk, float value)
        { u.perks.Add(new PerkChange(perk, value)); return u; }

        static Upgrade[] BuildTierUps() => new[]
        {
            TierUp("tier_rocketboard", "Rocketboard", Rocket, "Bolts on a thruster you can fire with the boost button, with {0}")
                .Mul(StatId.TopSpeed, 1.2f),
            TierUp("tier_hoverboard", "Hoverboard", Hover, "Swaps the wheels for a hover field that floats over rough ground, with {0} and {1}")
                .Mul(StatId.PopSpeed, 1.2f).Mul(StatId.GrindFriction, 0.7f),
            TierUp("tier_glider", "Glider", Glide, "Unfolds wings so you can hold glide in the air, with {0}")
                .Mul(StatId.AirControl, 1.4f),
        };

        /// <summary>One per family, in enum order.</summary>
        static Upgrade[] BuildSetBonuses() => new[]
        {
            Epic("set_speed", "Speed Set", Family.Speed, "{0}, and the trick after a booster scores {1}% more")
                .Mul(StatId.TopSpeed, 1.2f).With(Perk.BoosterNextTrickPercent, 100f),
            Epic("set_air", "Air Set", Family.Air, "{0}, and spins and flips score {1}% more")
                .Mul(StatId.PopSpeed, 1.2f).With(Perk.SpinPercent, 50f).With(Perk.FlipPercent, 50f),
            Epic("set_grind", "Grind Set", Family.Grind, "Each grind adds +{0} to the multiplier and scores {1}% more")
                .With(Perk.GrindMultiplier, 0.5f).With(Perk.GrindPercent, 50f),
            Epic("set_combo", "Combo Set", Family.Combo, "Combos last {0} s longer and climb {1} higher")
                .With(Perk.ComboSeconds, 2f).With(Perk.ComboCap, 3f),
            Epic("set_risk", "Risk Set", Family.Risk, "{0}, and coins are worth {1}% more")
                .Mul(StatId.ScoreMultiplier, 1.4f).With(Perk.CoinPercent, 50f),
            Epic("set_tech", "Tech Set", Family.Tech, "{0}, and districts heal {1} more")
                .Add(StatId.MaxHealth, 1f).With(Perk.ExtraHealing, 1f),
        };

        static Upgrade[] BuildUpgrades() => new[]
        {
            // Speed: boosters, near misses and never slowing down.
            Common("quiet_bearings", "Quiet Bearings", Family.Speed, "{0}, and each booster adds {1} s to a running combo")
                .Mul(StatId.TopSpeed, 1.2f).With(Perk.BoosterComboSeconds, 2f),
            Common("waxed_soles", "Waxed Soles", Family.Speed, "{0}, and near misses score {1}% more")
                .Mul(StatId.PushAcceleration, 1.3f).With(Perk.NearMissPercent, 100f),
            Common("early_riser", "Early Riser", Family.Speed, "{0}, and tricks score {1}% more in a district's first 30 s")
                .Mul(StatId.TurnRate, 1.25f).With(Perk.EarlyPercent, 40f),
            Rare("downhill_debt", "Downhill Debt", Family.Speed, "{0} but {1}, and each near miss adds +{2} to the multiplier")
                .Mul(StatId.TopSpeed, 1.3f).Mul(StatId.TurnRate, 0.85f).With(Perk.NearMissMultiplier, 0.25f),
            Rare("slipstream", "Slipstream", Family.Speed, "Each near miss adds {0} s to the clock")
                .With(Perk.NearMissSeconds, 3f),
            Rare("ring_runner", "Ring Runner", Family.Speed, "The next trick after a booster scores {0}% more")
                .With(Perk.BoosterNextTrickPercent, 100f),
            Rare("toll_road", "Toll Road", Family.Speed, "Every booster pays {0} coins and {1} points")
                .With(Perk.BoosterCoins, 3f).With(Perk.BoosterPoints, 200f),
            Rare("rich_mixture", "Rich Mixture", Family.Speed, "{0}, and each booster adds {1} s to a running combo")
                .From(Rocket).Mul(StatId.BoostThrust, 1.4f).With(Perk.BoosterComboSeconds, 3f),
            Epic("close_shave", "Close Shave", Family.Speed, "Each near miss adds +{0} to the multiplier and pays {1} coins")
                .With(Perk.NearMissMultiplier, 0.5f).With(Perk.NearMissCoins, 2f),
            Epic("runaway_wheels", "Runaway Wheels", Family.Speed, "{0} and {1}, but every bail also costs {2} s")
                .Mul(StatId.TopSpeed, 1.4f).Mul(StatId.PushAcceleration, 1.3f).With(Perk.BailSeconds, 8f),
            Epic("sky_lunge", "Sky Lunge", Family.Speed, "Press boost in the air to dash, and enemies cannot touch you while you do")
                .From(Rocket).Gives(Ability.AirDash),
            Legendary("bottled_comet", "Bottled Comet", Family.Speed, "{0} and {1}, and the trick after a booster scores {2}% more")
                .From(Rocket).Mul(StatId.BoostThrust, 1.4f).Mul(StatId.BoostCapacity, 1.6f)
                .With(Perk.BoosterNextTrickPercent, 150f),

            // Air: height, spins, grabs, and landing on things.
            Common("springy_tail", "Springy Tail", Family.Air, "{0}, and flips score {1}% more")
                .Mul(StatId.PopSpeed, 1.2f).With(Perk.FlipPercent, 20f),
            Common("coat_flaps", "Coat Flaps", Family.Air, "{0}, and grabs score {1}% more")
                .Mul(StatId.AirControl, 1.4f).With(Perk.GrabPercent, 50f),
            Common("dizzy_practice", "Dizzy Practice", Family.Air, "{0}, and spins score {1}% more")
                .Mul(StatId.SpinSpeed, 1.3f).With(Perk.SpinPercent, 30f),
            Rare("gyro_core", "Gyro Core", Family.Air, "{0}, and spins score {1}% more")
                .Mul(StatId.SpinSpeed, 1.4f).With(Perk.SpinPercent, 80f),
            Rare("bounty_slip", "Bounty Slip", Family.Air, "Each enemy you destroy adds {0} s to the clock and pays {1} coins")
                .After(Ability.Ricochet).With(Perk.EnemySeconds, 6f).With(Perk.EnemyCoins, 6f),
            Rare("tall_field", "Tall Field", Family.Air, "{0} and {1}, and each clean landing adds +{2} to the multiplier")
                .From(Hover).Mul(StatId.HoverHeight, 1.35f).Mul(StatId.PopSpeed, 1.2f).With(Perk.CleanMultiplier, 0.15f),
            Rare("silk_panels", "Silk Panels", Family.Air, "{0} and {1}, and grabs score {2}% more")
                .From(Glide).Mul(StatId.AirControl, 1.4f).Mul(StatId.GlideLift, 1.15f).With(Perk.GrabPercent, 60f),
            Epic("parachute_pants", "Parachute Pants", Family.Air, "Holding a grab slows your fall, and grabs score {0}% more")
                .Gives(Ability.SlowFall).With(Perk.GrabPercent, 50f),
            Epic("wall_lease", "Wall Lease", Family.Air, "Ride into a wall in the air to stick to it for a moment")
                .Gives(Ability.WallRide),
            Epic("falling_piano", "Falling Piano", Family.Air, "A clean landing from height stuns every enemy nearby")
                .Gives(Ability.SlamWave),
            Epic("ricochet", "Bank Shot", Family.Air, "Landing on an enemy destroys it and bounces you back up")
                .Gives(Ability.Ricochet),
            Legendary("second_step", "Second Step", Family.Air, "Pop a second time while in the air")
                .Gives(Ability.DoublePop),
            Legendary("borrowed_sky", "Borrowed Sky", Family.Air, "{0}, and spins score {1}% more and grabs {2}% more")
                .From(Glide).Mul(StatId.TopSpeed, 1.3f).With(Perk.SpinPercent, 100f).With(Perk.GrabPercent, 100f),

            // Grind: rails, manuals and long joined-up lines.
            Common("candle_stub", "Candle Stub", Family.Grind, "{0}, and grinds score {1}% more")
                .Mul(StatId.GrindFriction, 0.6f).With(Perk.GrindPercent, 40f),
            Common("steel_toes", "Steel Toes", Family.Grind, "{0}, and manuals score {1}% more")
                .Mul(StatId.BailTolerance, 1.2f).With(Perk.ManualPercent, 60f),
            Common("tight_carve", "Tight Carve", Family.Grind, "{0} and {1}, and each grind pays {2} coin")
                .Mul(StatId.TurnRate, 1.2f).Mul(StatId.Grip, 1.2f).With(Perk.GrindCoins, 1f),
            Rare("rail_whisperer", "Rail Whisperer", Family.Grind, "{0}, and each grind adds +{1} to the multiplier")
                .Mul(StatId.GrindFriction, 0.7f).With(Perk.GrindMultiplier, 0.25f),
            Rare("copper_thief", "Copper Thief", Family.Grind, "Every grind pays {0} coins")
                .With(Perk.GrindCoins, 3f),
            Rare("clockwork_rails", "Clockwork Rails", Family.Grind, "Every grind adds {0} s to the clock")
                .With(Perk.GrindSeconds, 3f),
            Epic("grind_rush", "Live Rail", Family.Grind, "Grinding builds speed, and refills boost once you have a thruster")
                .Gives(Ability.GrindRush),
            Epic("frictionless_lease", "Frictionless Lease", Family.Grind, "{0}, and grinds score {1}% more")
                .Mul(StatId.GrindFriction, 0.2f).With(Perk.GrindPercent, 80f),
            Epic("line_worker", "Line Worker", Family.Grind, "Tricks joined in one line score {0}% more for each part after the first")
                .With(Perk.LinePercent, 40f),
            Legendary("iron_handshake", "Iron Handshake", Family.Grind, "Every grind counts as {0} extra tricks for the multiplier")
                .With(Perk.GrindExtraSteps, 2f),

            // Combo: rhythm, variety and big multipliers.
            Common("long_memory", "Long Memory", Family.Combo, "{0}, and combos last {1} s longer")
                .Mul(StatId.PushAcceleration, 1.2f).With(Perk.ComboSeconds, 1.5f),
            Common("loud_shirt", "Loud Shirt", Family.Combo, "{0}, and the first trick of a combo scores {1}% more")
                .Mul(StatId.ScoreMultiplier, 1.2f).With(Perk.FirstTrickPercent, 50f),
            Rare("warm_start", "Warm Start", Family.Combo, "Every combo starts with +{0} on the multiplier")
                .With(Perk.ComboStart, 0.5f),
            Rare("mixed_bag", "Mixed Bag", Family.Combo, "Landing three different tricks in a row pays {0} coins")
                .With(Perk.VarietyCoins, 5f),
            Rare("payday_line", "Payday Line", Family.Combo, "A combo of 3 or more tricks that ends without a bail pays {0} coin per trick")
                .With(Perk.ComboCoins, 1f),
            Rare("metronome", "Metronome", Family.Combo, "Each clean landing adds +{0} to the multiplier")
                .With(Perk.CleanMultiplier, 0.2f),
            Epic("fifth_beat", "Fifth Beat", Family.Combo, "Every fifth trick in a combo scores {0}% more")
                .With(Perk.FifthTrickPercent, 150f),
            Epic("steep_stairs", "Steep Stairs", Family.Combo, "Every trick raises the multiplier by {0} more")
                .With(Perk.ComboStep, 0.15f),
            Epic("broken_record", "Broken Record", Family.Combo, "Repeating a trick no longer lowers its score")
                .With(Perk.FreshPercent, 100f),
            Epic("ten_count", "Ten Count", Family.Combo, "Every tenth trick in a combo gives back {0} health")
                .With(Perk.TenthTrickHealth, 1f),
            Epic("combo_keeper", "Sticky Rhythm", Family.Combo, "The first bail in each district does not break your combo")
                .Gives(Ability.ComboKeeper),
            Legendary("no_ceiling", "No Ceiling", Family.Combo, "The multiplier can climb {0} higher, and every trick raises it by {1} more")
                .With(Perk.ComboCap, 5f).With(Perk.ComboStep, 0.1f),

            // Risk: contracts that pay you to be in trouble.
            Common("borrowed_applause", "Borrowed Applause", Family.Risk, "{0}, but {1}")
                .Mul(StatId.ScoreMultiplier, 1.3f).Mul(StatId.BailTolerance, 0.85f),
            Common("crash_cover", "Crash Cover", Family.Risk, "{0}, and every bail pays {1} coins")
                .Mul(StatId.BailTolerance, 1.2f).With(Perk.BailCoins, 8f),
            Rare("last_light", "Last Light", Family.Risk, "Tricks score {0}% more while the clock is under 30 s")
                .With(Perk.LowTimePercent, 100f),
            Rare("short_lease", "Short Lease", Family.Risk, "{0}, but every clock starts {1}% shorter")
                .Mul(StatId.ScoreMultiplier, 1.5f).With(Perk.ClockCutPercent, 20f),
            Rare("early_checkout", "Early Checkout", Family.Risk, "Leaving a district pays 1 coin for every {0} s left on the clock")
                .With(Perk.SecondsPerCoinLeft, 4f),
            Epic("double_or_nothing", "Double or Nothing", Family.Risk, "Coins are worth {0}% more, but every score goal is {1}% higher")
                .With(Perk.CoinPercent, 100f).With(Perk.GoalRaisePercent, 40f),
            Epic("glass_deck", "Glass Deck", Family.Risk, "{0} and clean landings score {2}% more, but {1}")
                .Mul(StatId.ScoreMultiplier, 1.4f).Add(StatId.MaxHealth, -1f).With(Perk.CleanPercent, 40f),
            Epic("thin_ice", "Thin Ice", Family.Risk, "Tricks score {0}% more while you are on your last health")
                .With(Perk.LastHealthPercent, 120f),
            Epic("spare_life", "Life on Credit", Family.Risk, "Once per district, a run-ending bail costs {0} coins instead")
                .With(Perk.SpareLifeCost, 25f),
            Epic("clean_record", "Clean Record", Family.Risk, "Each district cleared without a bail gives +{0}% score for the rest of the run")
                .Until(5).With(Perk.CleanDistrictPercent, 30f),
            Epic("overdraft", "Overdraft", Family.Risk, "The first time the clock runs out, you get {0} more seconds")
                .With(Perk.OverdraftSeconds, 30f),
            Legendary("last_coin", "Last Coin", Family.Risk, "{0} and every district cleared pays {2} coins, but {1}")
                .Mul(StatId.ScoreMultiplier, 2f).Add(StatId.MaxHealth, -2f).With(Perk.ExitCoins, 15f),

            // Tech: gadgets, coins and staying in one piece.
            Common("gravel_tape", "Gravel Tape", Family.Tech, "{0}, and every coin scores {1} points")
                .Mul(StatId.Grip, 1.3f).With(Perk.CoinPoints, 40f),
            Common("bent_knees", "Bent Knees", Family.Tech, "{0}, and clean landings score {1}% more")
                .Mul(StatId.BailTolerance, 1.25f).With(Perk.CleanPercent, 25f),
            Common("slow_fuse", "Slow Fuse", Family.Tech, "{0}, and every booster scores {1} points")
                .From(Rocket).Mul(StatId.BoostCapacity, 1.4f).With(Perk.BoosterPoints, 150f),
            Rare("padded_lining", "Padded Lining", Family.Tech, "{0}, and each new district heals {1} more")
                .Add(StatId.MaxHealth, 1f).With(Perk.ExtraHealing, 1f),
            Rare("coin_magnet", "Coin Magnet", Family.Tech, "Nearby coins fly to you")
                .Gives(Ability.CoinMagnet),
            Rare("coin_clock", "Coin Clock", Family.Tech, "Every coin adds {0} s to the clock")
                .With(Perk.CoinSeconds, 1f),
            Rare("tip_jar", "Tip Jar", Family.Tech, "Once the score goal is met, every trick pays {0} coins")
                .With(Perk.AfterGoalCoins, 2f),
            Rare("neat_freak", "Neat Freak", Family.Tech, "Each clean landing adds {0} s to the clock")
                .With(Perk.CleanSeconds, 1.5f),
            Rare("polar_keel", "Polar Keel", Family.Tech, "{0} and {1}, and clean landings score {2}% more")
                .From(Hover).Mul(StatId.Grip, 1.4f).Mul(StatId.HoverHeight, 1.3f).With(Perk.CleanPercent, 50f),
            Epic("shield", "Bubble Wrap", Family.Tech, "Absorbs one hit from an enemy, then recharges")
                .Gives(Ability.Shield),
            Epic("second_wind", "Second Wind", Family.Tech, "The first bail in each district costs no health")
                .Gives(Ability.SecondWind),
            Epic("trick_fuel", "Trick Fuel", Family.Tech, "Every landed trick refills some boost")
                .From(Rocket).Gives(Ability.TrickFuel),
            Legendary("iron_ankles", "Iron Ankles", Family.Tech, "{0} and each new district heals {2} more, but {1}")
                .Add(StatId.MaxHealth, 2f).Mul(StatId.SpinSpeed, 0.85f).With(Perk.ExtraHealing, 1f),
            Legendary("debt_forgiven", "Debt Forgiven", Family.Tech, "Every score goal is {1}% lower, with {0}")
                .Mul(StatId.PopSpeed, 1.2f).With(Perk.GoalCutPercent, 25f),
        };
    }
}
