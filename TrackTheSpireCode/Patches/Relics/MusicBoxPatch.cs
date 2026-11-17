using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using TrackTheSpire.TrackTheSpireCode.Core;

//MusicBox picks its owner's first attack each turn when it starts being played (BeforeCardPlayed), then adds an Ethereal copy
//of it to their hand once it's been played (AfterCardPlayed).
[HarmonyPatch(typeof(MusicBox), nameof(MusicBox.AfterCardPlayed))]
public static class MusicBoxPatch
{
    static void Prefix(MusicBox __instance, CardPlay cardPlay, CardModel? ____cardBeingPlayed, out bool __state)
    {
        //Sets __state to whether MusicBox will add a copy of this card. MusicBox forgets the card once it's copied, so check it here.
        //Same trigger conditions as MusicBox.AfterCardPlayed: this is the attack it picked this turn
        //(generated cards aren't added once combat is no longer in progress, see CardPileCmd.AddGeneratedCardsToCombat)
        __state = ____cardBeingPlayed != null && cardPlay.Card == ____cardBeingPlayed && CombatManager.Instance.IsInProgress;
    }

    static void Postfix(MusicBox __instance, bool __state)
    {
        if (!__state)
        {
            return;
        }
        if (__instance.Owner.NetId != LocalContext.NetId)
        {
            return;
        }
        RelicStatsCache.UpdateRunStats(__instance.Id.Entry, new List<int> { 1 });
        RelicStatsCache.UpdateCombatStats(__instance.Id.Entry, new List<int> { 1 });
    }
}
