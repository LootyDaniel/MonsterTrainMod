using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using TrainworksReloaded.Core;
using TrainworksReloaded.Core.Interfaces;
using UnityEngine;

namespace HexTrolls.Plugin.code
{
    // Cosmetic dispatch only. No CardEffect or CharacterTriggerData is added.
    // Use the embedded WAV playback path that worked before R13.
    internal static class TrainersAudioRuntime
    {
        private sealed class Cues
        {
            internal readonly string Id;
            internal readonly int Spawn, Attack, Death;
            internal Cues(string id,int spawn,int attack,int death)
            {Id=id;Spawn=spawn;Attack=attack;Death=death;}
        }
        private static readonly Cues[] definitions={
            new Cues("TrainersPocketMonHyenaForm1Character",0,14,0),
            new Cues("TrainersPocketMonHyenaForm2Character",0,14,0),
            new Cues("TrainersPocketMonBloodWormForm1Character",0,14,0),
            new Cues("TrainersPocketMonBloodWormForm2Character",0,14,0),
            new Cues("TrainersPocketMonSnapsaurusForm1Character",0,14,0),
            new Cues("TrainersPocketMonSnapsaurusForm2Character",0,14,0),
            new Cues("TrainersPocketMonSnapsaurusForm3Character",0,14,0),
            new Cues("TrainersPocketMonTeslasaurusForm1Character",0,18,0),
            new Cues("TrainersPocketMonTeslasaurusForm2Character",0,18,0),
            new Cues("TrainersPocketMonTeslasaurusForm3Character",0,18,0),
            new Cues("TrainersPocketMonFirearyForm1Character",0,19,0),
            new Cues("TrainersPocketMonFrossetForm1Character",0,20,0),
            new Cues("TrainersPocketMonFrossetForm2Character",0,20,0),
            new Cues("TrainersPocketMonFrossetForm3Character",0,20,0),
            new Cues("TrainersPocketMonUmbrabeakForm1Character",5,0,0),
            new Cues("TrainersPocketMonUmbrabeakForm2Character",6,0,0),
            new Cues("TrainersPocketMonUmbrabeakForm3Character",7,0,0),
            new Cues("TrainersPocketMonDragonMothForm1Character",0,17,0),
            new Cues("TrainersPocketMonDragonMothForm2Character",0,17,0),
            new Cues("TrainersPocketMonLeafshrewForm1Character",0,15,0),
            new Cues("TrainersPocketMonLeafshrewForm2Character",0,15,0),
            new Cues("TrainersPocketMonManshrimpForm1Character",0,16,0),
            new Cues("TrainersPocketMonManshrimpForm2Character",0,16,0),
            new Cues("TrainersPocketMonManshrimpForm3Character",0,16,0),
            new Cues("TrainersPocketMonHyenaForm2CharacterWildNoAbility",0,14,0),
            new Cues("TrainersPocketMonBloodWormForm1CharacterWildNoAbility",0,14,0),
            new Cues("TrainersPocketMonBloodWormForm2CharacterWildNoAbility",0,14,0),
            new Cues("TrainersPocketMonSnapsaurusForm2CharacterWildNoAbility",0,14,0),
            new Cues("TrainersPocketMonSnapsaurusForm3CharacterWildNoAbility",0,14,0),
            new Cues("TrainersPocketMonUmbrabeakForm1CharacterWildNoAbility",5,0,0),
            new Cues("TrainersPocketMonUmbrabeakForm2CharacterWildNoAbility",6,0,0),
            new Cues("TrainersPocketMonUmbrabeakForm3CharacterWildNoAbility",7,0,0),
            new Cues("TrainersPocketMonDragonMothForm1CharacterWildNoAbility",0,17,0),
            new Cues("TrainersPocketMonDragonMothForm2CharacterWildNoAbility",0,17,0),
            new Cues("TrainersPocketMonLeafshrewForm1CharacterWildNoAbility",0,15,0),
            new Cues("TrainersPocketMonLeafshrewForm2CharacterWildNoAbility",0,15,0),
            new Cues("TrainersPocketMonChameleonForm1Character",0,15,0),
            new Cues("TrainersPocketMonChameleonForm2Character",0,15,0),
            new Cues("TrainersPocketMonChameleonForm3Character",0,15,0),
            new Cues("TrainersPocketMonYetiForm1Character",0,16,0),
            new Cues("TrainersPocketMonYetiForm2Character",0,16,0),
            new Cues("TrainersPocketMonYetiForm3Character",0,16,0),
            new Cues("TrainersPocketMonDragonFireForm1Character",0,0,0),
            new Cues("TrainersPocketMonDragonIceForm1Character",0,0,0),
            new Cues("TrainersPocketMonDragonElectricForm1Character",0,0,0),
            new Cues("TrainersPocketMonDragonWaterForm1Character",0,0,0),
            new Cues("TrainersPocketMonDragonPlantForm1Character",0,0,0),
            new Cues("TrainersPocketMonDragonShadowForm1Character",0,0,0),
            new Cues("TrainersPocketMonDragonLightForm1Character",0,0,0),
            new Cues("TrainersPocketMonChameleonForm1CharacterWildNoAbility",0,15,0),
            new Cues("TrainersPocketMonChameleonForm2CharacterWildNoAbility",0,15,0),
            new Cues("TrainersPocketMonChameleonForm3CharacterWildNoAbility",0,15,0),
            new Cues("TrainersPocketMonDragonFireForm1CharacterWildNoAbility",0,0,0),
            new Cues("TrainersPocketMonDragonIceForm1CharacterWildNoAbility",0,0,0),
            new Cues("TrainersPocketMonDragonElectricForm1CharacterWildNoAbility",0,0,0),
            new Cues("TrainersPocketMonDragonWaterForm1CharacterWildNoAbility",0,0,0),
            new Cues("TrainersPocketMonDragonPlantForm1CharacterWildNoAbility",0,0,0),
            new Cues("TrainersPocketMonDragonShadowForm1CharacterWildNoAbility",0,0,0),
            new Cues("TrainersPocketMonDragonLightForm1CharacterWildNoAbility",0,0,0),
            new Cues("TrainersPocketMonGassyWhelpForm1Character",8,9,10),
            new Cues("TrainersPocketMonGassyWhelpForm2Character",11,12,13),
            new Cues("TrainersPocketMonBladeSpiderForm1Character",0,15,0),
            new Cues("TrainersPocketMonBladeSpiderForm2Character",0,15,0),
            new Cues("TrainersPocketMonFavoredImplingForm1Character",0,19,0),
            new Cues("TrainersPocketMonFavoredImplingForm2Character",0,19,0),
            new Cues("TrainersPocketMonWaxForm1Character",0,19,0),
            new Cues("TrainersPocketMonWaxForm2Character",0,19,0),
            new Cues("TrainersPocketMonShieldWispForm1Character",1,16,0),
            new Cues("TrainersPocketMonSpearWispForm1Character",2,17,0),
            new Cues("TrainersPocketMonSentryWispForm1Character",0,15,0),
        };
        private static readonly Dictionary<string,Cues> registered=new Dictionary<string,Cues>(StringComparer.Ordinal);
        private static readonly Dictionary<string,Cues> names=definitions.ToDictionary(x=>"HexTrolls.Plugin-Character-"+x.Id,StringComparer.Ordinal);
        private static readonly Dictionary<string,Cues> shortNames=definitions.ToDictionary(x=>x.Id,StringComparer.Ordinal);
        private static readonly HashSet<string> diagnostics=new HashSet<string>();
        private sealed class PlaybackState { public PlaybackState(){} internal int SpawnFrame=-1, AttackFrame=-1; internal bool DeathPlayed; }
        private static readonly ConditionalWeakTable<CharacterState,PlaybackState> states=new ConditionalWeakTable<CharacterState,PlaybackState>();
        private static bool installed, resolved;
        private static int nextResolveFrame;
        private const BindingFlags Flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
        private static void WarnOnce(string key,string msg)
        {if(diagnostics.Add(key))Plugin.Logger.LogWarning("[TrainersAudio R14] "+msg);}
        internal static void Install()
        {
            if(installed)return;installed=true;
            var harmony=new Harmony("HexTrolls.Plugin.TrainersAudio.R14");
            var spawn=typeof(CharacterState).GetMethods(Flags).Where(m=>m.Name=="OnSpawn"&&typeof(IEnumerator).IsAssignableFrom(m.ReturnType)).ToArray();
            foreach(var method in spawn)Patch(harmony,method,null,nameof(SpawnPostfix));
            if(spawn.Length==0)WarnOnce("spawn-missing","CharacterState.OnSpawn coroutine not found.");
            var damage=typeof(CombatManager).GetMethods(Flags).FirstOrDefault(m=>m.Name=="ApplyDamageToTarget"&&typeof(IEnumerator).IsAssignableFrom(m.ReturnType)&&m.GetParameters().Length>=3&&m.GetParameters()[0].ParameterType==typeof(int)&&m.GetParameters()[1].ParameterType==typeof(CharacterState)&&m.GetParameters()[2].ParameterType==typeof(CombatManager.ApplyDamageToTargetParameters));
            if(damage!=null)Patch(harmony,damage,null,nameof(DamagePostfix));
            else WarnOnce("damage-missing","Native direct-attack damage hook not found.");
            // Observe existing native death notifications (including sacrifice), without queuing any new trigger.
            var queues=typeof(CombatManager).GetMethods(Flags).Where(m=>m.Name=="QueueTrigger"&&m.GetParameters().Length>=2&&m.GetParameters()[0].ParameterType==typeof(CharacterState)&&m.GetParameters()[1].ParameterType==typeof(CharacterTriggerData.Trigger)).ToArray();
            foreach(var method in queues)Patch(harmony,method,nameof(QueuePrefix),null);
            if(queues.Length==0)WarnOnce("queue-missing","QueueTrigger death notification not found; damage-death fallback only.");
            Plugin.Logger.LogInfo("[TrainersAudio R14] Embedded audio event hooks initialized; "+definitions.Length+" character definitions configured.");
        }
        private static void Patch(Harmony h,MethodInfo method,string prefix,string postfix)
        {
            try
            {
                h.Patch(method,prefix:prefix==null?null:new HarmonyMethod(typeof(TrainersAudioRuntime),prefix),postfix:postfix==null?null:new HarmonyMethod(typeof(TrainersAudioRuntime),postfix));
                Plugin.Logger.LogInfo("[TrainersAudio R14] Hooked "+method.DeclaringType.Name+"."+method);
            }
            catch(Exception e){WarnOnce(method.ToString(),"Hook failed: "+method+" "+e.Message);}
        }
        private static bool Live(CharacterState unit)
        {
            if(unit==null||unit.PreviewMode)return false;
            var save=AllGameManagers.Instance?.GetSaveManager();
            return save!=null&&!save.PreviewMode;
        }
        private static void Resolve()
        {
            if(resolved||Time.frameCount<nextResolveFrame)return;
            nextResolveFrame=Time.frameCount+120;
            try
            {
                var registry=Railend.GetContainer().GetInstance<IRegister<CharacterData>>();
                if(registry==null)return;
                foreach(var row in definitions)
                {
                    if(registry.TryGetValue("HexTrolls.Plugin-Character-"+row.Id,out CharacterData data)&&data!=null)
                    {
                        string id=data.GetID();if(!String.IsNullOrEmpty(id))registered[id]=row;
                    }
                }
                resolved=registered.Count==definitions.Length;
                if(diagnostics.Add("resolve-count-"+registered.Count))Plugin.Logger.LogInfo("[TrainersAudio R14] Registered audio identities "+registered.Count+"/"+definitions.Length);
            }
            catch(Exception e){WarnOnce("resolve","Audio identity lookup pending: "+e.Message);}
        }
        private static Cues Find(CharacterState unit)
        {
            var data=unit.GetSourceCharacterData();if(data==null)return null;
            Resolve();
            string id=data.GetID();
            if(!String.IsNullOrEmpty(id)&&registered.TryGetValue(id,out Cues row))return row;
            string name=data.name??"";
            if(names.TryGetValue(name,out row)||shortNames.TryGetValue(name,out row))return row;
            return null;
        }
        private static void Play(Cues row,int cue,string stage)
        {
            if(cue<=0)return;
            if(diagnostics.Add("play-"+stage+"-"+cue))Plugin.Logger.LogInfo("[TrainersAudio R14] "+stage+" cue "+cue+" for "+row.Id);
            TrainersCustomSfx.Play(cue);
        }
        private static void SpawnPostfix(CharacterState __instance,ref IEnumerator __result)
        {if(__result!=null)__result=SpawnBefore(__instance,__result);}
        private static IEnumerator SpawnBefore(CharacterState unit,IEnumerator original)
        {
            try
            {
                try
                {
                    if(Live(unit))
                    {
                        var row=Find(unit);
                        if(row!=null)
                        {
                            var state=states.GetOrCreateValue(unit);
                            if(state.SpawnFrame!=Time.frameCount)
                            {state.SpawnFrame=Time.frameCount;state.DeathPlayed=false;Play(row,row.Spawn,"spawn");}
                        }
                    }
                }catch(Exception e){WarnOnce("spawn",e.Message);}
                while(original.MoveNext())yield return original.Current;
            }finally{(original as IDisposable)?.Dispose();}
        }
        private static void DamagePostfix(ref IEnumerator __result,CharacterState __1,CombatManager.ApplyDamageToTargetParameters __2)
        {
            if(__result==null)return;
            // Only real direct attack hits, never stat reads, damage previews, spells or status ticks.
            bool attack=__2.damageType.ToString().IndexOf("DirectAttack",StringComparison.OrdinalIgnoreCase)>=0;
            __result=ObserveHit(__result,__1,attack?__2.selfTarget:null);
        }
        private static IEnumerator ObserveHit(IEnumerator original,CharacterState target,CharacterState attacker)
        {
            try
            {
                try
                {
                    if(Live(attacker)&&Live(target)&&attacker.IsAlive&&target.IsAlive)
                    {
                        var row=Find(attacker);
                        if(row!=null&&row.Attack>0)
                        {
                            var state=states.GetOrCreateValue(attacker);
                            // A simultaneous multi-target hit gets one audio cue; later strikes can play again.
                            if(state.AttackFrame!=Time.frameCount){state.AttackFrame=Time.frameCount;Play(row,row.Attack,"attack");}
                        }
                    }
                }catch(Exception e){WarnOnce("attack",e.Message);}
                while(original.MoveNext())yield return original.Current;
                // Backup for lethal damage paths that don't go through QueueTrigger.
                if(target!=null&&!target.IsAlive)Death(target);
            }finally{(original as IDisposable)?.Dispose();}
        }
        private static void QueuePrefix(CharacterState __0,CharacterTriggerData.Trigger __1)
        {if(String.Equals(__1.ToString(),"OnDeath",StringComparison.OrdinalIgnoreCase))Death(__0);}
        private static void Death(CharacterState unit)
        {
            try
            {
                if(!Live(unit))return;
                var row=Find(unit);if(row==null||row.Death<=0)return;
                var state=states.GetOrCreateValue(unit);if(state.DeathPlayed)return;
                state.DeathPlayed=true;Play(row,row.Death,"death");
            }catch(Exception e){WarnOnce("death",e.Message);}
        }
    }
}
