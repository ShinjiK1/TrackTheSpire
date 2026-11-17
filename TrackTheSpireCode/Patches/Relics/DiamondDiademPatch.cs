using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//At the start of its owner's first turn, DiamondDiadem gives them block and 1 Blur, which stops their block being cleared at the
//start of their next turn.

[HarmonyPatch(typeof(DiamondDiadem), nameof(DiamondDiadem.AfterSideTurnStart))]
public static class DiamondDiademBlockPatch
{
    static void Postfix(DiamondDiadem __instance, IReadOnlyList<Creature> participants)
    {
        //Same trigger conditions as DiamondDiadem.AfterSideTurnStart: the start of the owner's first turn
        if (!participants.Contains(__instance.Owner.Creature))
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        PlayerCombatState? playerCombatState = __instance.Owner.PlayerCombatState;
        if (playerCombatState == null || playerCombatState.TurnNumber > 1)
        {
            return;
        }
        if (!RelicEffectHelpers.CanGainBlock(__instance.Owner.Creature))
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { __instance.DynamicVars.Block.IntValue, 0 });
    }
}

//The game only calls AfterPreventingBlockClear on the first model that stopped the block from being cleared, so if something else
//(e.g. Barricade) kept the block instead, the Blur didn't do anything.
//Block isn't cleared on turn 1, so DiamondDiadem's Blur keeps the block at the start of the owner's second turn
//(the turn number is already raised by then). All of the block they had is kept, not just DiamondDiadem's.
[HarmonyPatch(typeof(BlurPower), nameof(BlurPower.AfterPreventingBlockClear))]
public static class DiamondDiademBlurPatch
{
    static void Prefix(BlurPower __instance, AbstractModel preventer, Creature creature)
    {
        if (preventer != __instance || creature != __instance.Owner)
        {
            return;
        }
        Player? player = creature.Player;
        DiamondDiadem? diamondDiadem = player?.GetRelic<DiamondDiadem>();
        if (player == null || diamondDiadem == null)
        {
            return;
        }
        if (diamondDiadem.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        if (player.PlayerCombatState?.TurnNumber != 2)
        {
            return;
        }
        int blockKept = creature.Block;
        if (blockKept <= 0)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(diamondDiadem.Id.Entry, new List<int> { 0, blockKept });
    }
}
