using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using TrackTheSpire.TrackTheSpireCode.Core;

//BronzeScales gives its owner Thorns at the start of each combat, which damages every enemy that attacks them (ThornsPower). The owner
//can also get Thorns from other sources (e.g. Caltrops), which all add up to one amount, so we keep track of how much came from
//BronzeScales. Nothing uses up Thorns (temporary Thorns only takes away what it gave), so that part stays the same all combat.
[HarmonyPatch(typeof(BronzeScales), nameof(BronzeScales.AfterRoomEntered))]
public static class BronzeScalesPatch
{
    //The local player's BronzeScales, the Thorns it last added to, and how much of that Thorns came from BronzeScales
    internal static BronzeScales? Relic;
    internal static ThornsPower? Thorns;
    internal static int ThornsFromBronzeScales;

    static void Prefix(BronzeScales __instance, out int __state)
    {
        //Stores how much Thorns the owner has before BronzeScales takes effect
        __state = __instance.Owner.Creature.GetPower<ThornsPower>()?.Amount ?? 0;
    }

    static void Postfix(BronzeScales __instance, AbstractRoom room, ref Task __result, int __state)
    {
        if (room is not CombatRoom)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        //The Thorns is applied after an await, so wait for it before checking how much was gained
        __result = NoteThornsAfterRoomEntered(__instance, __result, __state);
    }

    private static async Task NoteThornsAfterRoomEntered(BronzeScales bronzeScales, Task roomEnteredTask, int previousThorns)
    {
        await roomEnteredTask;
        Relic = bronzeScales;
        Thorns = bronzeScales.Owner.Creature.GetPower<ThornsPower>();
        ThornsFromBronzeScales = Math.Max(0, (Thorns?.Amount ?? 0) - previousThorns);
    }
}

//ThornsPower passes its damage to CreatureCmd.Damage as a plain number, like CharonsAshes. So we mark BronzeScales' Thorns as dealing
//damage while its hook runs, and the CreatureCmd.Damage call it makes picks up the mark.
[HarmonyPatch(typeof(ThornsPower), nameof(ThornsPower.BeforeDamageReceived))]
public static class BronzeScalesThornsPatch
{
    //The Thorns whose damage the next CreatureCmd.Damage call is, or null if it isn't dealing damage right now
    internal static ThornsPower? DealingDamage;

    static void Prefix(ThornsPower __instance, out ThornsPower? __state)
    {
        //Stores the previous mark, so it can be restored if this hook runs while another one is still dealing its damage
        __state = DealingDamage;
        if (__instance != BronzeScalesPatch.Thorns)
        {
            return;
        }
        DealingDamage = __instance;
    }

    static void Postfix(ThornsPower? __state)
    {
        //ThornsPower calls CreatureCmd.Damage before its first await (or not at all, if it wasn't triggered), so the damage call has
        //already picked up the mark by now
        DealingDamage = __state;
    }
}

[HarmonyPatch(typeof(CreatureCmd), nameof(CreatureCmd.Damage), typeof(PlayerChoiceContext), typeof(Creature), typeof(decimal), typeof(ValueProp), typeof(Creature), typeof(CardModel), typeof(CardPlay))]
public static class BronzeScalesDamagePatch
{
    //The mark is claimed in the Prefix, before the damage call runs any hooks that could deal more damage of their own
    static void Prefix(Creature? dealer, decimal amount, out int? __state)
    {
        //Sets __state to the part of this damage that comes from other sources of Thorns, or null if this isn't BronzeScales' Thorns.
        __state = null;
        ThornsPower? thorns = BronzeScalesThornsPatch.DealingDamage;
        if (thorns == null || dealer != thorns.Owner)
        {
            return;
        }
        //Only the first damage call while the mark is set is the Thorns' own
        BronzeScalesThornsPatch.DealingDamage = null;
        __state = Math.Max(0, (int)amount - BronzeScalesPatch.ThornsFromBronzeScales);
    }

    static void Postfix(int? __state, ref Task<IEnumerable<DamageResult>> __result)
    {
        if (__state == null || BronzeScalesPatch.Relic == null)
        {
            return;
        }
        //Damage is dealt over several awaits (hit animations), so wait for it to finish before counting it.
        __result = UpdateStatsAfterDamage(BronzeScalesPatch.Relic, __result, __state.Value);
    }

    //Returns the same results, so the game's code awaiting the damage gets exactly what it would have
    private static async Task<IEnumerable<DamageResult>> UpdateStatsAfterDamage(BronzeScales bronzeScales, Task<IEnumerable<DamageResult>> damageTask, int otherThorns)
    {
        IEnumerable<DamageResult> results = await damageTask;
        //The other sources of Thorns would have dealt their part of the damage without BronzeScales
        int damageDealt = RelicEffectHelpers.DamageDealt(results) - otherThorns;
        if (damageDealt > 0)
        {
            RelicStatsCache.UpdateRunStats(bronzeScales.Id.Entry, new List<int> { damageDealt });
            RelicStatsCache.UpdateCombatStats(bronzeScales.Id.Entry, new List<int> { damageDealt });
        }
        return results;
    }
}
