using System.Collections.Generic;
using GravityDebt.Core;

namespace GravityDebt.Run
{
    /// <summary>Every upgrade in the game. Ids are stable; titles and numbers may be tuned freely.</summary>
    public static class UpgradeCatalog
    {
        const BoardTier Skate = BoardTier.Skateboard, Rocket = BoardTier.Rocketboard,
            Hover = BoardTier.Hoverboard, Glide = BoardTier.Glider;

        /// <summary>Ordinary upgrades, without tier-ups.</summary>
        public static IReadOnlyList<Upgrade> Upgrades { get; } = BuildUpgrades();

        /// <summary>In order: Rocketboard, Hoverboard, Glider.</summary>
        public static IReadOnlyList<Upgrade> TierUps { get; } = BuildTierUps();

        /// <summary>The upgrade to the very next tier, or null for a Glider.</summary>
        public static Upgrade NextTierUp(BoardTier current)
        {
            int index = (int)current;
            return index >= 0 && index < TierUps.Count ? TierUps[index] : null;
        }

        /// <summary>True if a rider on this tier, already owning these stacks, may take the upgrade.</summary>
        public static bool IsAvailable(Upgrade upgrade, BoardTier tier, IReadOnlyDictionary<string, int> owned)
        {
            if (upgrade.IsTierUp) return (int)upgrade.GrantsTier.Value == (int)tier + 1;
            if (tier < upgrade.MinTier) return false;
            return !owned.TryGetValue(upgrade.Id, out int stacks) || stacks < upgrade.MaxStacks;
        }

        static StatChange Add(StatId stat, float value) => new StatChange(stat, StatOp.Add, value);
        static StatChange Mul(StatId stat, float value) => new StatChange(stat, StatOp.Multiply, value);

        static Upgrade Make(string id, string title, string flavour, Rarity rarity, int stacks, BoardTier tier,
            params StatChange[] changes) => new Upgrade(id, title, flavour, rarity, stacks, tier, null, changes);

        static Upgrade[] BuildTierUps() => new[]
        {
            new Upgrade("tier_rocketboard", "Rocketboard", "Bolt a thruster under the tail. Unlocks boost.",
                Rarity.Legendary, 1, Skate, Rocket, Mul(StatId.TopSpeed, 1.1f)),
            new Upgrade("tier_hoverboard", "Hoverboard", "The wheels fall off and nobody minds. Unlocks hovering.",
                Rarity.Legendary, 1, Rocket, Hover, Mul(StatId.PopSpeed, 1.1f), Mul(StatId.GrindFriction, 0.8f)),
            new Upgrade("tier_glider", "Glider", "Unfold the wings and stop paying rent to the ground. Unlocks gliding.",
                Rarity.Legendary, 1, Hover, Glide, Mul(StatId.AirControl, 1.3f)),
        };

