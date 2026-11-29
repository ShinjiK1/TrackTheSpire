using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//RoyalPoison damages its own owner at the start of each combat. It passes its DamageVar to CreatureCmd.Damage with no dealer,
//so unlike the damage relics it's recognized by the target's RoyalPoison owning the DamageVar.
[HarmonyPatch(typeof(CreatureCmd), nameof(CreatureCmd.Damage),
    typeof(PlayerChoiceContext), typeof(Creature), typeof(DamageVar), typeof(Creature), typeof(CardModel), typeof(CardPlay))]
public static class RoyalPoisonPatch
{
    static void Postfix(Creature target, DamageVar damageVar, ref Task<IEnumerable<DamageResult>> __result)
    {
        RoyalPoison? royalPoison = target.Player?.Relics.OfType<RoyalPoison>().FirstOrDefault(relic => ReferenceEquals(relic.DynamicVars.Damage, damageVar));
        if (royalPoison == null || royalPoison.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        //Damage is dealt over several awaits, so wait for it to finish before counting it.
        __result = UpdateStatsAfterDamage(royalPoison, __result);
    }

    private static async Task<IEnumerable<DamageResult>> UpdateStatsAfterDamage(RoyalPoison royalPoison, Task<IEnumerable<DamageResult>> damageTask)
    {
        IEnumerable<DamageResult> results = await damageTask;
        //The HP its owner actually lost (the damage is unblockable, but can still be reduced, e.g. by Intangible, or taken by someone else)
        int hpLost = results.Where(result => result.Receiver == royalPoison.Owner.Creature).Sum(result => result.UnblockedDamage);
        if (hpLost > 0)
        {
            RelicStatsCache.UpdateRunStats(royalPoison.Id.Entry, new List<int> { hpLost });
        }
        return results;
    }
}
