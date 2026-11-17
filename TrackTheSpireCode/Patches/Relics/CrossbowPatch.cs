using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//At the start of every turn, Crossbow adds a random attack from its owner's card pool to their hand, free to play that turn.
[HarmonyPatch(typeof(Crossbow), nameof(Crossbow.AfterSideTurnStart))]
public static class CrossbowPatch
{
    static void Postfix(Crossbow __instance, IReadOnlyList<Creature> participants)
    {
        if (!participants.Contains(__instance.Owner.Creature))
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        //Same check as Crossbow.AfterSideTurnStart: it does nothing if its owner's card pool has no unlocked attacks
        bool hasAttacks = __instance.Owner.Character.CardPool.GetUnlockedCards(__instance.Owner.UnlockState, __instance.Owner.RunState.CardMultiplayerConstraint)
            .Any(c => c.Type == CardType.Attack);
        if (!hasAttacks)
        {
            return;
        }
        //Generated cards aren't added once combat is no longer in progress (CardPileCmd.AddGeneratedCardsToCombat)
        if (!CombatManager.Instance.IsInProgress)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { 1 });
        RelicStatsCache.UpdateCombatStats(__instance.Id.Entry, new List<int> { 1 });
    }
}
