using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TrainworksReloaded.Base;
using TrainworksReloaded.Base.Extensions;
using TrainworksReloaded.Core;
using TrainworksReloaded.Core.Interfaces;

namespace HexTrolls.Plugin.code
{
    public sealed class CardEffectTrainersFuse : CardEffectBase
    {
        public override bool CanApplyInPreviewMode => false;
        public override PropDescriptions CreateEditorInspectorDescriptions() => new PropDescriptions();
        public override bool TestEffect(CardEffectState e, CardEffectParams a, ICoreGameManagers c) =>
            a?.selfTarget != null && a.selfTarget.IsAlive && a.selfTarget.GetTeamType() == Team.Type.Monsters && c?.GetSaveManager() != null && !c.GetSaveManager().PreviewMode;
        public override IEnumerator ApplyEffect(CardEffectState e, CardEffectParams a, ICoreGameManagers c, ISystemManagers s)
        {
            if (!TestEffect(e,a,c)) yield break;
            yield return TrainersWispFusion.Fuse(e,a,c,s);
        }
    }

    // A real card trait supplies the visible keyword and native hover tooltip.
    // The existing statuses still provide the battlefield keyword tooltip.
    public sealed class CardTraitTrainersFuse : CardTraitState
    {
        public override PropDescriptions CreateEditorInspectorDescriptions() => new PropDescriptions();
        private string Partner => (GetParamInt() == 1 ? "hextrolls.plugin_Fuse_Spear" : "hextrolls.plugin_Fuse_Shield").Localize();
        public override string GetCardText() => string.Format(LocalizeTraitKey("hextrolls.plugin_Fuse_CardText"), Partner);
        public override string GetCardTooltipTitle() => LocalizeTraitKey("hextrolls.plugin_Fuse_TooltipTitle");
        public override string GetCardTooltipText() => string.Format("hextrolls.plugin_Fuse_TooltipText".Localize(), Partner);
    }

