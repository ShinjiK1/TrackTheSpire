using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using TrackTheSpire.TrackTheSpireCode.Core;

//Counts the damage of the relics that pass their damage to CreatureCmd.Damage as a plain number (LostWisp, MrStruggles, ObsidianVice).
//Their patches mark the relic while its hook runs (see RelicEffectHelpers.MarkDealingDamage), and the damage call its owner makes picks up the mark.
[HarmonyPatch]
public static class RelicAmountDamagePatch
{
    static IEnumerable<MethodBase> TargetMethods()
    {
        //LostWisp and MrStruggles hit all enemies
        yield return AccessTools.Method(typeof(CreatureCmd), nameof(CreatureCmd.Damage),
            new[] { typeof(PlayerChoiceContext), typeof(IEnumerable<Creature>), typeof(decimal), typeof(ValueProp), typeof(Creature) });
        //ObsidianVice hits one random enemy
        yield return AccessTools.Method(typeof(CreatureCmd), nameof(CreatureCmd.Damage),
            new[] { typeof(PlayerChoiceContext), typeof(Creature), typeof(decimal), typeof(ValueProp), typeof(Creature), typeof(CardModel), typeof(CardPlay) });
    }

    //The mark is claimed in the Prefix, before the damage call runs any hooks that could deal more damage of their own
    static void Prefix(Creature? dealer, out RelicModel? __state)
    {
        __state = null;
        RelicModel? relic = RelicEffectHelpers.RelicDealingAmountDamage;
        if (relic == null || dealer != relic.Owner.Creature)
        {
            return;
        }
        //Only the first damage call while the mark is set is the relic's own
        RelicEffectHelpers.RelicDealingAmountDamage = null;
        __state = relic;
    }

    static void Postfix(RelicModel? __state, ref Task<IEnumerable<DamageResult>> __result)
    {
        if (__state == null)
        {
            return;
        }
        //Damage is dealt over several awaits (hit animations), so wait for it to finish before counting it.
        __result = RelicEffectHelpers.UpdateStatsAfterDamage(__state, __result);
    }
}
