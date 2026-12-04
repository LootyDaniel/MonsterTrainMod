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
        private static GameObject trainersRuntimeHost;
        private static bool trainersRuntimeReady;
        private static int trainersRuntimeFrame = -1;
        private static bool trainersRuntimeWarned;

        // Only create the host once the game has finalized Trainworks data.
        // The Conductor HUD also calls this from its existing live LateUpdate,
        // so startup/scene teardown cannot permanently disable these systems.
        internal static void EnsureTrainersRuntime(bool tick = true)
        {
            if (!trainersRuntimeReady || trainersRuntimeFrame == Time.frameCount) return;
            trainersRuntimeFrame = Time.frameCount;
            try
            {
                if (trainersRuntimeHost == null)
                {
                    trainersRuntimeHost = new GameObject("TrainersRuntimeWatchers");
                    UnityEngine.Object.DontDestroyOnLoad(trainersRuntimeHost);
                    Logger.LogInfo("[TrainersRuntime] R06 late runtime host created.");
                }
                if (!trainersRuntimeHost.activeSelf)
                {
                    trainersRuntimeHost.SetActive(true);
                    Logger.LogInfo("[TrainersRuntime] R06 reactivated runtime host from live game callback.");
                }
                EnsureWatcher<TrainersRosterProtocolBehaviour>();
                EnsureWatcher<QuantityWatcher>();
                var wisps = EnsureWatcher<TrainersWispStarterWatcher>();
                EnsureWatcher<TrainersAlliedStarterWatcher>();
                EnsureWatcher<TrainersAlliedWaxWatcher>();
                EnsureWatcher<TrainersEnemyAbilityLockWatcher>();
                EnsureWatcher<TrainersVfxExport>();
                // R08: VFX are finalized by Trainworks from JSON, no runtime mutation.
                // The original Update methods remain; their time guards prevent
                // duplicate work. These calls also run from the proven live HUD.
                if (tick)
                {
                    wisps.Tick();

                }
            }
            catch (Exception ex)
            {
                if (!trainersRuntimeWarned)
                {
                    trainersRuntimeWarned = true;
                    Logger.LogWarning("[TrainersRuntime] R06 runtime recovery pending: " + ex);
                }
            }
        }

        private static T EnsureWatcher<T>() where T : MonoBehaviour
        {
            var watcher = trainersRuntimeHost.GetComponent<T>();
            if (watcher == null) watcher = trainersRuntimeHost.AddComponent<T>();
            if (!watcher.enabled) watcher.enabled = true;
            return watcher;
        }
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
                        "json/nodes/TrainersTradingCenter.json",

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
                        "json/clan/TrainersVfxR08.json",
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
                {
                    c.Collection.Append<IFactory<MapNodeData>, TrainersCenterNode.Factory>(Lifestyle.Singleton);
                    c.Collection.Append<IFactory<MapNodeData>, TrainersCenterNode.TradingFactory>(Lifestyle.Singleton);
                });
            Railend.ConfigurePostAction(
                c =>
                {
                    var nodeRegister = c.GetInstance<IRegister<MapNodeData>>();
                    if (nodeRegister.TryGetValue(MyPluginInfo.PLUGIN_GUID.GetId("MapNode", "TrainersCenter"), out var center))
                        TrainersCenterNode.Template = center as TrainersCenterNode;
                    if (TrainersCenterNode.Template == null)
                        Logger.LogError("[TrainerCenter] Custom map node failed to register; Banner replacement disabled.");

                    if (nodeRegister.TryGetValue(MyPluginInfo.PLUGIN_GUID.GetId("MapNode", "TrainersTradingCenter"), out var trading))
                        TrainersCenterNode.TradingTemplate = trading as TrainersCenterNode;
                    if (TrainersCenterNode.TradingTemplate == null)
                        Logger.LogWarning("[TradingCenter] Node registration failed; retaining Trainer Centers.");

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
                    spriteRegister.TryGetValue(MyPluginInfo.PLUGIN_GUID.GetId(TemplateConstants.Sprite, "TrainersTradingCenterMapSprite"), out var tradeEnabled);
                    spriteRegister.TryGetValue(MyPluginInfo.PLUGIN_GUID.GetId(TemplateConstants.Sprite, "TrainersTradingCenterInactiveSprite"), out var tradeDisabled);
                    spriteRegister.TryGetValue(MyPluginInfo.PLUGIN_GUID.GetId(TemplateConstants.Sprite, "TrainersTradingCenterFrozenSprite"), out var tradeFrozen);
                    spriteRegister.TryGetValue(MyPluginInfo.PLUGIN_GUID.GetId(TemplateConstants.Sprite, "TrainersTradingCenterVisitedSprite"), out var tradeVisited);
                    TrainersCenterNode.SetTradingSprites(tradeEnabled, tradeDisabled, tradeFrozen, tradeVisited);
                    MercenaryHudController.InitializeData(cardRegister, spriteRegister);
                    trainersRuntimeReady = true;
                    // Create only after registration. The live HUD will retry/recover if necessary.
                    Logger.LogInfo("[TrainersRuntime] R08 Trainworks post-finalizer ready; live HUD recovery enabled; direct JSON VFX active.");
                    EnsureTrainersRuntime(false);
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
            TrainersAudioRuntime.Install();
            TrainersCascade.Install();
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
