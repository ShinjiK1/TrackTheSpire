using System.Collections.Generic;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;

namespace TrackTheSpire.TrackTheSpireCode.Core
{
    // Tracks the relics that change how much damage a hit does, rather than dealing damage themselves.
    // For every real hit, the hit's damage is worked out again as if the local player didn't have the relic, and the difference is the
    // damage the relic added (or prevented). Each tracked relic has a patch that makes its modifier change nothing while it's ExcludedRelic.
    // Comparing the whole calculation includes the relic's share of the other modifiers (e.g. StrikeDummy's +3 against a Vulnerable enemy
    // is 4 extra damage), and gives 0 whenever the relic didn't apply to the hit.
    // Like every damage stat, this is the full damage of the hit, including damage absorbed by block and overkill damage.
    public static class DamageModifierTracker
    {
        // reducesDamage: the relic lowers the damage its owner takes (counted as damage prevented) instead of raising the damage they deal
        private sealed record TrackedRelic(Type RelicType, bool ReducesDamage, Action<RelicModel, int> AddToStats);

        private static readonly TrackedRelic[] TrackedRelics =
        {
            new(typeof(StrikeDummy), false, AddDamageStats),
            new(typeof(FakeStrikeDummy), false, AddDamageStats),
            new(typeof(MiniatureCannon), false, AddDamageStats),
            new(typeof(PenNib), false, AddDamageStats),
            new(typeof(PaperPhrog), false, AddDamageStats),
            new(typeof(MysticLighter), false, AddDamageStats),
            //Akabeko's damage comes from the Vigor it gave (see AkabekoPatch). Its run stats are { Vigor gained, damage }.
            new(typeof(Akabeko), false, (relic, damage) =>
            {
                RelicStatsCache.UpdateRunStats(relic.Id.Entry, new List<int> { 0, damage });
                RelicStatsCache.UpdateCombatStats(relic.Id.Entry, new List<int> { damage });
            }),
            new(typeof(PaperKrane), true, AddDamageStats),
            //ConductorsBaton's damage reduction comes from the ConductorsBatonPower it gives
            new(typeof(ConductorsBaton), true, AddDamageStats),
            new(typeof(UndyingSigil), true, AddDamageStats),
        };

        private static void AddDamageStats(RelicModel relic, int damage)
        {
            RelicStatsCache.UpdateRunStats(relic.Id.Entry, new List<int> { damage });
            RelicStatsCache.UpdateCombatStats(relic.Id.Entry, new List<int> { damage });
        }

        // The relic being left out of the damage calculation that's running right now, if any
        public static RelicModel? ExcludedRelic { get; private set; }

        public static bool IsExcluded(RelicModel relic)
        {
            return ReferenceEquals(ExcludedRelic, relic);
        }

        // The arguments and result of the most recent Hook.ModifyDamage call (reused, since it's called for every damage preview too)
        private sealed class DamageCalculation
        {
            public IRunState RunState = null!;
            public ICombatState? CombatState;
            public Creature? Target;
            public Creature? Dealer;
            public decimal Damage;
            public ValueProp Props;
            public CardModel? CardSource;
            public CardPlay? CardPlay;
            public ModifyDamageHookType HookType;
            public CardPreviewMode PreviewMode;
            public decimal Result;
        }

        private static readonly DamageCalculation LastCalculation = new();
        private static bool _hasLastCalculation;
        private static bool _recalculating;

        // Hook.ModifyDamage works out the damage of real hits and of previews (card text, enemy intents) alike, so every call is noted here.
        // CreatureCmd.Damage calls Hook.AfterModifyingDamageAmount straight after working out a real hit's damage, with nothing in between,
        // so when that's called (OnRealHit) the noted calculation is that hit's.
        public static void RecordCalculation(IRunState runState, ICombatState? combatState, Creature? target, Creature? dealer, decimal damage, ValueProp props,
            CardModel? cardSource, CardPlay? cardPlay, ModifyDamageHookType hookType, CardPreviewMode previewMode, decimal result)
        {
            //The recalculations below go through Hook.ModifyDamage too
            if (_recalculating)
            {
                return;
            }
            LastCalculation.RunState = runState;
            LastCalculation.CombatState = combatState;
            LastCalculation.Target = target;
            LastCalculation.Dealer = dealer;
            LastCalculation.Damage = damage;
            LastCalculation.Props = props;
            LastCalculation.CardSource = cardSource;
            LastCalculation.CardPlay = cardPlay;
            LastCalculation.HookType = hookType;
            LastCalculation.PreviewMode = previewMode;
            LastCalculation.Result = result;
            _hasLastCalculation = true;
        }

