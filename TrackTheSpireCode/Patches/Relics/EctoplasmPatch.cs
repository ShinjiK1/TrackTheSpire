using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//Ectoplasm raises its owner's max energy, which is given at the start of every turn (see RelicEffectHelpers.TurnStartEnergyMethods)
[HarmonyPatch]
public static class EctoplasmEnergyPatch
{
    static IEnumerable<MethodBase> TargetMethods()
    {
        return RelicEffectHelpers.TurnStartEnergyMethods();
    }

    static void Prefix(Player ____player)
    {
        RelicEffectHelpers.TrackMaxEnergyRelic<Ectoplasm>(____player);
    }
}

//Its downside: Ectoplasm sets all gold its owner would gain to 0 (ModifyGoldGained). All gold is gained through PlayerCmd.GainGold,
//so the gold it blocked is what the owner would have gained there with Ectoplasm ignored (including other modifiers, e.g. BowlerHat).
[HarmonyPatch(typeof(PlayerCmd), nameof(PlayerCmd.GainGold))]
public static class EctoplasmGoldPatch
{
    static void Prefix(decimal amount, Player player)
    {
        Ectoplasm? ectoplasm = player.GetRelic<Ectoplasm>();
        if (ectoplasm == null)
        {
            return;
        }
        if (ectoplasm.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        //The same calculation as GainGold, with Ectoplasm leaving the amount unchanged (see EctoplasmIgnorePatch)
        decimal goldWithoutEctoplasm;
        EctoplasmIgnorePatch.IgnoreEctoplasm = true;
        try
        {
            goldWithoutEctoplasm = Hook.ModifyGoldGained(player.RunState, player.Creature.CombatState, amount, player, out _);
        }
        finally
        {
            EctoplasmIgnorePatch.IgnoreEctoplasm = false;
        }
        //Gold is rounded down when it's gained (PlayerCmd.GainGold)
        int goldBlocked = (int)goldWithoutEctoplasm;
        if (goldBlocked <= 0)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(ectoplasm.Id.Entry, new List<int> { 0, goldBlocked });
    }
}

//Lets EctoplasmGoldPatch work out the gold its owner would have gained: while IgnoreEctoplasm is set, Ectoplasm leaves gold unchanged
[HarmonyPatch(typeof(Ectoplasm), nameof(Ectoplasm.ModifyGoldGained))]
public static class EctoplasmIgnorePatch
{
    internal static bool IgnoreEctoplasm;

    static bool Prefix(decimal amount, ref decimal __result)
    {
        if (!IgnoreEctoplasm)
        {
            return true;
        }
        __result = amount;
        return false;
    }
}
