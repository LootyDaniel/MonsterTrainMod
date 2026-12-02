using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using TrainworksReloaded.Base;
using TrainworksReloaded.Core;
using TrainworksReloaded.Core.Interfaces;

namespace HexTrolls.Plugin.code
{
    public sealed class TrainersWispStarterWatcher : MonoBehaviour
    {
        private float next;
        private bool warned;
        private string lastStage;
        private string lastDeckSignature;
        private readonly HashSet<string> diagnosticMessages = new HashSet<string>();
        private void Stage(string stage)
        {
            if (lastStage == stage) return;
            lastStage = stage;
            global::HexTrolls.Plugin.Plugin.Logger.LogInfo("[TrainersWispsDiag] " + stage);
        }
        private void Once(string message)
        {
            if (diagnosticMessages.Add(message)) global::HexTrolls.Plugin.Plugin.Logger.LogInfo("[TrainersWispsDiag] " + message);
        }
        private void OnEnable() { global::HexTrolls.Plugin.Plugin.Logger.LogInfo("[TrainersWispsDiag] Watcher enabled."); }
        private void OnDisable() { global::HexTrolls.Plugin.Plugin.Logger.LogInfo("[TrainersWispsDiag] Watcher disabled."); }

        private void Update() { Tick(); }

        internal void Tick()
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + .5f;
            try
            {
                var game = AllGameManagers.Instance;
                var save = game?.GetSaveManager();
                if (save == null) { Stage("Waiting: SaveManager unavailable."); return; }
                if (save.PreviewMode) { Stage("Waiting: SaveManager is in preview mode."); return; }
                if (game.GetCombatManager()?.GetIsRunningCombat() == true) { Stage("Waiting: combat is active."); return; }
                bool owns = TrainersRosterProtocol.OwnsArtifact(save, out bool inspected);
                if (!owns || !inspected) { Stage("Waiting: Roster Protocol ownership=" + owns + "; inspected=" + inspected); return; }
                var deck = save.GetDeckState();
                if (deck == null) { Stage("Waiting: run deck unavailable."); return; }
                var c = Railend.GetContainer();
                if (c == null) { Stage("Waiting: Trainworks container unavailable."); return; }
                var cards = c.GetInstance<IRegister<CardData>>();
                var upgrades = c.GetInstance<IRegister<CardUpgradeData>>();
                if (cards == null || upgrades == null) { Stage("Waiting: card or upgrade registry unavailable."); return; }
                Stage("Ready: inspecting run deck.");
                var signature = string.Join(", ", deck.Where(x => x != null).Select(x => x.GetAssetName() ?? "<unnamed>").GroupBy(x => x).OrderBy(x => x.Key, StringComparer.Ordinal).Select(x => x.Key + " x" + x.Count()));
                if (signature != lastDeckSignature)
                {
                    lastDeckSignature = signature;
                    global::HexTrolls.Plugin.Plugin.Logger.LogInfo("[TrainersWispsDiag] Deck count=" + deck.Count + "; assets=" + signature);
                }
                for (int i = 0; i < deck.Count; ++i)
                {
                    var old = deck[i];
                    if (old == null || old.IsChampionCard()) continue;
                    string asset = old.GetAssetName();
                    string kind = asset == "TrainStewardShield" ? "Shield" : asset == "TrainStewardSpear" ? "Spear" : null;
                    if (kind == null) continue;
                    string key = "TrainersPocketMon" + kind + "WispForm1";
                    if (!cards.TryGetValue(MyPluginInfo.PLUGIN_GUID + "-Card-" + key + "Card", out var data) || data == null ||
                        !upgrades.TryGetValue(MyPluginInfo.PLUGIN_GUID + "-Upgrade-" + key + "LevelStatBonus", out var bonus) || bonus == null ||
                        !upgrades.TryGetValue(MyPluginInfo.PLUGIN_GUID + "-Upgrade-TrainersLevelBaseMarker", out var marker) || marker == null) { Once("Missing registered replacement card/upgrade for " + key); continue; }
                    var replacement = new CardState(data, save, false, false);
                    replacement.RefetchAssets(data);
                    var mods = replacement.GetCardStateModifiers();
                    var list = mods.GetCardUpgrades() as IList<CardUpgradeState>;
                    if (list == null) { Once("Replacement upgrade list unavailable for " + key); continue; }
                    var baseState = new CardUpgradeState(); baseState.Setup(marker, false, false);
                    var levelState = new CardUpgradeState(); levelState.Setup(bonus, false, false);
                    // Preserve any pre-existing non-progression upgrades on the Steward.
                    var oldMods = old.GetCardStateModifiers()?.GetCardUpgrades();
                    if (oldMods != null)
                        foreach (var u in oldMods.ToList())
                            if (u != null && !TrainersWispFusion.IsIdentityUpgrade(u)) mods.AddUpgrade(u);
                    if (!list.Any(u => u != null && u.GetCardUpgradeDataId() == baseState.GetCardUpgradeDataId())) mods.AddUpgrade(baseState);
                    for (int n = list.Count(u => u != null && u.GetCardUpgradeDataId() == levelState.GetCardUpgradeDataId()); n < 3; ++n)
                    { var up = new CardUpgradeState(); up.Setup(bonus, false, false); mods.AddUpgrade(up); }
                    if (list.Count(u => u != null && u.GetCardUpgradeDataId() == baseState.GetCardUpgradeDataId()) != 1 ||
                        list.Count(u => u != null && u.GetCardUpgradeDataId() == levelState.GetCardUpgradeDataId()) != 3) { Once("Replacement Level 4 verification failed for " + key); continue; }
                    replacement.UpdateCardBodyText();
                    deck[i] = replacement;
                    HexTrolls.Plugin.Plugin.Logger.LogInfo("[TrainersWisps] Replaced " + asset + " with Level 4 " + kind + " Wisp.");
                }
            }
            catch (Exception ex)
            {
                if (!warned) { warned = true; HexTrolls.Plugin.Plugin.Logger.LogWarning("[TrainersWisps] Starter replacement not ready: " + ex); }
            }
        }
    }
}
