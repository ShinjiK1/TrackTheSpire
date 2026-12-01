using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//BlessedAntler raises its owner's max energy, which is given at the start of every turn (see RelicEffectHelpers.TurnStartEnergyMethods)
[HarmonyPatch]
public static class BlessedAntlerEnergyPatch
{
    static IEnumerable<MethodBase> TargetMethods()
    {
        return RelicEffectHelpers.TurnStartEnergyMethods();
    }

    static void Prefix(Player ____player)
    {
        RelicEffectHelpers.TrackMaxEnergyRelic<BlessedAntler>(____player);
    }
}

//Its downside: BlessedAntler shuffles Dazed into its owner's draw pile before their first hand draw
[HarmonyPatch(typeof(BlessedAntler), nameof(BlessedAntler.BeforeHandDraw))]
public static class BlessedAntlerDazedPatch
{
    static void Postfix(BlessedAntler __instance, Player player)
    {
        //Same trigger conditions as BlessedAntler.BeforeHandDraw
        if (player != __instance.Owner)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        PlayerCombatState? playerCombatState = __instance.Owner.PlayerCombatState;
        if (playerCombatState == null || playerCombatState.TurnNumber != 1)
        {
            return;
        }
        //Generated cards aren't added once combat is no longer in progress (CardPileCmd.AddGeneratedCardsToCombat)
        if (!CombatManager.Instance.IsInProgress)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { 0, __instance.DynamicVars.Cards.IntValue });
    }
}
