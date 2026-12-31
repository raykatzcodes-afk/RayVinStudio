using System;
using System.Collections.Generic;
using UnityEngine;

namespace GravityDebt.Hazards
{
    /// <summary>The collectors the city sends after gravity debtors.</summary>
    public enum EnemyKind
    {
        LampBailiff,    // clockwork lantern on a rotor, patrols from side to side
        LeadWeight,     // rolls down one lane towards you, then takes the other
        StampPress,     // slams a seal onto a marked circle
        TallyGate,      // beams sweep out from one post, then from the other
        InterestMine,   // swells and bursts as you come near
        LedgerHound,    // dog made of bound account books; crouches, then pounces on a marked spot
        ChainWeight,    // swings across the lane
        Partition,      // a wall with a doorway that slides
        PaperKite,      // swoops down a marked lane
        NoticeBox,      // posts slow notices that follow you
        StompingSafe,   // jumps and sends out a low shockwave
        RepoClamp,      // jaws shut from both sides, leaving a gap
        Compounder,     // a spinning bar that travels on a rail
        TollCaster      // hurls lead slugs down a marked line
    }

    public enum BoosterKind { SpeedRing, KickStrip, Slingshot, Updraft, ComboGates, DriftRing }

    public readonly struct EnemyRule
    {
        public readonly EnemyKind Kind;
        public readonly int FromDepth;
        public readonly float MinHalfWidth, MinLength;
        public readonly bool Small;
        readonly Func<Brain> make;

        public EnemyRule(EnemyKind kind, int fromDepth, float minHalfWidth, float minLength, bool small, Func<Brain> make)
        {
            Kind = kind; FromDepth = fromDepth; MinHalfWidth = minHalfWidth; MinLength = minLength; Small = small;
            this.make = make;
        }

        public Brain NewBrain(float halfWidth, float length, int depth, int seed)
        {
            var brain = make();
            brain.Begin(this, halfWidth, length, depth, seed);
            return brain;
        }
    }

    public readonly struct BoosterRule
    {
        public readonly BoosterKind Kind;
        public readonly int FromDepth;
        public readonly float MinHalfWidth, MinLength;
        public BoosterRule(BoosterKind kind, int fromDepth, float minHalfWidth, float minLength)
        { Kind = kind; FromDepth = fromDepth; MinHalfWidth = minHalfWidth; MinLength = minLength; }
    }

    public static class HazardCatalog
    {
        /// <summary>In enum order.</summary>
        public static readonly IReadOnlyList<EnemyRule> Enemies = new[]
        {
            new EnemyRule(EnemyKind.LampBailiff, 1, 2.3f, 4f, true, () => new LampBailiffBrain()),
            new EnemyRule(EnemyKind.LeadWeight, 1, 1.8f, 12f, false, () => new LeadWeightBrain()),
            new EnemyRule(EnemyKind.StampPress, 1, 1.8f, 4f, false, () => new StampPressBrain()),
            new EnemyRule(EnemyKind.TallyGate, 2, 1.8f, 4f, false, () => new TallyGateBrain()),
            new EnemyRule(EnemyKind.InterestMine, 2, 2f, 10f, true, () => new InterestMineBrain()),
            new EnemyRule(EnemyKind.LedgerHound, 3, 2.3f, 10f, true, () => new LedgerHoundBrain()),
            new EnemyRule(EnemyKind.ChainWeight, 3, 2.4f, 4f, false, () => new ChainWeightBrain()),
            new EnemyRule(EnemyKind.Partition, 4, 1.8f, 4f, false, () => new PartitionBrain()),
            new EnemyRule(EnemyKind.PaperKite, 4, 2.3f, 12f, true, () => new PaperKiteBrain()),
            new EnemyRule(EnemyKind.NoticeBox, 5, 2.8f, 14f, true, () => new NoticeBoxBrain()),
            new EnemyRule(EnemyKind.StompingSafe, 5, 2.2f, 8f, false, () => new StompingSafeBrain()),
            new EnemyRule(EnemyKind.RepoClamp, 6, 2.2f, 4f, false, () => new RepoClampBrain()),
            new EnemyRule(EnemyKind.Compounder, 6, 2.8f, 6f, false, () => new CompounderBrain()),
            new EnemyRule(EnemyKind.TollCaster, 7, 2.6f, 14f, false, () => new TollCasterBrain())
        };

        public static readonly IReadOnlyList<BoosterRule> Boosters = new[]
        {
            new BoosterRule(BoosterKind.SpeedRing, 1, 0f, 0f),
            new BoosterRule(BoosterKind.KickStrip, 1, 1.4f, 12f),
            new BoosterRule(BoosterKind.Slingshot, 1, 1.6f, 14f),
            new BoosterRule(BoosterKind.Updraft, 2, 1.4f, 12f),
            new BoosterRule(BoosterKind.ComboGates, 2, 1.8f, 16f),
            new BoosterRule(BoosterKind.DriftRing, 3, 2.5f, 8f)
        };

        public static EnemyRule Rule(EnemyKind kind) => Enemies[(int)kind];

        /// <summary>Seconds between the first warning and the danger. 0.75 at depth 1, 0.5 at depth 8.</summary>
        public static float Telegraph(int depth) => Mathf.Lerp(0.75f, 0.5f, Depth01(depth));

        public static float Depth01(int depth) => Mathf.Clamp01((depth - 1) / 7f);
    }
}
