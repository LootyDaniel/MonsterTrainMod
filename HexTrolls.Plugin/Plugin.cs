using BepInEx;
using BepInEx.Logging;
using Conductor.Extensions;
using Conductor.TrackedValues;
using Conductor.UI;
using HarmonyLib;
using SimpleInjector;
using HexTrolls.Plugin.code;
using System.Linq;
using TrainworksReloaded.Base;
using TrainworksReloaded.Base.Extensions;
using TrainworksReloaded.Core;
using TrainworksReloaded.Core.Extensions;
using TrainworksReloaded.Core.Interfaces;
using UnityEngine;
using static CharacterState;
using static CharacterTriggerData;
using static SaveManager;

namespace HexTrolls.Plugin
{
    [BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
    public class Plugin : BaseUnityPlugin
    {
        //var EphemeralCardsPurged;

        internal static new ManualLogSource Logger = new(MyPluginInfo.PLUGIN_GUID);
        // Only one first-tier Trainers path reward handler may run.
        // Older .cs files can remain after a source ZIP was overlaid onto a project.
        // Excluding those types prevents obsolete compiled handlers from being patched
        // even when their stale source files are accidentally left in the build.
        private static readonly HashSet<string> DisabledLegacyTrainerRewards = new HashSet<string>(StringComparer.Ordinal)
        {
            "HexTrolls.Plugin.code.TrainersChampionCompanionRewards",
            "HexTrolls.Plugin.code.TrainersRedChampionPathRewards"
        };
        private static bool allPatchesInstalled;
        internal static int ApplyPatches(Harmony harmony, IEnumerable<Type> types)
        {
            int failures = 0;
            foreach (var type in types)
            {
                if (type == null) continue;
                if (DisabledLegacyTrainerRewards.Contains(type.FullName ?? string.Empty))
                {
                    Logger.LogWarning("[TrainersChampionPathRewards] Skipping obsolete reward patch: " + type.FullName);
                    continue;
                }
                try { harmony.CreateClassProcessor(type).Patch(); }
                catch (Exception error)
                {
                    ++failures;
                    Logger.LogError("[TrainersPatches] Failed to patch " + type.FullName + ": " + error);
                }
            }
            return failures;
        }
        // Plugin startup logic. This function is automatically called when your plugin initializes
        public void Awake()
        {
            Logger = base.Logger;

            // Register native card-trait tooltip providers once during plugin startup.
            Conductor.Utilities.SetupTraitTooltips();

            gameObject.AddComponent<HexTrolls.Plugin.code.TrainersRosterProtocolBehaviour>();
            gameObject.AddComponent<HexTrolls.Plugin.code.QuantityWatcher>();
            gameObject.AddComponent<HexTrolls.Plugin.code.TrainersWispStarterWatcher>();
            gameObject.AddComponent<HexTrolls.Plugin.code.TrainersAlliedStarterWatcher>();
            gameObject.AddComponent<HexTrolls.Plugin.code.TrainersAlliedWaxWatcher>();
            // Hidden enemy-only status; activation checks are patched in the same Harmony pass.
            gameObject.AddComponent<HexTrolls.Plugin.code.TrainersEnemyAbilityLockWatcher>();

            var builder = Railhead.GetBuilder();
            builder.Configure(
                MyPluginInfo.PLUGIN_GUID,
                c =>
                {
                    // Be sure to include any new json files if you add more.
                    c.AddMergedJsonFile(

                        //shit
                        //"json/plugin.json",
                        "json/global.json",

                        //ClanSubTypes
                        "json/clan/ClanSubtypes.json",

                        //ClanBanners
                        "json/nodes/BountyClanBanner.json",
                        "json/nodes/TrainersClanBanner.json",
                        "json/nodes/TrainersCenter.json",

                        //ClanCardFrames
                        "json/clan/BountyClanCardFrame.json",

                        //mechanics
                        //"json/clan/OrcClanCustomMechanic.json",
                        "json/clan/OrcClanCustomMechanic2.json",
                        "json/clan/TrainersDeckDeploy.json",
                        "json/clan/TrainersRosterConductorHUD.json",

                        //Clans
                        "json/clan/BountyClan.json",
                        "json/clan/TrainersClan.json",

                        //Keywords
                        "json/clan/LunarmancerKeywords.json",
                        "json/clan/TrainersCascade.json",


                        //status_effects
                        "json/status_effects/Mark.json",
                        "json/status_effects/Shockwave.json",
                        "json/status_effects/Mercenary.json",
                        "json/status_effects/TrainersLevel.json",
                        "json/status_effects/TrainersEXP.json",
                        "json/status_effects/TrainersRosterSlot.json",
                        "json/status_effects/TrainersEvolve.json",
                        "json/status_effects/TrainersWeb.json",
                        "json/status_effects/TrainersElectricCharge.json",
                        "json/status_effects/TrainersBloodstore.json",
                        "json/status_effects/TrainersFrostSkin.json",
                        "json/status_effects/TrainersElementalTypes.json",
                        "json/status_effects/TrainersFinalizedMechanics.json",
                        "json/status_effects/TrainersEnemyAbilityLock.json",

                        //triggers
                        "json/triggers/MarkedTrigger.json",
                        "json/triggers/ProfitTrigger.json",

                        //spells
                        "json/spells/DuplicateGearSpell.json",
                        "json/spells/HealingPotion.json",
                        "json/spells/QuickGrab.json",
                        "json/spells/SetupTraps.json",
                        "json/spells/CallForViolence.json",
                        "json/spells/CascadeSlam.json",
                        "json/spells/SpikeOfProscription.json",
                        "json/spells/RecruitSpell.json",
                        "json/spells/TrainersPocketMonCaptureSpell.json",
                        "json/spells/TrainersEvolutionGems.json",

                        //equipment
                        "json/equipment/HuntersBow.json",
                        "json/equipment/TrappingGear.json",

                        //rooms

                        //units
                        "json/units/JuniorAgent.json",
                        "json/units/SupportAgent.json",
                        "json/units/GuildMage.json",
                        "json/units/GuildBruiser.json",
                        "json/units/BlastMagus.json",
                        "json/units/BluntTrap.json",
                        "json/units/StunTrap.json",
                        "json/units/AttackTrap.json",
                        "json/units/TrainersPocketMon39_Typed_REPLACE.json",
                        "json/units/TrainersPocketMon18_ADD.json",
                        "json/units/TrainersWisps.json",
                        "json/units/TrainersAlliedStarters.json",

                        //upgrades
                        "json/upgrades/Tremorstone.json",
                        "json/upgrades/ColossusSlab.json",

                        //relics
                        "json/relics/OverflowClause.json",
                        "json/relics/QuantityArtifacts.json",
                        "json/relics/LibraryOfScrolls.json",
                        "json/relics/TrainersRosterProtocol.json",
                        "json/relics/TrainersWildPocketMonInvasion.json",

                        //Champions
                        "json/champions/GuildMasterChampion.json",
                        "json/champions/MerchantChampion.json",
                        "json/champions/RedChampion.json",
                        "json/champions/BlueChampion.json"

                    );
                }
            );
            Railend.ConfigurePreAction(c =>
                c.Collection.Append<IFactory<MapNodeData>, TrainersCenterNode.Factory>(Lifestyle.Singleton));
            Railend.ConfigurePostAction(
                c =>
                {
                    var nodeRegister = c.GetInstance<IRegister<MapNodeData>>();
                    if (nodeRegister.TryGetValue(MyPluginInfo.PLUGIN_GUID.GetId("MapNode", "TrainersCenter"), out var center))
                        TrainersCenterNode.Template = center as TrainersCenterNode;
                    if (TrainersCenterNode.Template == null)
                        Logger.LogError("[TrainerCenter] Custom map node failed to register; Banner replacement disabled.");

                    var manager = c.GetInstance<IRegister<CharacterTriggerData.Trigger>>();
                    string markId = MyPluginInfo.PLUGIN_GUID.GetId(TemplateConstants.CharacterTriggerEnum, "OnMarked");
                    if (manager.TryGetValue(markId, out var markedTrigger))
                    {
                        markedTrigger.SetToTriggerOnStatusEffectAdded(OnStatusEffectAddedToUnit);
                    }
                    else
                    {
                        Plugin.Logger.LogError($"Failed to find CharacterTriggerData.Trigger for ID: {markId}");
                    }

                    var cardRegister = c.GetInstance<IRegister<CardData>>();
                    var spriteRegister = c.GetInstance<IRegister<Sprite>>();
                    spriteRegister.TryGetValue(MyPluginInfo.PLUGIN_GUID.GetId(TemplateConstants.Sprite, "TrainersCenterMapSprite"), out var centerEnabled);
                    spriteRegister.TryGetValue(MyPluginInfo.PLUGIN_GUID.GetId(TemplateConstants.Sprite, "TrainersCenterInactiveSprite"), out var centerDisabled);
                    spriteRegister.TryGetValue(MyPluginInfo.PLUGIN_GUID.GetId(TemplateConstants.Sprite, "TrainersCenterFrozenSprite"), out var centerFrozen);
                    spriteRegister.TryGetValue(MyPluginInfo.PLUGIN_GUID.GetId(TemplateConstants.Sprite, "TrainersCenterVisitedSprite"), out var centerVisited);
                    TrainersCenterNode.SetCenterSprites(centerEnabled, centerDisabled, centerFrozen, centerVisited);
                    MercenaryHudController.InitializeData(cardRegister, spriteRegister);
                }
            );
            //MarkedTriggerHandler.Initialize();
            GoldTriggerHandler.Initialize();

            // Patch each class ONCE. An additional harmony.PatchAll() pass used
            // to register conflicting/stale path reward callbacks twice.
            if (!allPatchesInstalled)
            {
                allPatchesInstalled = true;
                int failures = ApplyPatches(new Harmony(MyPluginInfo.PLUGIN_GUID), typeof(Plugin).Assembly.GetTypes());
                if (failures == 0)
                    Logger.LogInfo("[TrainersPatches] Installed one Harmony pass; only TrainersChampionPathRewards may grant Level I companions.");
                else
                    Logger.LogError("[TrainersPatches] " + failures + " patch classes failed; inspect log.");
            }

            // Web damage/Root synchronization. Installed once with its own Harmony ID.
            TrainersWebRuntime.Install();
            TrainersFinalizedCombatRuntime.Install();
            TrainersCascade.Install();
            TrainersCreatureAudioFixed.Install(this);
            TrainersAlliedStarterMechanics.Install();
            TrainersEnemyAbilityExecutionGuard.Install();

        }

        static bool OnStatusEffectAddedToUnit(TriggerOnStatusAddedParams data, out QueueTriggerParams? triggerQueueData)
        {
            triggerQueueData = null;

            var saveManager = AllGameManagers.Instance?.GetSaveManager();
            var combatManager = AllGameManagers.Instance?.GetCombatManager();

            if (saveManager == null || saveManager.PreviewMode || combatManager == null)
                return false;

            if (data.Character == null || data.Character.PreviewMode || data.StatusEffectStack.Count <= 0)
                return false;

            if (data.StatusId != "hextrolls.plugin_mark")
                return false;

            var room = data.Character.GetCurrentRoom();
            if (room == null)
                return false;

            var triggerManager = Railend.GetContainer().GetInstance<IRegister<CharacterTriggerData.Trigger>>();
            string triggerId = MyPluginInfo.PLUGIN_GUID.GetId(TemplateConstants.CharacterTriggerEnum, "OnMarked");
            if (!triggerManager.TryGetValue(triggerId, out var onMarkedTrigger))
                return false;

            var friendlyUnits = new List<CharacterState>();
            room.AddCharactersToList(friendlyUnits, Team.Type.Monsters);

            foreach (var unit in friendlyUnits)
            {
                if (unit != null && unit.IsAlive) 
                {
                    combatManager.QueueTrigger(unit, onMarkedTrigger);
                }
            }

            return false;
        }
    }
}
