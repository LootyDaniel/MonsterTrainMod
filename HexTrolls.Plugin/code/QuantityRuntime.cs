using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using TrainworksReloaded.Base;
using TrainworksReloaded.Base.Extensions;
using TrainworksReloaded.Core;
using TrainworksReloaded.Core.Interfaces;
using UnityEngine;

namespace HexTrolls.Plugin.code
{
    internal static class QuantityRuntime
    {
        internal const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        internal static bool Owns(SaveManager save, string id)
        {
            if (save == null) return false;
            try {
                var registry = Railend.GetContainer().GetInstance<IRegister<RelicData>>();
                RelicData relic;
                if (registry == null || !registry.TryGetValue(MyPluginInfo.PLUGIN_GUID + "-RelicData-" + id, out relic))
                    if (registry == null || !registry.TryGetValue(MyPluginInfo.PLUGIN_GUID + "-Relic-" + id, out relic)) return false;
                foreach (var m in save.GetType().GetMethods(Flags))
                    if ((m.Name == "GetHasRelic" || m.Name == "HasRelic") && m.ReturnType == typeof(bool) && m.GetParameters().Length == 1) {
                        var p = m.GetParameters()[0].ParameterType;
                        object value = p.IsInstanceOfType(relic) ? (object)relic : p == typeof(string) ? relic.GetID() : null;
                        if (value != null && (bool)m.Invoke(save,new[]{value})) return true;
                    }
            } catch (Exception e) { Debug.LogWarning("[Quantity] relic lookup: "+e.Message); }
            return false;
        }
        internal static int CaptureThreshold(SaveManager save,int value) => Math.Max(1,value)*(Owns(save,"CaptureAmplifier")?2:1);
        internal static CardState SavedCard(SaveManager save, CardState card)
        {
            if (save == null || card == null || save.GetDeckState() == null) return null;
            var matches = save.GetDeckState().Where(c => c != null && (ReferenceEquals(c,card) || c.GetID() == card.GetID())).ToList();
            return matches.Count == 1 ? matches[0] : null;
        }
        internal static CardState PlayedCard(CardEffectParams args)
        {
            if (args == null) return null;
            foreach (string name in new[]{"playedCard","cardState","sourceCard","selfCard","card"}) {
                var t=args.GetType();
                var field=t.GetField(name,Flags);
                if(field != null && field.GetValue(args) is CardState card) return card;
                var prop=t.GetProperty(name,Flags);
                if(prop != null && prop.GetIndexParameters().Length==0 && prop.GetValue(args) is CardState c) return c;
            }
            return null;
        }
        internal static CardUpgradeState Marker(string name)
        {
            var registry=Railend.GetContainer().GetInstance<IRegister<CardUpgradeData>>();
            CardUpgradeData data;
            if(registry==null || !registry.TryGetValue(MyPluginInfo.PLUGIN_GUID+"-Upgrade-"+name,out data)) return null;
            var state=new CardUpgradeState();
            state.Setup(data,false,false);
            return state;
        }
        internal static int Count(CardState card, string name)
        {
            var marker=Marker(name);
            var list=card?.GetCardStateModifiers()?.GetCardUpgrades();
            return marker==null || list==null ? 0 : list.Count(x=>x!=null && x.GetCardUpgradeDataId()==marker.GetCardUpgradeDataId());
        }
        internal static bool AddMarker(CardState card,string name)
        {
            var marker=Marker(name);
            var modifiers=card?.GetCardStateModifiers();
            if(marker==null || modifiers==null) return false;
            int before=Count(card,name);
            modifiers.AddUpgrade(marker);
            return Count(card,name)==before+1;
        }
        internal static int BaseQuantity(CardState card)
        {
            if(card==null) return 0;
            // Exact registered runtime data IDs; never match by display name.
            var registry=Railend.GetContainer().GetInstance<IRegister<CardData>>();
            if(registry==null) return 0;
            foreach(var entry in new[]{Tuple.Create("HealingPotionCard",3),Tuple.Create("GreaterHealthPotionCard",2),Tuple.Create("EliteHealthPotionCard",1),Tuple.Create("SetupConcussiveTrapCard",1),Tuple.Create("SetupBlastTrapCard",1),Tuple.Create("SetupAmbushTrapCard",1)}) {
                CardData data;
                if(registry.TryGetValue(MyPluginInfo.PLUGIN_GUID.GetId(TemplateConstants.Card,entry.Item1),out data) && data!=null && data.GetID()==card.GetCardDataID()) return entry.Item2;
            }
            return 0;
        }
        // Both the card trait and the use effect read the same saved-card markers.
        internal static int Remaining(CardState card, int baseQuantity)
        {
            if (card == null) return Math.Max(0, baseQuantity);
            var save = AllGameManagers.Instance?.GetSaveManager();
            var owner = SavedCard(save, card) ?? card;
            return RemainingForOwner(owner, baseQuantity);
        }
        internal static int RemainingForOwner(CardState owner, int baseQuantity)
            => Math.Max(0, baseQuantity + Count(owner, "QuantityBonusMarker") - Count(owner, "QuantitySpentMarker"));
        internal static void RefreshText(CardState card)
        {
            if (card == null) return;
            try { card.UpdateCardBodyText(); }
            catch (Exception e) { Debug.LogWarning("[Quantity] Card text refresh: " + e.Message); }
        }
        internal static IList Pile(object manager,string name)
        {
            if(manager==null) return null;
            var m=manager.GetType().GetMethod(name,Flags,null,new[]{typeof(bool)},null);
            return m==null?null:m.Invoke(manager,new object[]{false}) as IList;
        }
        // Wait until the normal card-play transition has placed the exact card in a pile.
        internal static IEnumerator AfterPlay(CardState played, bool purge, bool returnToHand)
        {
            for(int i=0;i<120;i++) {
                var cm=AllGameManagers.Instance?.GetCardManager();
                var discard=Pile(cm,"GetDiscardPile"); var hand=Pile(cm,"GetHand");
                if(discard!=null && hand!=null && discard.Contains(played)) {
                    if(purge || returnToHand) { discard.Remove(played); if(returnToHand && !purge && !hand.Contains(played)) hand.Add(played); }
                    yield break;
                }
                yield return null;
            }
        }
    }
    // Native card keyword, not a unit status. No consumption here; CardEffectQuantityUse
    // alone spends uses so tooltip refreshes, previews and trait queries are read-only.
    public sealed class CardTraitTrainersQuantity : CardTraitState
    {
        public override PropDescriptions CreateEditorInspectorDescriptions()=>new PropDescriptions();
        private int GetRemaining()
        {
            try { return QuantityRuntime.Remaining(GetCard(), GetParamInt()); }
            catch (Exception) { return Math.Max(0,GetParamInt()); } // Card preview before registry startup.
        }
        public override string GetCardText()
            => string.Format(LocalizeTraitKey("hextrolls.plugin_Quantity_CardText"), GetRemaining());
        public override string GetCardTooltipTitle()
            => LocalizeTraitKey("hextrolls.plugin_Quantity_TooltipTitle");
        public override string GetCardTooltipText()
            => string.Format("hextrolls.plugin_Quantity_TooltipText".Localize(), GetRemaining());
    }
    public sealed class CardEffectQuantityUse : CardEffectBase
    {
        public override bool CanPlayAfterBossDead => false;
        public override bool CanApplyInPreviewMode => false;
        public override PropDescriptions CreateEditorInspectorDescriptions()=>new PropDescriptions();
        public override bool TestEffect(CardEffectState state,CardEffectParams args,ICoreGameManagers managers)=>true;
        public override IEnumerator ApplyEffect(CardEffectState state,CardEffectParams args,ICoreGameManagers managers,ISystemManagers systems)
        {
            var save=managers?.GetSaveManager();
            if(save==null || save.PreviewMode) yield break;
            var played=QuantityRuntime.PlayedCard(args);
            if(played==null) { Debug.LogWarning("[Quantity] No exact played card; no mutation."); yield break; }
            var saved=QuantityRuntime.SavedCard(save,played);
            // Temporary battle cards have independent markers and are never purged from the run deck.
            var owner=saved??played;
            int baseQuantity = QuantityRuntime.BaseQuantity(played);
            if (baseQuantity <= 0) yield break; // Only Quantity cards (potions and Setup spells, never trap unit cards).
            int remaining=QuantityRuntime.RemainingForOwner(owner,baseQuantity);
            if(remaining<=0 || !QuantityRuntime.AddMarker(owner,"QuantitySpentMarker")) yield break;
            remaining=QuantityRuntime.RemainingForOwner(owner,baseQuantity);
            // A separate combat copy must still display the new count if the saved
            // card is purged. Copy only missing marker counts, never double-spend.
            if (!ReferenceEquals(owner,played)) {
                foreach (var markerName in new[]{"QuantityBonusMarker","QuantitySpentMarker"}) {
                    int missing=QuantityRuntime.Count(owner,markerName)-QuantityRuntime.Count(played,markerName);
                    for (int i=0;i<missing;i++) if (!QuantityRuntime.AddMarker(played,markerName)) break;
                }
            }
            QuantityRuntime.RefreshText(owner);
            if (!ReferenceEquals(owner,played)) QuantityRuntime.RefreshText(played);
            if(remaining==0 && saved!=null) save.RemoveCardFromDeck(saved);
            var watcher=UnityEngine.Object.FindObjectOfType<QuantityWatcher>();
            if(watcher!=null) watcher.StartCoroutine(QuantityRuntime.AfterPlay(played,remaining==0,remaining>0&&QuantityRuntime.Owns(save,"BundlePack")));
        }
    }
    public sealed class QuantityWatcher:MonoBehaviour {}
    [HarmonyPatch]
    internal static class MerchantEmblemPatch
    {
        static IEnumerable<MethodBase> TargetMethods()=>typeof(SaveManager).GetMethods(QuantityRuntime.Flags).Where(m=>m.Name=="AddCardToDeck" && m.ReturnType==typeof(CardState));
        static void Postfix(SaveManager __instance, CardState __result)
        {
            if(__instance==null || __instance.PreviewMode || __result==null || QuantityRuntime.BaseQuantity(__result)<=0) return;
            if(QuantityRuntime.Owns(__instance,"MerchantEmblem") && QuantityRuntime.Count(__result,"QuantityBonusMarker")==0)
                if (QuantityRuntime.AddMarker(__result,"QuantityBonusMarker")) QuantityRuntime.RefreshText(__result);
        }
    }
    public sealed class CardEffectBalancedGrabBag : CardEffectBase
    {
        public override bool CanPlayAfterBossDead=>false;
        public override bool CanApplyInPreviewMode=>false;
        public override PropDescriptions CreateEditorInspectorDescriptions()=>new PropDescriptions();
        public override IEnumerator ApplyEffect(CardEffectState state,CardEffectParams args,ICoreGameManagers managers,ISystemManagers systems)
        {
            var save=managers?.GetSaveManager();
            if(save==null||save.PreviewMode) yield break;
            var registry=Railend.GetContainer().GetInstance<IRegister<CardData>>();
            CardData helper;
            if(registry==null||!registry.TryGetValue(MyPluginInfo.PLUGIN_GUID.GetId(TemplateConstants.Card,"GrabBagInternalRewards"),out helper)||helper==null) yield break;
            var effects=helper.GetEffects();
            if(effects==null||effects.Count!=4) yield break;
            int index=UnityEngine.Random.Range(0,2)==0?UnityEngine.Random.Range(0,3):3;
            var nativeState=new CardEffectState();
            nativeState.Setup(effects[index],null);
            var effect=nativeState.GetCardEffect();
            if(effect!=null && effect.TestEffect(nativeState,args,managers)) yield return effect.ApplyEffect(nativeState,args,managers,systems);
        }
    }
}
