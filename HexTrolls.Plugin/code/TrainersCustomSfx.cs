using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using UnityEngine;
using TrainworksReloaded.Core.Interfaces;

namespace HexTrolls.Plugin.code
{
    internal static class TrainersCustomSfx
    {
        private static readonly string[] names={"shield_wisp_summon","spear_wisp_summon","sentry_wisp_summon","capture_capsule","shadebeak_summon","shadowbeak_summon","umbrabeak_summon","gassy_whelp_summon","gassy_whelp_attack","gassy_whelp_death","gas_dragon_summon","gas_dragon_attack","gas_dragon_death","melee_bite","melee_slash","melee_heavy","melee_pierce","melee_electric","melee_fire","melee_ice","melee_water","melee_plant","melee_shadow","melee_light","melee_normal","summon_fire","summon_ice","summon_electric","summon_water","summon_plant","summon_shadow","summon_light","summon_normal","hyena_staredown","firewary_cassowary","effect_fire","effect_ice","effect_charge","effect_armor","effect_sap","effect_psychic","effect_blood","effect_burst","effect_shift","effect_heal","effect_snap","effect_stone","effect_leech","effect_quick"};
        private static readonly Dictionary<int,AudioClip> clips=new Dictionary<int,AudioClip>();
        private static readonly HashSet<int> warned=new HashSet<int>();
        private static AudioClip Load(int cue)
        {
            if(clips.TryGetValue(cue,out AudioClip cached)&&cached!=null)return cached;
            // Packaged WAVs are embedded in the mod assembly, so no external audio loader or asset bundle is needed.
            using(var stream=typeof(TrainersCustomSfx).Assembly.GetManifestResourceStream("TrainersAudio."+names[cue-1]+".wav"))
            {
                if(stream==null)throw new IOException("Missing embedded clip "+names[cue-1]);
                using(var rd=new BinaryReader(stream))
                {
                    if(new string(rd.ReadChars(4))!="RIFF")throw new IOException("Invalid RIFF audio");
                    rd.ReadUInt32();if(new string(rd.ReadChars(4))!="WAVE")throw new IOException("Invalid WAVE audio");
                    int rate=0,channels=0,bits=0,format=0; byte[] pcm=null;
                    while(stream.Position+8<=stream.Length)
                    {
                        string chunk=new string(rd.ReadChars(4));int length=rd.ReadInt32();
                        if(length<0||stream.Position+length>stream.Length)throw new IOException("Invalid WAVE chunk length");
                        long end=stream.Position+length;
                        if(chunk=="fmt "&&length>=16){format=rd.ReadUInt16();channels=rd.ReadUInt16();rate=rd.ReadInt32();rd.ReadInt32();rd.ReadUInt16();bits=rd.ReadUInt16();}
                        else if(chunk=="data")pcm=rd.ReadBytes(length);
                        stream.Position=Math.Min(stream.Length,end+(length&1));
                    }
                    if(format!=1||channels!=1||bits!=16||rate<=0||pcm==null||pcm.Length<2)throw new IOException("Expected mono PCM16 WAVE");
                    float[] samples=new float[pcm.Length/2];for(int i=0;i<samples.Length;i++)samples[i]=unchecked((short)(pcm[i*2]|pcm[i*2+1]<<8))/32768f;
                    var clip=AudioClip.Create("Trainers_"+names[cue-1],samples.Length,1,rate,false);
                    if(!clip.SetData(samples,0)){UnityEngine.Object.Destroy(clip);throw new IOException("Unable to initialize AudioClip");}
                    clips[cue]=clip;return clip;
                }
            }
        }
        private sealed class SentryCue { }
        private static readonly ConditionalWeakTable<CharacterState,SentryCue> sentryPlayed=new ConditionalWeakTable<CharacterState,SentryCue>();
        internal static void PlaySentry(CharacterState unit)
        {
            if(unit==null || unit.PreviewMode || sentryPlayed.TryGetValue(unit,out _))return;
            sentryPlayed.Add(unit,new SentryCue());Play(3);
        }
        internal static void PlayEffect(int cue, CharacterState owner, ICoreGameManagers core)
        {
            if(owner==null||owner.PreviewMode||core?.GetSaveManager()==null||core.GetSaveManager().PreviewMode)return;
            Play(cue);
        }
        internal static void Play(int cue)
        {
            if(cue<1||cue>names.Length)return;
            GameObject obj=null;
            try
            {
                var clip=Load(cue);
                // Nonspatial combat cue: no camera distance roll-off or scene watcher.
                obj=new GameObject("TrainersSFX_"+names[cue-1]);
                var source=obj.AddComponent<AudioSource>();source.playOnAwake=false;source.spatialBlend=0f;source.loop=false;
                source.volume=.70f;source.clip=clip;source.Play();UnityEngine.Object.Destroy(obj,clip.length+.15f);
            }
            catch(Exception e){if(obj!=null)UnityEngine.Object.Destroy(obj);if(warned.Add(cue))Plugin.Logger.LogWarning("[TrainersSFX] "+names[cue-1]+" skipped: "+e.Message);}
        }
    }

    // Cosmetic only. The native character trigger owns when the cue is played.
    public sealed class CardEffectTrainersCustomSfx : CardEffectBase
    {
        public override bool CanApplyInPreviewMode=>false;
        public override PropDescriptions CreateEditorInspectorDescriptions()=>new PropDescriptions();
        public override bool TestEffect(CardEffectState state,CardEffectParams args,ICoreGameManagers core)
        {
            var save=core?.GetSaveManager();
            return state!=null&&save!=null&&!save.PreviewMode;
        }
        public override IEnumerator ApplyEffect(CardEffectState state,CardEffectParams args,ICoreGameManagers core,ISystemManagers systems)
        {
            var save=core?.GetSaveManager();
            if(save!=null&&!save.PreviewMode&&state!=null)
            {
                int cue=state.GetParamInt();
                if(cue==3)
                {
                    // Fusion itself plays this only after both component removals succeeded.
                    if(!TrainersWispFusion.FusionInProgress)TrainersCustomSfx.PlaySentry(args?.selfTarget);
                }
                else TrainersCustomSfx.Play(cue);
            }
            yield break;
        }
    }
    // Companion to an EXISTING gameplay trigger. Never a trigger of its own.
    public sealed class CardEffectTrainersTriggerSfx : CardEffectBase
    {
        public override bool CanApplyInPreviewMode=>false;
        public override PropDescriptions CreateEditorInspectorDescriptions()=>new PropDescriptions();
        public override bool TestEffect(CardEffectState state,CardEffectParams args,ICoreGameManagers core)
        {
            if(state==null||args?.selfTarget==null||args.selfTarget.PreviewMode||core?.GetSaveManager()==null||core.GetSaveManager().PreviewMode)return false;
            if(args.targets!=null)foreach(var target in args.targets)if(target!=null&&target.IsAlive&&!target.PreviewMode)return true;
            return false;
        }
        public override IEnumerator ApplyEffect(CardEffectState state,CardEffectParams args,ICoreGameManagers core,ISystemManagers systems)
        {
            if(TestEffect(state,args,core))TrainersCustomSfx.PlayEffect(state.GetParamInt(),args.selfTarget,core);
            yield break;
        }
    }

}
