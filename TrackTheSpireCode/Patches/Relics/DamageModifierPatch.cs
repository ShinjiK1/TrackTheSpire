using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using TrackTheSpire.TrackTheSpireCode.Core;

//Feeds DamageModifierTracker, which counts the damage that relics changing a hit's damage added or prevented
//(StrikeDummy, FakeStrikeDummy, MiniatureCannon, PenNib, PaperPhrog, Akabeko, PaperKrane, ConductorsBaton).

//Hook.ModifyDamage works out a hit's damage, both for real hits and for previews
[HarmonyPatch(typeof(Hook), nameof(Hook.ModifyDamage))]
public static class DamageModifierCalculationPatch
{
    static void Postfix(IRunState runState, ICombatState? combatState, Creature? target, Creature? dealer, decimal damage, ValueProp props,
        CardModel? cardSource, CardPlay? cardPlay, ModifyDamageHookType modifyDamageHookType, CardPreviewMode previewMode, decimal __result)
    {
        DamageModifierTracker.RecordCalculation(runState, combatState, target, dealer, damage, props, cardSource, cardPlay, modifyDamageHookType, previewMode, __result);
    }
}

//Hook.AfterModifyingDamageAmount is only called from CreatureCmd.Damage, right after it works out a real hit's damage and before it deals it
[HarmonyPatch(typeof(Hook), nameof(Hook.AfterModifyingDamageAmount))]
public static class DamageModifierHitPatch
{
    static void Prefix()
    {
        DamageModifierTracker.OnRealHit();
    }
}
