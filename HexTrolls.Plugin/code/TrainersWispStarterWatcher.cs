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
        private void Update()
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + .5f;
            try
            {
                var game = AllGameManagers.Instance;
                var save = game?.GetSaveManager();
                if (save == null || save.PreviewMode || game.GetCombatManager()?.GetIsRunningCombat() == true) return;
                if (!TrainersRosterProtocol.OwnsArtifact(save, out bool inspected) || !inspected) return;
                var deck = save.GetDeckState();
                if (deck == null) return;
                var c = Railend.GetContainer();
                if (c == null) return;
                var cards = c.GetInstance<IRegister<CardData>>();
                var upgrades = c.GetInstance<IRegister<CardUpgradeData>>();
                if (cards == null || upgrades == null) return;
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
                        !upgrades.TryGetValue(MyPluginInfo.PLUGIN_GUID + "-Upgrade-TrainersLevelBaseMarker", out var marker) || marker == null) continue;
                    var replacement = new CardState(data, save, false, false);
                    replacement.RefetchAssets(data);
                    var mods = replacement.GetCardStateModifiers();
                    var list = mods.GetCardUpgrades() as IList<CardUpgradeState>;
                    if (list == null) continue;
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
                        list.Count(u => u != null && u.GetCardUpgradeDataId() == levelState.GetCardUpgradeDataId()) != 3) continue;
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
