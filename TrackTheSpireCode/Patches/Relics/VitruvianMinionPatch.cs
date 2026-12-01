using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.ValueProps;
using TrackTheSpire.TrackTheSpireCode.Core;

//VitruvianMinion doubles the damage and block of its owner's Minion cards (multiplicative modifiers).
//Its multiplier is always 2, so its extra damage or block is half of the final amount (the same as Vambrace).

//Every CreatureCmd.Damage overload ends up in this one, which takes the card that dealt the damage.
//The extra damage counts the full damage dealt (including damage absorbed by block and overkill damage), like every damage stat.
[HarmonyPatch(typeof(CreatureCmd), nameof(CreatureCmd.Damage), typeof(PlayerChoiceContext), typeof(IEnumerable<DamageTargetData>), typeof(decimal), typeof(ValueProp), typeof(Creature), typeof(CardModel), typeof(CardPlay), typeof(ModifyDamageHookType))]
public static class VitruvianMinionDamagePatch
{
    static void Postfix(CardModel? cardSource, ModifyDamageHookType modifyDamageHookType, ref Task<IEnumerable<DamageResult>> __result)
    {
        //Same conditions as VitruvianMinion.ModifyDamageMultiplicative: one of its owner's Minion cards dealt the damage
        //(and the damage had multiplicative modifiers applied to it)
        if (cardSource == null || !cardSource.IsMutable || !cardSource.Tags.Contains(CardTag.Minion))
        {
            return;
        }
        if (!modifyDamageHookType.HasFlag(ModifyDamageHookType.Multiplicative))
        {
            return;
        }
        VitruvianMinion? vitruvianMinion = cardSource.Owner.GetRelic<VitruvianMinion>();
        if (vitruvianMinion == null)
        {
            return;
        }
        if (vitruvianMinion.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        __result = UpdateStatsAfterDamage(vitruvianMinion, __result);
    }

    //CreatureCmd.Damage hands back its task before the damage is done, so this waits for the damage to finish (see RelicEffectHelpers.UpdateStatsAfterDamage).
    //Returns the same results, so the game's code awaiting the damage gets exactly what it would have.
    private static async Task<IEnumerable<DamageResult>> UpdateStatsAfterDamage(VitruvianMinion vitruvianMinion, Task<IEnumerable<DamageResult>> damageTask)
    {
        IEnumerable<DamageResult> results = await damageTask;
        int damageDealt = RelicEffectHelpers.DamageDealt(results);
        int extraDamage = damageDealt - damageDealt / 2;
        if (extraDamage > 0)
        {
            RelicStatsCache.UpdateRunStats(vitruvianMinion.Id.Entry, new List<int> { extraDamage, 0 });
            RelicStatsCache.UpdateCombatStats(vitruvianMinion.Id.Entry, new List<int> { extraDamage, 0 });
        }
        return results;
    }
}

//VitruvianMinion doesn't have its own AfterModifyingBlockAmount to patch, so this patches the hook that calls it.
//The game passes it every model that changed the block (Hook.ModifyBlock), and modifiedBlock is the final amount after every modifier.
//It's only called from CreatureCmd.GainBlock, which gains the block straight afterwards.
[HarmonyPatch(typeof(Hook), nameof(Hook.AfterModifyingBlockAmount))]
public static class VitruvianMinionBlockPatch
{
    static void Prefix(decimal modifiedBlock, IEnumerable<AbstractModel> modifiers)
    {
        if (modifiedBlock <= 0m)
        {
            return;
        }
        VitruvianMinion? vitruvianMinion = modifiers.OfType<VitruvianMinion>().FirstOrDefault();
        if (vitruvianMinion == null)
        {
            return;
        }
        if (vitruvianMinion.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        //Block is rounded down when it's gained (Creature.GainBlockInternal), so only count the extra block that was actually gained.
        int extraBlock = (int)modifiedBlock - (int)(modifiedBlock / 2m);
        if (extraBlock <= 0)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(vitruvianMinion.Id.Entry, new List<int> { 0, extraBlock });
        RelicStatsCache.UpdateCombatStats(vitruvianMinion.Id.Entry, new List<int> { 0, extraBlock });
    }
}