    internal static class TrainersWispFusion
    {
        private const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        private const string Level = "hextrolls.plugin_level";
        private const string Exp = "hextrolls.plugin_exp";
        private static bool busy;
        internal static bool FusionInProgress => busy;
        private static int cleanupGeneration = -1;
        internal static bool HandCleanupBusy => busy || cleanupGeneration == TrainersNativeRosterController.BattleGeneration;
        private static readonly MethodInfo Clone = typeof(object).GetMethod("MemberwiseClone", Flags);
        private static void Warn(string message) => HexTrolls.Plugin.Plugin.Logger.LogWarning("[TrainersFuse] " + message);
        private static bool RegisteredIdentity(CardUpgradeState u, bool includeLevel)
        {
            var registry=Railend.GetContainer()?.GetInstance<IRegister<CardUpgradeData>>();
            if(registry==null || u==null) return false;
            var keys=new List<string>{"TrainersLevelBaseMarker"};
            for(int i=1;i<=6;i++) keys.Add("TrainersRosterSlot"+i.ToString("D2"));
            for(int i=0;i<20;i++) keys.Add("TrainersEXPBit"+i.ToString("D2"));
            if(includeLevel) keys.AddRange(new[]{"TrainersPocketMonShieldWispForm1LevelStatBonus","TrainersPocketMonSpearWispForm1LevelStatBonus","TrainersStarterLevelStatBonus","TrainersBannerLevelStatBonus","TrainersVeteranLevelStatBonus","TrainersCenterGenericLevelBonus"});
            foreach(var key in keys)
            {
                if(!registry.TryGetValue(MyPluginInfo.PLUGIN_GUID+"-Upgrade-"+key,out var data)||data==null) continue;
                var probe=new CardUpgradeState(); probe.Setup(data,false,false);
                if(probe.GetCardUpgradeDataId()==u.GetCardUpgradeDataId()) return true;
            }
            return false;
        }
        internal static bool IsIdentityUpgrade(CardUpgradeState u)
        {
            string id = u?.GetCardUpgradeDataId() ?? "";
            return RegisteredIdentity(u,true) || id.IndexOf("TrainersRosterSlot", StringComparison.OrdinalIgnoreCase)>=0 ||
                id.IndexOf("TrainersLevelBaseMarker", StringComparison.OrdinalIgnoreCase)>=0 ||
                id.IndexOf("LevelStatBonus", StringComparison.OrdinalIgnoreCase)>=0 ||
                id.IndexOf("TrainersEXPBit", StringComparison.OrdinalIgnoreCase)>=0 ||
                id.IndexOf("TrainersCenterVisit", StringComparison.OrdinalIgnoreCase)>=0;
        }
        private static bool IsFusionIdentity(string id) => id == Level || id == Exp || id == "hextrolls.plugin_roster_slot" || id == "hextrolls.plugin_evolve" ||
            id.StartsWith("hextrolls.plugin_fuse_", StringComparison.OrdinalIgnoreCase) ||
            id.StartsWith("hextrolls.plugin_trainer_type_", StringComparison.OrdinalIgnoreCase) ||
            id.StartsWith("hextrolls.plugin_trainer_damage_", StringComparison.OrdinalIgnoreCase) || id == "unit_grafted_equipment";
        private static void ReadStatuses(CharacterState source, Dictionary<string,int> result)
        {
            var statuses = new List<CharacterState.StatusEffectStack>();
            source.GetStatusEffects(ref statuses);
            foreach (var st in statuses)
            {
                string id = st.State?.GetStatusId();
                if (String.IsNullOrEmpty(id) || IsFusionIdentity(id)) continue;
                int n = source.GetStatusEffectStacks(id);
                if (n > 0) result[id] = (result.TryGetValue(id, out int old) ? old : 0) + n;
            }
        }
        private static bool InRoom(RoomState room, CharacterState unit)
        {
            var list = new List<CharacterState>(); room.AddCharactersToList(list, Team.Type.Monsters);
            return list.Contains(unit);
        }
        // Build a fresh native effect state AND a fresh targeting context for
        // each removal. Reusing the on-spawn effect/args can retain its self target,
        // counter and played-card context (the first Wisp, not its partner).
        private static bool SetMember(object obj, string name, object value)
        {
            if (obj == null) return false;
            string wanted = name.Replace("_", "");
            for (var type = obj.GetType(); type != null; type = type.BaseType)
            {
                foreach (var f in type.GetFields(Flags | BindingFlags.DeclaredOnly))
                    if (f.Name.Replace("_", "").Equals(wanted, StringComparison.OrdinalIgnoreCase) &&
                        (value == null || f.FieldType.IsInstanceOfType(value)))
                    { f.SetValue(obj, value); return true; }
                foreach (var p in type.GetProperties(Flags | BindingFlags.DeclaredOnly))
                    if (p.Name.Replace("_", "").Equals(wanted, StringComparison.OrdinalIgnoreCase) && p.CanWrite &&
                        p.GetIndexParameters().Length == 0 && (value == null || p.PropertyType.IsInstanceOfType(value)))
                    { p.SetValue(obj, value, null); return true; }
            }
            return false;
        }
        private static CardEffectState NativeRemovalState(string effectName)
        {
            try
            {
                var data = Activator.CreateInstance(typeof(CardEffectData), true) as CardEffectData;
                if (data == null || !SetMember(data, "effectStateName", effectName)) return null;
                if (effectName == "CardEffectDespawnCharacter" && !SetMember(data, "paramInt", 1)) return null;
                var state = new CardEffectState(); state.Setup(data, null);
                return state.GetCardEffect() == null ? null : state;
            }
            catch (Exception ex) { Warn("Cannot initialize " + effectName + ": " + ex.Message); return null; }
        }
        private static IEnumerator RemovalAction(CardEffectState state, CharacterState unit, ICoreGameManagers c, ISystemManagers s)
        {
            if (state == null || unit == null) return null;
            try
            {
                var selected = new CardEffectParams { selectedRoom = unit.GetCurrentRoom().GetRoomIndex(), targets = new List<CharacterState>{unit} };
                // Do not inherit the initiating Wisp's selfTarget or playedCard.
                if (!SetMember(selected, "selfTarget", unit)) return null;
                var native = state.GetCardEffect();
                return native.ApplyEffect(state, selected, c, s);
            }
            catch (Exception ex) { Warn("Native removal could not start: " + ex.Message); return null; }
        }
        private static bool StillPresent(RoomState room, CharacterState unit) => unit != null && unit.IsAlive && !unit.IsDestroyed && InRoom(room, unit);
        private static IEnumerator RemoveComponent(RoomState room, CharacterState unit, ICoreGameManagers c, ISystemManagers s)
        {
            if (!StillPresent(room,unit)) yield break;
            var silent = RemovalAction(NativeRemovalState("CardEffectDespawnCharacter"),unit,c,s);
            if (silent != null) yield return silent;
            for (int frame=0; frame<3 && StillPresent(room,unit); ++frame) yield return null;
            if (!StillPresent(room,unit)) yield break;
            // A native return removes a friendly unit without firing death/Graft.
            // Its returned card is immediately moved to the battle exhausted pile.
            Warn("Silent removal left " + unit.GetSourceCharacterData()?.name + " in combat; trying native return-to-hand.");
            var recall = RemovalAction(NativeRemovalState("CardEffectReturnUnitToHand"),unit,c,s);
            if (recall != null) yield return recall;
            for (int frame=0; frame<3 && StillPresent(room,unit); ++frame) yield return null;
        }
        private static bool SameCard(CardState a, CardState b)
        {
            if (a == null || b == null || a.GetCardDataID() != b.GetCardDataID()) return false;
            if (ReferenceEquals(a,b)) return true;
            // GetID is NOT per-copy. Match reconstructed cards only through a
            // verified unique permanent slot, never through a shared species ID.
            var save = AllGameManagers.Instance?.GetSaveManager();
            var owner = TrainersNativeRosterController.ResolveSavedRosterOwner(save,a);
            return owner != null && ReferenceEquals(owner,TrainersNativeRosterController.ResolveSavedRosterOwner(save,b));
        }
        private static void ExhaustComponent(CardManager cards, CardState source)
        {
            bool changed = false;
            foreach (string getter in new[]{"GetDrawPile","GetDiscardPile","GetStandByPile"})
            {
                var pile = TrainersRosterProtocol.LivePile(cards,getter);
                if (pile == null) continue;
                foreach (var entry in pile.Cast<object>().OfType<CardState>().Where(x=>SameCard(x,source)).ToArray())
                    changed |= TrainersRosterProtocol.TryMoveToExhausted(cards,getter,entry,x=>SameCard(x,source));
            }
            if (changed) TrainersRosterProtocol.RefreshCardPileViews(cards);
        }
        private static IEnumerator CancelTentativeSentry(RoomState room, CharacterState fused, CardState temporary, CardManager cards, ICoreGameManagers c, ISystemManagers s)
        {
            if (fused != null) yield return RemoveComponent(room,fused,c,s);
            if (StillPresent(room,fused)) { Warn("Tentative Sentry cleanup failed; inspect combat state."); yield break; }
            int generation = TrainersNativeRosterController.BattleGeneration;
            foreach (var entry in cards.GetHand(false).Where(x=>ReferenceEquals(x,temporary)).ToArray())
                yield return TrainersRosterProtocol.MoveHandCardNatively(cards,entry,generation);
            ExhaustComponent(cards,temporary);
        }
        private static IEnumerator FinishExhaustAfterPlay(RoomState room, CharacterState fused, CardManager cards, CardState first, CardState second, CardState played, int generation)
        {
            // On-spawn can run inside native card play. Do not remove the
            // currently played hand entry while that coroutine still owns it.
            // Let the native play path move it, then exhaust only its exact pile
            // entry. Returned partner cards use the native hand removal path.
            try
            {
                for (int i=0;i<120;++i)
                {
                    yield return null;
                    if (!TrainersRosterProtocol.SameBattle(cards,generation)) yield break;
                    if (played != null && cards.GetHand(false).Any(x=>ReferenceEquals(x,played))) continue;
                    foreach (var entry in cards.GetHand(false).Where(x=>SameCard(x,first)||SameCard(x,second)).ToArray())
                    {
                        if (!TrainersRosterProtocol.SameBattle(cards,generation)) yield break;
                        yield return TrainersRosterProtocol.MoveHandCardNatively(cards,entry,generation,x=>SameCard(x,entry));
                    }
                    if (!TrainersRosterProtocol.SameBattle(cards,generation)) yield break;
                    ExhaustComponent(cards,first); ExhaustComponent(cards,second);
                    if (i >= 3 && !cards.GetHand(false).Any(x=>SameCard(x,first)||SameCard(x,second)))
                    { TrainersRosterProtocol.CheckHandViews(cards,"Wisp fusion"); yield break; }
                }
                if (TrainersRosterProtocol.SameBattle(cards,generation))
                    Warn("Fusion cleanup timed out waiting for native played card to leave hand; no raw hand edit performed.");
            }
            finally { if (cleanupGeneration == generation) cleanupGeneration = -1; }
        }
        private static void CopyUpgrades(CardState source, CardState dest)
        {
            if (source == null) return;
            var sources = new List<CardStateModifiers>{source.GetCardStateModifiers()};
            // Optional native temporary modifiers API; preserve combat-only upgrades too.
            var temp = source.GetType().GetMethod("GetTemporaryCardStateModifiers", Flags, null, Type.EmptyTypes, null)?.Invoke(source,null) as CardStateModifiers;
            if (temp != null && !sources.Contains(temp)) sources.Add(temp);
            foreach (var mods in sources)
            {
                var ups = mods?.GetCardUpgrades(); if (ups == null) continue;
                foreach (var u in ups)
                {
                    if (u == null) continue;
                    string id = u.GetCardUpgradeDataId() ?? "";
                    // Keep actual stat/ability upgrades, including form level stat bonuses;
                    // omit identity bookkeeping. The live Level is normalized separately.
                    if (RegisteredIdentity(u,false) || id.IndexOf("TrainersRosterSlot",StringComparison.OrdinalIgnoreCase)>=0 || id.IndexOf("TrainersLevelBaseMarker",StringComparison.OrdinalIgnoreCase)>=0 || id.IndexOf("TrainersEXPBit",StringComparison.OrdinalIgnoreCase)>=0 || id.IndexOf("TrainersCenterVisit",StringComparison.OrdinalIgnoreCase)>=0) continue;
                    var copy = Clone?.Invoke(u,null) as CardUpgradeState;
                    if (copy == null) throw new InvalidOperationException("Could not clone fusion upgrade");
                    dest.GetCardStateModifiers().AddUpgrade(copy);
                }
            }
        }
        private static void SetStatus(CharacterState unit,string id,int value)
        {
            int current = unit.GetStatusEffectStacks(id);
            if (current < value) unit.AddStatusEffect(id,value-current);
            else if (current > value) unit.RemoveStatusEffect(id,current-value,false);
        }
        internal static IEnumerator Fuse(CardEffectState e,CardEffectParams a,ICoreGameManagers c,ISystemManagers s)
        {
            if (HandCleanupBusy) yield break;
            var first = a.selfTarget;
            var room = first.GetCurrentRoom();
            if (room == null || first.GetSpawnerCard() == null) yield break;
            var save = c.GetSaveManager(); var cards = c.GetCardManager();
            if (save == null || cards == null || save.PreviewMode) yield break;
            var registry = Railend.GetContainer().GetInstance<IRegister<CharacterData>>();
            var cardRegistry = Railend.GetContainer().GetInstance<IRegister<CardData>>();
            string prefix = MyPluginInfo.PLUGIN_GUID + "-Character-TrainersPocketMon";
            if (!registry.TryGetValue(prefix+"ShieldWispForm1Character",out var shield) || shield == null ||
                !registry.TryGetValue(prefix+"SpearWispForm1Character",out var spear) || spear == null ||
                !registry.TryGetValue(prefix+"SentryWispForm1Character",out var sentry) || sentry == null ||
                !cardRegistry.TryGetValue(MyPluginInfo.PLUGIN_GUID+"-Card-TrainersPocketMonSentryWispForm1Card",out var sentryCard) || sentryCard == null) yield break;
            string firstId = first.GetSourceCharacterData()?.GetID();
            string partnerId = firstId == shield.GetID() ? spear.GetID() : firstId == spear.GetID() ? shield.GetID() : null;
            if (partnerId == null) yield break;
            var floor = new List<CharacterState>(); room.AddCharactersToList(floor,Team.Type.Monsters);
            var second = floor.FirstOrDefault(x => x != null && !ReferenceEquals(x,first) && x.IsAlive && x.GetSourceCharacterData()?.GetID()==partnerId && x.GetSpawnerCard()!=null);
            if (second == null) yield break;
            var firstCard=first.GetSpawnerCard(); var secondCard=second.GetSpawnerCard();
            if (ReferenceEquals(firstCard,secondCard)) yield break;
            var exhausted=TrainersRosterProtocol.FindExhaustedPile(cards);
            if (exhausted==null || exhausted.IsReadOnly || exhausted.IsFixedSize) { Warn("No mutable exhausted pile; fusion cancelled."); yield break; }
            var spawn=second.GetSpawnPoint(false); var p1=first.GetSpawnPoint(false);
            if (spawn==null || p1==null) yield break;
            int index=p1.GetIndexInRoom() - (spawn.GetIndexInRoom() < p1.GetIndexInRoom() ? 1 : 0);
            var manager=c.GetMonsterManager();
            var create=manager?.GetType().GetMethods(Flags).FirstOrDefault(m=> {
                var p=m.GetParameters(); return m.Name=="CreateMonsterState" && p.Length==15 && p[0].ParameterType==typeof(CharacterData) && p[1].ParameterType==typeof(CardState) && p[2].ParameterType==typeof(int) && p[3].ParameterType==typeof(Action<CharacterState>) && p[4].ParameterType.IsEnum && p[5].ParameterType.IsInstanceOfType(spawn) && p[14].ParameterType==typeof(CardState) && typeof(IEnumerator).IsAssignableFrom(m.ReturnType);
            });
            if (create==null || (NativeRemovalState("CardEffectDespawnCharacter")==null && NativeRemovalState("CardEffectReturnUnitToHand")==null)) { Warn("Native fusion APIs not available."); yield break; }
            busy=true;
            try
            {
                int combinedLevel=Math.Max(1,first.GetStatusEffectStacks(Level))+Math.Max(1,second.GetStatusEffectStacks(Level));
                var statuses=new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase);
                ReadStatuses(first,statuses); ReadStatuses(second,statuses);
                var temporary=new CardState(sentryCard,save,false,false); temporary.RefetchAssets(sentryCard);
                CopyUpgrades(firstCard,temporary); CopyUpgrades(secondCard,temporary);
                CharacterState fused=null;
                var native=create.Invoke(manager,new object[]{sentry,temporary,room.GetRoomIndex(),new Action<CharacterState>(x=>fused=x),Enum.ToObject(create.GetParameters()[4].ParameterType,3),spawn,null,false,null,null,null,true,null,false,temporary}) as IEnumerator;
                if (native==null) yield break;
                yield return native;
                if (fused==null || !fused.IsAlive || !InRoom(room,fused) || fused.GetSourceCharacterData()?.GetID()!=sentry.GetID())
                { if(fused!=null) yield return CancelTentativeSentry(room,fused,temporary,cards,c,s); Warn("Sentry spawn could not be verified; originals retained.");yield break; }
                SetStatus(fused,Level,combinedLevel);
                foreach(var pair in statuses) SetStatus(fused,pair.Key,Math.Max(pair.Value,fused.GetStatusEffectStacks(pair.Key)));
                if (fused.GetStatusEffectStacks(Level)!=combinedLevel)
                {yield return CancelTentativeSentry(room,fused,temporary,cards,c,s);Warn("Combined Level could not be verified; originals retained.");yield break;}
                // Remove the already deployed partner first, while the newly
                // played unit's on-spawn context is still valid. Verify each
                // actual unit before exhausting its battle card.
                yield return RemoveComponent(room,second,c,s);
                if (StillPresent(room,second))
                {
                    yield return CancelTentativeSentry(room,fused,temporary,cards,c,s);
                    Warn("Partner removal failed; fusion cancelled before removing the played Wisp."); yield break;
                }
                TrainersNativeRosterController.MarkFusedWisp(secondCard);
                yield return RemoveComponent(room,first,c,s);
                if (StillPresent(room,first))
                {
                    Warn("Played Wisp removal failed after partner removal; inspect combat state."); yield break;
                }
                TrainersNativeRosterController.MarkFusedWisp(firstCard);
                var watcher = UnityEngine.Object.FindObjectOfType<TrainersWispStarterWatcher>();
                var played = a.playedCard != null && SameCard(a.playedCard,firstCard) ? a.playedCard : firstCard;
                int generation = TrainersNativeRosterController.BattleGeneration;
                cleanupGeneration = generation;
                if (watcher != null) watcher.StartCoroutine(FinishExhaustAfterPlay(room,fused,cards,firstCard,secondCard,played,generation));
                else AllGameManagers.Instance.GetCombatManager().StartCoroutine(FinishExhaustAfterPlay(room,fused,cards,firstCard,secondCard,played,generation));
                var point=fused.GetSpawnPoint(false);
                if(point!=null && point.GetIndexInRoom()!=index) room.RearrangeCharacter(Team.Type.Monsters,point.GetIndexInRoom(),index);
                TrainersCustomSfx.PlaySentry(fused);
                HexTrolls.Plugin.Plugin.Logger.LogInfo("[TrainersFuse] Sentry Wisp created at Level "+combinedLevel+"; both component cards locked for this battle; native pile cleanup scheduled.");
            }
            finally { busy=false; }
        }
        internal static bool IsComponent(CardState card)
        {
            var name=card?.GetSpawnCharacterData()?.name;
            return name!=null && (name.EndsWith("ShieldWispForm1Character",StringComparison.OrdinalIgnoreCase)||name.EndsWith("SpearWispForm1Character",StringComparison.OrdinalIgnoreCase));
        }
    }
}