        static Upgrade[] BuildUpgrades() => new[]
        {
            // Common: small, dependable, stackable.
            Make("waxed_soles", "Waxed Soles", "Every kick carries further.", Rarity.Common, 4, Skate,
                Mul(StatId.PushAcceleration, 1.15f)),
            Make("quiet_bearings", "Quiet Bearings", "You only hear the wind now.", Rarity.Common, 4, Skate,
                Mul(StatId.TopSpeed, 1.08f)),
            Make("loose_bushings", "Loose Bushings", "Leans when you think about leaning.", Rarity.Common, 3, Skate,
                Mul(StatId.TurnRate, 1.12f)),
            Make("gravel_tape", "Gravel Tape", "Rough on shoes, kind to corners.", Rarity.Common, 3, Skate,
                Mul(StatId.Grip, 1.15f)),
            Make("springy_tail", "Springy Tail", "The deck wants to leave the floor.", Rarity.Common, 4, Skate,
                Mul(StatId.PopSpeed, 1.07f)),
            Make("coat_flaps", "Coat Flaps", "An open jacket makes a passable rudder.", Rarity.Common, 3, Skate,
                Add(StatId.AirControl, 0.6f)),
            Make("dizzy_practice", "Dizzy Practice", "You spent an afternoon on an office chair.", Rarity.Common, 3, Skate,
                Mul(StatId.SpinSpeed, 1.1f)),
            Make("candle_stub", "Candle Stub", "Rub it on anything with an edge.", Rarity.Common, 3, Skate,
                Mul(StatId.GrindFriction, 0.8f)),
            Make("bent_knees", "Bent Knees", "Old advice, still correct.", Rarity.Common, 3, Skate,
                Add(StatId.BailTolerance, 4f)),
            Make("loud_shirt", "Loud Shirt", "People remember the trick and the shirt.", Rarity.Common, 3, Skate,
                Add(StatId.ScoreMultiplier, 0.08f)),
            Make("skinny_deck", "Skinny Deck", "Flicks fast, forgives little.", Rarity.Common, 2, Skate,
                Mul(StatId.SpinSpeed, 1.2f), Add(StatId.BailTolerance, -3f)),
            Make("soft_wheels", "Soft Wheels", "They stick to everything, including speed.", Rarity.Common, 2, Skate,
                Mul(StatId.Grip, 1.3f), Mul(StatId.TopSpeed, 0.96f)),
            Make("spare_canister", "Spare Canister", "Taped on, mostly straight.", Rarity.Common, 3, Rocket,
                Add(StatId.BoostCapacity, 0.35f)),
            Make("cushion_field", "Cushion Field", "A little more nothing beneath you.", Rarity.Common, 2, Hover,
                Add(StatId.HoverHeight, 0.12f), Add(StatId.BailTolerance, 2f)),

            // Rare: stronger, with the first real trade-offs.
            Make("long_stride", "Long Stride", "Fewer pushes, bigger ones.", Rarity.Rare, 2, Skate,
                Mul(StatId.PushAcceleration, 1.3f)),
            Make("hollow_trucks", "Hollow Trucks", "Half the metal, most of the strength.", Rarity.Rare, 2, Skate,
                Mul(StatId.PopSpeed, 1.12f), Mul(StatId.SpinSpeed, 1.08f)),
            Make("downhill_debt", "Downhill Debt", "Speed now, steering later.", Rarity.Rare, 2, Skate,
                Mul(StatId.TopSpeed, 1.22f), Mul(StatId.TurnRate, 0.9f)),
            Make("padded_lining", "Padded Lining", "One more fall you can walk away from.", Rarity.Rare, 2, Skate,
                Add(StatId.MaxHealth, 1f)),
            Make("rail_whisperer", "Rail Whisperer", "Steel relaxes when you arrive.", Rarity.Rare, 2, Skate,
                Mul(StatId.GrindFriction, 0.55f), Add(StatId.ScoreMultiplier, 0.05f)),
            Make("cat_reflexes", "Alley Reflexes", "Your feet find the floor by themselves.", Rarity.Rare, 2, Skate,
                Add(StatId.BailTolerance, 8f)),
            Make("borrowed_applause", "Borrowed Applause", "You will have to give it back.", Rarity.Rare, 2, Skate,
                Add(StatId.ScoreMultiplier, 0.2f), Add(StatId.BailTolerance, -4f)),
            Make("tight_carve", "Tight Carve", "Corners become invitations.", Rarity.Rare, 2, Skate,
                Mul(StatId.TurnRate, 1.2f), Mul(StatId.Grip, 1.15f)),
            Make("rich_mixture", "Rich Mixture", "Burns hot, burns quick.", Rarity.Rare, 2, Rocket,
                Mul(StatId.BoostThrust, 1.35f), Mul(StatId.BoostCapacity, 0.9f)),
            Make("slow_fuse", "Slow Fuse", "Patience, in liquid form.", Rarity.Rare, 2, Rocket,
                Mul(StatId.BoostCapacity, 1.4f)),
            Make("tall_field", "Tall Field", "Clears kerbs, and small arguments.", Rarity.Rare, 2, Hover,
                Add(StatId.HoverHeight, 0.25f), Mul(StatId.TopSpeed, 1.06f)),
            Make("silk_panels", "Silk Panels", "Lighter wings hold longer.", Rarity.Rare, 2, Glide,
                Add(StatId.GlideLift, 0.05f)),

            // Epic: run-shaping.
            Make("moon_springs", "Moon Springs", "Calibrated for somewhere else.", Rarity.Epic, 1, Skate,
                Mul(StatId.PopSpeed, 1.3f), Mul(StatId.Grip, 0.9f)),
            Make("glass_deck", "Glass Deck", "Beautiful. Do not drop it.", Rarity.Epic, 1, Skate,
                Add(StatId.ScoreMultiplier, 0.6f), Add(StatId.MaxHealth, -1f)),
            Make("second_wind", "Second Wind", "You get up faster than you fell.", Rarity.Epic, 1, Skate,
                Add(StatId.MaxHealth, 1f), Mul(StatId.PushAcceleration, 1.2f)),
            Make("gyro_core", "Gyro Core", "Something in the deck is always spinning.", Rarity.Epic, 1, Skate,
                Mul(StatId.SpinSpeed, 1.35f), Add(StatId.AirControl, 1.2f)),
            Make("frictionless_lease", "Frictionless Lease", "Rails, signed over to you.", Rarity.Epic, 1, Skate,
                Mul(StatId.GrindFriction, 0.15f)),
            Make("runaway_wheels", "Runaway Wheels", "They were never going to stop anyway.", Rarity.Epic, 1, Skate,
                Mul(StatId.TopSpeed, 1.35f), Mul(StatId.PushAcceleration, 1.15f), Add(StatId.BailTolerance, -6f)),
            Make("twin_nozzles", "Twin Nozzles", "Twice the noise.", Rarity.Epic, 1, Rocket,
                Mul(StatId.BoostThrust, 1.5f), Add(StatId.BoostCapacity, 0.4f)),
            Make("polar_keel", "Polar Keel", "The street pushes back, politely.", Rarity.Epic, 1, Hover,
                Add(StatId.HoverHeight, 0.3f), Mul(StatId.Grip, 1.4f)),
            Make("updraft_contract", "Updraft Contract", "Warm air, billed monthly.", Rarity.Epic, 1, Glide,
                Add(StatId.GlideLift, 0.08f), Add(StatId.AirControl, 1.5f)),

            // Legendary: one each.
            Make("debt_forgiven", "Debt Forgiven", "For one night, gravity looks away.", Rarity.Legendary, 1, Skate,
                Mul(StatId.PopSpeed, 1.35f), Add(StatId.AirControl, 2f), Add(StatId.BailTolerance, 8f)),
            Make("headline_act", "Headline Act", "The whole skyline is watching.", Rarity.Legendary, 1, Skate,
                Add(StatId.ScoreMultiplier, 0.8f)),
            Make("last_coin", "Last Coin", "Bet everything on staying upright.", Rarity.Legendary, 1, Skate,
                Add(StatId.ScoreMultiplier, 1.5f), Add(StatId.MaxHealth, -2f)),
            Make("iron_ankles", "Iron Ankles", "Clank.", Rarity.Legendary, 1, Skate,
                Add(StatId.MaxHealth, 2f), Add(StatId.BailTolerance, 10f), Mul(StatId.SpinSpeed, 0.9f)),
            Make("bottled_comet", "Bottled Comet", "Keep away from curtains.", Rarity.Legendary, 1, Rocket,
                Mul(StatId.BoostThrust, 1.7f), Mul(StatId.BoostCapacity, 1.7f), Mul(StatId.TurnRate, 0.9f)),
            Make("null_plate", "Null Plate", "It weighs less than it did yesterday.", Rarity.Legendary, 1, Hover,
                Add(StatId.HoverHeight, 0.4f), Mul(StatId.TopSpeed, 1.25f), Mul(StatId.PopSpeed, 1.15f)),
            Make("borrowed_sky", "Borrowed Sky", "Return it before morning.", Rarity.Legendary, 1, Glide,
                Add(StatId.GlideLift, 0.12f), Mul(StatId.TopSpeed, 1.2f), Add(StatId.ScoreMultiplier, 0.4f)),
        };
    }
}
