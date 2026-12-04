using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using TrainworksReloaded.Base;
using TrainworksReloaded.Core;
using TrainworksReloaded.Core.Interfaces;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace HexTrolls.Plugin.code
{
    // Standalone modal. Native map branch and reward Location remain unchanged.
    // All selection and exchange identity is by exact permanent CardState reference.
    public sealed class TrainersTradingCenter : MonoBehaviour
    {
        private sealed class Entry
        {
            public CardState Card;
            // Stock retains its registered template; the detached CardState is only the preview.
            public CardData Template;
            public string FormCardId;
            public int Level;
            public bool Selected;
            public Image Background;
            public TextMeshProUGUI Label;
        }
        private static TrainersTradingCenter active;
        private SaveManager save;
        private string runId, visitKey;
        private Action<bool> completion;
        private readonly List<Entry> own = new(), stock = new();
        private TextMeshProUGUI balance;
        private Button confirm;
        private bool finished, busy;
        private static readonly Color Tile = new Color(.15f,.12f,.20f,1f);
        private static readonly Color Selected = new Color(.30f,.43f,.24f,1f);
        private static readonly Color Gold = new Color(.84f,.67f,.28f,1f);
        private static readonly int[] Counts = {4,5,6,6,7,8,8};
        private static readonly int[] MinLevels = {1,3,5,7,10,14,18};
        private static readonly int[] MaxLevels = {4,7,10,15,21,31,40};
        // Cumulative separate trader pools: basic lines early, more exotic lines later.
        // Gem-only forms are not synthesized by level; their normal evolution route remains meaningful.
        private static readonly string[][] Introduced = {
            new[] {"DragonMoth","Vampirant","Umbrabeak","Snapsaurus","Garhound","Teslasaurus","Frosset"},
            new[] {"Manshrimp","BloodWorm","Parriot"},
            new[] {"Hyena","Cuttlfish","Chameleon"},
            new[] {"Fireary","Leafshrew","Yeti","ForgeSnail"},
            new[] {"Jourmancoil","DragonWhelp","ShieldWisp","SpearWisp"},
            new[] {"Magmoth","GassyWhelp","BladeSpider"},
            new[] {"Chilload","FavoredImpling","Wax"}
        };
        // Do not use string.GetHashCode or the game's mutable RNG. The inventory
        // and slot assignment must survive saving, reloading and reopening.
        private static int StableSeed(string text)
        {
            unchecked { uint hash = 2166136261; foreach (char c in text ?? "") { hash ^= c; hash *= 16777619; } return (int)(hash & 0x7fffffff); }
        }
        internal static bool IsTradingSlot(RewardState.Location location, SaveManager save, MapNodeData original)
        {
            if (TrainersCenterNode.TradingTemplate == null || save == null) return false;
            string key = TrainersCenterNode.VisitKey(location), run = save.GetRunId();
            if (key == null || string.IsNullOrEmpty(run) || original == null) return false;
            // The native branch lists can share a Banner data object. Keep its
            // substitution consistent across branches at the same map distance,
            // so native shared-node extraction sees the same replacement type.
            // About one third of banner groups; no changes to route generation.
            return StableSeed(run + "|" + location.Distance + "|" + original.name + "|trade-slot-v1") % 3 == 0;
        }
        private static bool PrepareStock(SaveManager save, string key, int ring, List<Entry> result)
        {
            int index = Math.Max(0, Math.Min(6, ring-1));
            var rng = new System.Random(StableSeed(save.GetRunId()+"|"+key+"|trade-stock-v1"));
            var registry = Railend.GetContainer().GetInstance<IRegister<CardData>>();
            if (registry == null) return false;
            var families = Introduced.Take(index+1).SelectMany(x=>x).ToList();
            // Shuffle without replacement so a single visit has a varied inventory.
            for (int i=families.Count-1;i>0;i--) { int j=rng.Next(i+1); string tmp=families[i]; families[i]=families[j]; families[j]=tmp; }
            foreach (string family in families)
            {
                if (result.Count >= Counts[index]) break;
                int level = rng.Next(MinLevels[index],MaxLevels[index]+1);
                var form = TrainersPocketMonCatalog.AllForms.FirstOrDefault(f=>f.Line==family && f.Stage==1);
                if (form == null) continue;
                while (form.EvolveLevel>0 && level>=form.EvolveLevel && !string.IsNullOrEmpty(form.NextCardId))
                {
                    if (!TrainersPocketMonCatalog.TryFind(form.NextCardId, out var next)) break;
                    form=next;
                }
                if (!registry.TryGetValue(MyPluginInfo.PLUGIN_GUID+"-Card-"+form.CardId,out var data) || data==null) continue;
                // Preview and eventual receipt are the same detached instance. No
                // AddCardToDeck calls occur just by visiting the trading screen.
                var card = new CardState(data,save,false,false);
                card.RefetchAssets(data);
                if (!TrainersNativeRosterController.Eligible(card) || !CardEffectTrainersGainExp.TryInitializeTradeCard(card,form.CardId,level)) continue;
                result.Add(new Entry{Card=card,Template=data,FormCardId=form.CardId,Level=level});
            }
            return result.Count==Counts[index];
        }
        internal static bool Open(RewardState.Location location, SaveManager save, Action<bool> callback)
        {
            if (active != null || save == null || save.PreviewMode || EventSystem.current == null) return false;
            string key=TrainersCenterNode.VisitKey(location);
            var anchor=TrainersCenterNode.Anchor(save);
            if (key==null || anchor==null || QuantityRuntime.Count(anchor,key)!=0 || string.IsNullOrEmpty(save.GetRunId())) return false;
            TrainersNativeRosterController.ClosePicker();
            var root = new GameObject("TrainersTradingCenter",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            var modal = root.AddComponent<TrainersTradingCenter>();
            active=modal;
            modal.save=save; modal.runId=save.GetRunId(); modal.visitKey=key;
            try
            {
                var deck=save.GetDeckState();
                if (deck==null) throw new InvalidOperationException("No run deck.");
                foreach (var card in deck)
                {
                    if (!TrainersNativeRosterController.Eligible(card)) continue;
                    if (modal.own.Any(e=>ReferenceEquals(e.Card,card))) throw new InvalidOperationException("Repeated exact CardState reference.");
                    if (!CardEffectTrainersGainExp.TryReadSavedLevel(card,out int level)) throw new InvalidOperationException("Cannot read PocketMon Level.");
                    modal.own.Add(new Entry{Card=card,Level=level});
                }
                if (!PrepareStock(save,key,location.Distance+1,modal.stock)) throw new InvalidOperationException("Could not construct complete trader inventory.");
                modal.Build(location.Distance+1);
                modal.completion=callback;
                Plugin.Logger.LogInfo($"[TradingCenter] Ring {location.Distance+1}: {modal.stock.Count} offers, {modal.own.Count} eligible deck copies.");
                return true;
            }
            catch (Exception ex)
            {
                Plugin.Logger.LogError("[TradingCenter] Open failed: "+ex);
                modal.finished=true; active=null; root.SetActive(false); Destroy(root); return false;
            }
        }
        private static RectTransform Rect(Transform parent,string name,float x,float y,float w,float h)
        {
            var obj=new GameObject(name,typeof(RectTransform)); obj.transform.SetParent(parent,false);
            var r=obj.GetComponent<RectTransform>(); r.anchorMin=r.anchorMax=new Vector2(0,1); r.pivot=new Vector2(0,1);
            r.anchoredPosition=new Vector2(x,-y); r.sizeDelta=new Vector2(w,h); return r;
        }
        private static TextMeshProUGUI Text(Transform parent,string text,float x,float y,float w,float h,float size)
        {
            var r=Rect(parent,"Label",x,y,w,h); var t=r.gameObject.AddComponent<TextMeshProUGUI>();
            t.text=text; t.fontSize=size; t.color=Color.white; t.alignment=TextAlignmentOptions.Center;
            t.raycastTarget=false; t.enableWordWrapping=true; return t;
        }
        private static Image Background(RectTransform r,Color color,bool raycast=true)
        { var img=r.gameObject.AddComponent<Image>(); img.color=color; img.raycastTarget=raycast; return img; }
        private static Button MakeButton(Transform p,string label,float x,float y,float w,float h,Color color,Action click)
        {
            var r=Rect(p,"Button_"+label,x,y,w,h); var img=Background(r,color);
            var b=r.gameObject.AddComponent<Button>(); b.targetGraphic=img; b.onClick.AddListener(()=>click());
            Text(r,label,0,0,w,h,24); return b;
        }
        private void Build(int ring)
        {
            var canvas=GetComponent<Canvas>(); canvas.renderMode=RenderMode.ScreenSpaceOverlay; canvas.sortingOrder=30000;
            var scaler=GetComponent<CanvasScaler>(); scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1600,900); scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            var overlay=Rect(transform,"InputBlocker",0,0,0,0); overlay.anchorMin=Vector2.zero; overlay.anchorMax=Vector2.one;
            overlay.offsetMin=overlay.offsetMax=Vector2.zero; Background(overlay,new Color(0,0,0,.82f));
            var panel=Rect(overlay,"TradingPanel",0,0,1500,850); panel.anchorMin=panel.anchorMax=panel.pivot=new Vector2(.5f,.5f);
            panel.anchoredPosition=Vector2.zero; Background(panel,new Color(.075f,.06f,.11f,1));
            var outline=panel.gameObject.AddComponent<Outline>(); outline.effectColor=Gold; outline.effectDistance=new Vector2(2,-2);
            Text(panel,"TRADING CENTER  •  RING "+ring,20,10,1460,52,38).color=Gold;
            Text(panel,"Select any number of PocketMon on each side. Their combined Levels must match exactly.",20,64,1460,35,23);
            Text(panel,"YOUR POCKETMON  /  OFFER",20,108,715,40,28);
            Text(panel,"TRADER'S POCKETMON  /  REQUEST",765,108,715,40,28);
            Background(Rect(panel,"Divider",748,105,4,602),Gold,false);
            var prefab=TrainersNativeRosterController.FindVanillaDeckCardPrefab();
            BuildSide(panel,own,20,prefab); BuildSide(panel,stock,765,prefab);
            balance=Text(panel,"",20,710,1460,52,28);
            MakeButton(panel,"Leave",25,775,230,55,new Color(.39f,.17f,.23f,1),()=>Close(false));
            MakeButton(panel,"Clear selection",275,775,270,55,new Color(.25f,.19f,.34f,1),()=>{if(busy||finished)return;foreach(var e in own.Concat(stock)){e.Selected=false;UpdateTile(e);}UpdateBalance();});
            confirm=MakeButton(panel,"Confirm trade",1060,775,415,55,new Color(.26f,.44f,.22f,1),Commit);
            UpdateBalance();
        }
        private void BuildSide(RectTransform panel,List<Entry> entries,float x,CardUI prefab)
        {
            var viewport=Rect(panel,"ScrollViewport",x,153,715,550); Background(viewport,new Color(.10f,.08f,.15f,1));
            viewport.gameObject.AddComponent<RectMask2D>(); var scroll=viewport.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal=false; scroll.vertical=true; scroll.movementType=ScrollRect.MovementType.Clamped; scroll.viewport=viewport; scroll.scrollSensitivity=35;
            const int cols=3; const float w=225,h=300,gap=9;
            var content=Rect(viewport,"Cards",0,0,715,Mathf.Max(550,((entries.Count+cols-1)/cols)*(h+gap)+12)); scroll.content=content;
            if(entries.Count==0) Text(content,"No eligible PocketMon in this deck.",10,30,695,80,26);
            for(int i=0;i<entries.Count;i++)
            {
                Entry e=entries[i]; var tile=Rect(content,"PocketMon_"+i,10+(i%cols)*(w+gap),8+(i/cols)*(h+gap),w,h);
                e.Background=Background(tile,Tile); var button=tile.gameObject.AddComponent<Button>(); button.targetGraphic=e.Background;
                if(prefab!=null)
                {
                    CardUI cardUI=null;
                    try
                    {
                        cardUI=Instantiate(prefab,tile,false); cardUI.gameObject.SetActive(true);
                        var r=(RectTransform)cardUI.transform; r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(0,14);
                        float rw=Mathf.Max(1,Mathf.Max(Mathf.Abs(r.rect.width),Mathf.Abs(r.sizeDelta.x))),rh=Mathf.Max(1,Mathf.Max(Mathf.Abs(r.rect.height),Mathf.Abs(r.sizeDelta.y)));
                        float scale=Mathf.Min(207/rw,258/rh); if(scale>2 || scale<=0)scale=.75f;r.localScale=new Vector3(scale,scale,1);
                        cardUI.SetCardVisibleAndInteractable(true,null); TrainersNativeRosterController.SetPickerCardUiState(cardUI);
                        cardUI.ApplyStateToUI(e.Card,null,null,null,null,save,save.GetMastery(e.Card),true,false,null,null,null);
                        foreach(var graphic in cardUI.GetComponentsInChildren<Graphic>(true))graphic.raycastTarget=false;
                        foreach(var group in cardUI.GetComponentsInChildren<CanvasGroup>(true))group.blocksRaycasts=false;
                    }
                    catch(Exception ex){if(cardUI!=null){cardUI.gameObject.SetActive(false);Destroy(cardUI.gameObject);} Plugin.Logger.LogWarning("[TradingCenter] Native card render fallback: "+ex.Message); Text(tile,TrainersNativeRosterController.DisplayName(e.Card),8,70,w-16,110,24);}
                }
                else Text(tile,TrainersNativeRosterController.DisplayName(e.Card),8,70,w-16,110,24);
                e.Label=Text(tile,"",3,h-40,w-6,36,19); UpdateTile(e);
                button.onClick.AddListener(()=>{if(busy||finished)return;e.Selected=!e.Selected;UpdateTile(e);UpdateBalance();});
            }
            scroll.verticalNormalizedPosition=1;
        }
        private static void UpdateTile(Entry e)
        {
            if(e.Background!=null)e.Background.color=e.Selected?Selected:Tile;
            int slot=TrainersNativeRosterController.SlotOf(e.Card);
            if(e.Label!=null)e.Label.text=(e.Selected?"✓  ":"")+"Lv. "+e.Level+(slot>=0?"  •  Slot "+(slot+1):"");
        }
        private long Offered=>own.Where(e=>e.Selected).Sum(e=>(long)e.Level);
        private long Requested=>stock.Where(e=>e.Selected).Sum(e=>(long)e.Level);
        private void UpdateBalance()
        {
            long a=Offered,b=Requested; bool valid=a>0&&a==b&&!busy&&!finished;
            balance.text=$"OFFERED: {a} LEVELS     ⇄     REQUESTED: {b} LEVELS     |     "+(valid?"BALANCED":a==b?"Select PocketMon":a<b?$"Offer {b-a} more":$"Request {a-b} more");
            balance.color=valid?new Color(.51f,.88f,.40f):Color.white; confirm.interactable=valid;
        }
        private bool SameRun()=>save!=null&&!save.PreviewMode&&AllGameManagers.Instance?.GetSaveManager()==save&&save.GetRunId()==runId;
        private void Commit()
        {
            if(busy||finished||Offered<=0||Offered!=Requested||!SameRun())return;
            busy=true; UpdateBalance();
            var selectedOwn=own.Where(e=>e.Selected).ToList(); var selectedStock=stock.Where(e=>e.Selected).ToList();
            var deck=save.GetDeckState(); var anchor=TrainersCenterNode.Anchor(save);
            var upgrades=anchor?.GetCardStateModifiers()?.GetCardUpgrades() as IList<CardUpgradeState>;
            List<CardState> before=null; List<CardUpgradeState> beforeUpgrades=null; bool mutated=false, committed=false;
            var received=new List<CardState>();
            try
            {
                if(deck==null||upgrades==null||upgrades.IsReadOnly||QuantityRuntime.Count(anchor,visitKey)!=0)throw new InvalidOperationException("Trade already claimed or save unavailable.");
                foreach(var e in selectedOwn)
                    if(deck.Count(c=>ReferenceEquals(c,e.Card))!=1||!TrainersNativeRosterController.Eligible(e.Card)||!CardEffectTrainersGainExp.TryReadSavedLevel(e.Card,out int level)||level!=e.Level)
                        throw new InvalidOperationException("An offered PocketMon changed. Reopen the node.");
                foreach(var e in selectedStock)
                    if(e.Template==null||string.IsNullOrEmpty(e.FormCardId)||e.Template.GetID()!=e.Card.GetCardDataID()||deck.Any(c=>ReferenceEquals(c,e.Card))||!TrainersNativeRosterController.Eligible(e.Card)||!CardEffectTrainersGainExp.TryReadSavedLevel(e.Card,out int level)||level!=e.Level)
                        throw new InvalidOperationException("Requested PocketMon invalid.");
                before=new List<CardState>(deck);beforeUpgrades=new List<CardUpgradeState>(upgrades);mutated=true;
                // Use native deck operations rather than editing the live list directly.
                // The final native addition must happen AFTER the offered cards have
                // been removed, so notifyDeckCount observes the actual final deck size.
                // Keep detached previews out of the saved deck; initialize the returned
                // native instance with the same advertised form, Level and zero EXP.
                foreach(var e in selectedOwn)
                {
                    save.RemoveCardFromDeck(e.Card);
                    if(save.GetDeckState().Any(c=>ReferenceEquals(c,e.Card)))
                        throw new InvalidOperationException("Native deck removal failed.");
                }
                foreach(var e in selectedStock)
                {
                    var prior=new List<CardState>(save.GetDeckState());
                    var added=save.AddCardToDeck(e.Template,(CardStateModifiers)null,
                        false,0,false,false,true,false,true); // notifyDeckCount
                    var current=save.GetDeckState();
                    if(added==null||current==null||prior.Any(c=>ReferenceEquals(c,added))||
                        current.Count!=prior.Count+1||current.Count(c=>ReferenceEquals(c,added))!=1||
                        added.GetCardDataID()!=e.Card.GetCardDataID()||!TrainersNativeRosterController.Eligible(added))
                        throw new InvalidOperationException("Native deck addition failed.");
                    if(!CardEffectTrainersGainExp.TryInitializeTradeCard(added,e.FormCardId,e.Level))
                        throw new InvalidOperationException("Received PocketMon Level/EXP initialization failed.");
                    received.Add(added);
                }
                if(!QuantityRuntime.AddMarker(anchor,visitKey)||QuantityRuntime.Count(anchor,visitKey)!=1)throw new InvalidOperationException("Visit marker failed.");
                anchor.UpdateCardBodyText();
                var check=save.GetDeckState();
                if(check==null||check.Count!=before.Count-selectedOwn.Count+selectedStock.Count||
                    selectedOwn.Any(e=>check.Any(c=>ReferenceEquals(c,e.Card)))||
                    before.Where(c=>!selectedOwn.Any(e=>ReferenceEquals(c,e.Card))).Any(c=>check.Count(x=>ReferenceEquals(x,c))!=1)||
                    received.Count!=selectedStock.Count||received.Any(c=>check.Count(x=>ReferenceEquals(x,c))!=1)||
                    received.Where((c,i)=>!CardEffectTrainersGainExp.TryReadSavedLevel(c,out int level)||level!=selectedStock[i].Level).Any())
                    throw new InvalidOperationException("Permanent deck validation failed.");
                save.Save(true,false); committed=true;
                Plugin.Logger.LogInfo($"[TradingCenter] Committed {selectedOwn.Count} for {selectedStock.Count} at equal level sum {Offered}. Deck count {before.Count} -> {check.Count}; native deck count notification enabled.");
            }
            catch(Exception ex)
            {
                Plugin.Logger.LogError("[TradingCenter] Trade failed: "+ex);
                if(mutated&&!committed)try
                {
                    var restore=save.GetDeckState();
                    // Restore exact original instances and ordering, not fresh cards.
                    restore.Clear();restore.AddRange(before);
                    upgrades.Clear();foreach(var u in beforeUpgrades)upgrades.Add(u);
                    anchor.UpdateCardBodyText();save.Save(true,false);
                    TrainersNativeRosterController.RefreshLabels();
                    Plugin.Logger.LogWarning("[TradingCenter] Original deck restored. Reload the run if the native deck counter is stale after rollback.");
                }catch(Exception rollback){Plugin.Logger.LogError("[TradingCenter] Rollback failed: "+rollback);}
                UpdateBalance(); confirm.interactable=false; balance.text="Trade failed — leave and reopen. See BepInEx log."; return;
            }
            try{TrainersNativeRosterController.RefreshLabels();}catch(Exception ex){Plugin.Logger.LogWarning("[TradingCenter] HUD refresh: "+ex.Message);}
            Close(true);
        }
        private void Update(){if(!finished&&!SameRun())Close(false);}
        private void Close(bool success)
        {
            if(finished)return;finished=true;active=null;var cb=completion;completion=null;
            gameObject.SetActive(false);Destroy(gameObject);cb?.Invoke(success);
        }
        private void OnDestroy(){if(!finished){finished=true;active=null;var cb=completion;completion=null;cb?.Invoke(false);}}
    }
}