        // Omnislice and RainShot hit the other enemies for the damage their first hit dealt. They pass it to CreatureCmd.Damage with only
        // the damage caps left to apply (ModifyDamageHookType.Cap), so the relics don't modify it again, but a relic that changed the first
        // hit changed it by the same amount. So we remember how much each relic changed the last card hit.
        private static CardModel? _lastCardHitSource;
        private static readonly Dictionary<RelicModel, int> LastCardHitChanges = new();

        // A real hit's damage has just been worked out (Hook.AfterModifyingDamageAmount), and it will be dealt straight afterwards
        public static void OnRealHit()
        {
            if (!_hasLastCalculation)
            {
                return;
            }
            _hasLastCalculation = false;
            DamageCalculation hit = LastCalculation;
            if (!LocalContext.NetId.HasValue)
            {
                return;
            }
            Player? localPlayer = hit.RunState.GetPlayer(LocalContext.NetId.Value);
            if (localPlayer == null)
            {
                return;
            }
            bool isFollowUpHit = !hit.HookType.HasFlag(ModifyDamageHookType.Additive) && !hit.HookType.HasFlag(ModifyDamageHookType.Multiplicative);
            bool rememberChanges = !isFollowUpHit && hit.CardSource != null;
            if (rememberChanges)
            {
                _lastCardHitSource = hit.CardSource;
                LastCardHitChanges.Clear();
            }
            foreach (TrackedRelic tracked in TrackedRelics)
            {
                RelicModel? relic = localPlayer.Relics.FirstOrDefault(r => r.GetType() == tracked.RelicType);
                if (relic == null)
                {
                    continue;
                }
                int change = isFollowUpHit ? FollowUpHitChange(hit, relic) : HitChange(hit, relic);
                if (rememberChanges)
                {
                    LastCardHitChanges[relic] = change;
                }
                int amount = tracked.ReducesDamage ? -change : change;
                if (amount > 0)
                {
                    tracked.AddToStats(relic, amount);
                }
            }
        }

        // How much the relic changed this hit's damage: the damage minus what it would have been without the relic.
        // Damage is rounded down when it's dealt (CreatureCmd.GetDamageResults), so the difference is between the rounded amounts.
        private static int HitChange(DamageCalculation hit, RelicModel relic)
        {
            ExcludedRelic = relic;
            try
            {
                return (int)hit.Result - (int)Recalculate(hit, hit.Damage);
            }
            finally
            {
                ExcludedRelic = null;
            }
        }

        // How much the relic changed a follow-up hit (see LastCardHitChanges): without the relic, the first hit, and so this damage,
        // would have been lower by the amount the relic changed the first hit
        private static int FollowUpHitChange(DamageCalculation hit, RelicModel relic)
        {
            if (hit.CardSource == null || hit.CardSource != _lastCardHitSource)
            {
                return 0;
            }
            if (!LastCardHitChanges.TryGetValue(relic, out int firstHitChange) || firstHitChange == 0)
            {
                return 0;
            }
            return (int)hit.Result - (int)Recalculate(hit, Math.Max(0m, hit.Damage - firstHitChange));
        }

        private static decimal Recalculate(DamageCalculation hit, decimal damage)
        {
            _recalculating = true;
            try
            {
                return Hook.ModifyDamage(hit.RunState, hit.CombatState, hit.Target, hit.Dealer, damage, hit.Props, hit.CardSource, hit.CardPlay,
                    hit.HookType, hit.PreviewMode, out _);
            }
            finally
            {
                _recalculating = false;
            }
        }
    }
}
