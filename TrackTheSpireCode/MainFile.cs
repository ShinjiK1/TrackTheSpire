using BaseLib.Config;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Modding;
using System.Reflection;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Combat;
using TrackTheSpire.TrackTheSpireCode.Core;

namespace TrackTheSpire.TrackTheSpireCode
{
    //You're recommended but not required to keep all your code in this package and all your assets in the TrackTheSpire folder.
    [ModInitializer(nameof(Initialize))]
    public partial class MainFile : Node
    {
        public const string ModId = "TrackTheSpire"; //At the moment, this is used only for the Logger and harmony names.

        public static MegaCrit.Sts2.Core.Logging.Logger Logger { get; } = new(ModId, MegaCrit.Sts2.Core.Logging.LogType.Generic);

        public static void Initialize()
        {
            var assembly = Assembly.GetExecutingAssembly();

            //If you want to use scripts defined in your mod for Godot scenes, uncomment the following line.
            //Godot.Bridge.ScriptManagerBridge.LookupScriptsInAssembly(assembly);

            MainFile.Logger.Info("Hi");

            RelicStatFormatLoader.Load("res://TrackTheSpire/localization/eng/relic_stat_formats.json");

            // Adds our tab to BaseLib's mod config screen, and loads the saved settings
            ModConfigRegistry.Register(ModId, new TrackTheSpireConfig());

            // Reset on setup (before BeforeCombatStart hooks fire) rather than on end, so last combat's stats stay viewable
            CombatManager.Instance.CombatSetUp += _ => RelicStatsCache.ResetCombatValues();

            Harmony harmony = new(ModId);

            harmony.PatchAll(assembly);
        }
    }
}
