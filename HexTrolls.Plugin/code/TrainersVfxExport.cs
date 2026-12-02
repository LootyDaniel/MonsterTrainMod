// Read-only runtime VFX inventory. No playback, no data mutation, no asset loading.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;
using TrainworksReloaded.Core;
using TrainworksReloaded.Core.Interfaces;

namespace HexTrolls.Plugin.code
{
    public sealed class TrainersVfxExport : MonoBehaviour
    {
        const BindingFlags Fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        float next;
        bool finished;
        int failures;
        static void Info(string s) => global::HexTrolls.Plugin.Plugin.Logger.LogInfo("[TrainersVFXExport] " + s);
        static void Warn(string s) => global::HexTrolls.Plugin.Plugin.Logger.LogWarning("[TrainersVFXExport] " + s);
        static IEnumerable<FieldInfo> GetFields(Type t)
        {
            for (var k = t; k != null && k != typeof(object) && k != typeof(UnityEngine.Object) && k != typeof(ScriptableObject); k = k.BaseType)
                foreach (var f in k.GetFields(Fields)) if (!f.IsStatic) yield return f;
        }
        static object Read(FieldInfo f, object o) { try { return f.GetValue(o); } catch { return null; } }
        static object Property(object o, string name)
        {
            if (o == null) return null;
            try { var p = o.GetType().GetProperty(name, Members); return p != null && p.GetIndexParameters().Length == 0 ? p.GetValue(o) : null; } catch { return null; }
        }
        static string CallString(object o, string name)
        {
            try { var m = o.GetType().GetMethod(name, Members, null, Type.EmptyTypes, null); return m == null ? "" : Convert.ToString(m.Invoke(o, null)) ?? ""; } catch { return ""; }
        }
        static bool Has(string s, string part) => s.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0;
        static bool IsVfx(FieldInfo f) => Has(f.Name,"vfx") || Has(f.FieldType.Name,"vfx") || Has(f.Name,"visualEffect") || Has(f.Name,"particleEffect");
        static bool IsData(Type t)
        {
            if (t == null) return false;
            var n=t.Name;
            return n == "CharacterData" || n == "CardData" || n == "CardEffectData" || n == "CharacterTriggerData" || n == "CardTriggerEffectData" || n == "CardUpgradeData" || n == "StatusEffectData" || n == "RelicData" || n == "RoomData" || n == "EquipmentData" || n == "CharacterStatChangeData" || (Has(n,"EffectData") || Has(n,"TriggerData") || Has(n,"VfxAtLoc"));
        }
        static bool Simple(Type t) => t.IsPrimitive || t.IsEnum || t == typeof(string) || t == typeof(decimal);
        static string Csv(string s) => "\"" + (s ?? "").Replace("\"","\"\"").Replace("\r"," ").Replace("\n"," ") + "\"";
        static void Row(StreamWriter w, params string[] cells) => w.WriteLine(string.Join(",",cells.Select(Csv)));
        static string NameOf(object o) => o is UnityEngine.Object u && u != null ? u.name ?? "" : "";
        static string Scope(string name) => name.StartsWith("HexTrolls.Plugin-",StringComparison.OrdinalIgnoreCase) || Has(name,"TrainersPocketMon") || Has(name,"TrainersRedChampion") || Has(name,"TrainersBlueChampion") ? "Trainers/mod" : "Game/other";
        sealed class RefComparer : IEqualityComparer<object>
        {
            public new bool Equals(object a,object b) => ReferenceEquals(a,b);
            public int GetHashCode(object o) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(o);
        }
        sealed class Description
        {
            public readonly List<string> Assets = new List<string>();
            public readonly List<string> Metadata = new List<string>();
        }
        static void Describe(object o,string path,Description d,HashSet<object> seen,int depth)
        {
            if (o == null || depth > 7) return;
            var t=o.GetType();
            if (Simple(t))
            {
                var value=Convert.ToString(o) ?? "";
                if (!string.IsNullOrEmpty(value) && (Has(path,"guid") || Has(path,"assetname") || Has(path,"runtimekey") || Has(path,"address") || (value.EndsWith(".prefab",StringComparison.OrdinalIgnoreCase))))
                    d.Assets.Add(path+"="+value);
                else if (t.IsEnum || Has(path,"location") || Has(path,"offset") || Has(path,"scale") || Has(path,"delay") || Has(path,"duration")) d.Metadata.Add(path+"="+value);
                return;
            }
            if (!t.IsValueType && !seen.Add(o)) return;
            if (o is UnityEngine.Object u)
            {
                if (u != null) d.Assets.Add(path+"="+u.GetType().Name+":"+u.name);
                return;
            }
            var guid=Property(o,"AssetGUID") as string;
            if (!string.IsNullOrWhiteSpace(guid) && guid.Any(c=>c!='0')) d.Assets.Add(path+".AssetGUID="+guid);
            var key=Property(o,"RuntimeKey");
            if (key is string k && !string.IsNullOrWhiteSpace(k) && k.Any(c=>c!='0')) d.Assets.Add(path+".RuntimeKey="+k);
            if (o is IEnumerable en)
            {
                int i=0; foreach(var v in en) { if(i>=256) break; Describe(v,path+"["+(i++)+"]",d,seen,depth+1); } return;
            }
            foreach(var f in GetFields(t))
            {
                var val=Read(f,o);
                if (val is string str && Has(f.Name,"guid") && (string.IsNullOrWhiteSpace(str) || str.All(c=>c=='0'))) continue;
                Describe(val,path+"."+f.Name,d,seen,depth+1);
            }
        }
        static int slots, populated;
        static void Scan(object o,string path,string scope,string kind,string owner,string id,string display,StreamWriter w,HashSet<object> stack,int depth)
        {
            if(o==null || depth>9 || !stack.Add(o)) return;
            try
            {
                foreach(var f in GetFields(o.GetType()))
                {
                    var val=Read(f,o); var p=path+"."+f.Name;
                    if(IsVfx(f))
                    {
                        var d=new Description();
                        Describe(val,"value",d,new HashSet<object>(new RefComparer()),0);
                        var assets=string.Join(" | ",d.Assets.Distinct());
                        Row(w,scope,kind,owner,id,display,p,f.FieldType.FullName??f.FieldType.Name,val==null?"null":val.GetType().Name,assets,string.Join(" | ",d.Metadata.Distinct()),assets.Length==0?"No asset reference found":"Reference found (not playback tested)");
                        slots++; if(assets.Length>0) populated++;
                        continue;
                    }
                    if(val==null || Simple(val.GetType())) continue;
                    if(IsData(val.GetType())) Scan(val,p,scope,kind,owner,id,display,w,stack,depth+1);
                    else if(val is IEnumerable en && !(val is UnityEngine.Object))
                    {
                        int i=0; foreach(var e in en) { if(i>=2048) break; if(e!=null && IsData(e.GetType())) Scan(e,p+"["+i+"]",scope,kind,owner,id,display,w,stack,depth+1); i++; }
                    }
                }
            }
            finally { stack.Remove(o); }
        }
        // Optional addressable catalog key pass. Never load/instantiate a prefab.
        static int AddressableKeys(string file)
        {
            using(var w=new StreamWriter(file,false,new UTF8Encoding(true)))
            {
                Row(w,"Locator","Key","Note"); int count=0;
                var t=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("UnityEngine.AddressableAssets.Addressables",false)).FirstOrDefault(x=>x!=null);
                var locators=t?.GetProperty("ResourceLocators",BindingFlags.Static|BindingFlags.Public)?.GetValue(null) as IEnumerable;
                if(locators==null) { Row(w,"","","Addressables locator property unavailable"); return 0; }
                var seen=new HashSet<string>(StringComparer.Ordinal);
                foreach(var loc in locators)
                {
                    if(loc==null) continue;
                    var iface=loc.GetType().GetInterfaces().FirstOrDefault(x=>x.Name=="IResourceLocator");
                    var keys=(Property(loc,"Keys") ?? iface?.GetProperty("Keys")?.GetValue(loc)) as IEnumerable;
                    if(keys==null) continue;
                    var locId=Convert.ToString(Property(loc,"LocatorId") ?? iface?.GetProperty("LocatorId")?.GetValue(loc))??"";
                    foreach(var key in keys)
                    {
                        if(!(key is string s) || !(Has(s,"vfx") || Has(s,"particle") || Has(s,"fx_") || Has(s,"/fx/"))) continue;
                        if(!seen.Add(locId+"\n"+s)) continue;
                        Row(w,locId,s,"Named catalog key; not loaded or verified playable"); count++;
                    }
                }
                return count;
            }
        }
        void Update()
        {
            if(finished || Time.unscaledTime<next) return;
            next=Time.unscaledTime+3f;
            try
            {
                var game=AllGameManagers.Instance;
                var save=game?.GetSaveManager();
                if(save==null || save.PreviewMode || game.GetCombatManager()?.GetIsRunningCombat()==true) return;
                var all=save.GetAllGameData()?.GetAllCardData();
                if(all==null || !all.Any()) return;
                var container=Railend.GetContainer(); if(container==null) return;
                var registry=container.GetInstance<IRegister<CharacterData>>(); if(registry==null) return;
                CharacterData first=null;
                foreach(var key in new[]{MyPluginInfo.PLUGIN_GUID+"-Character-TrainersPocketMonCuttlfishForm1Character",MyPluginInfo.PLUGIN_GUID+"-CharacterData-TrainersPocketMonCuttlfishForm1Character",MyPluginInfo.PLUGIN_GUID+"-TrainersPocketMonCuttlfishForm1Character","TrainersPocketMonCuttlfishForm1Character"})
                    if(registry.TryGetValue(key,out first) && first!=null) break;
                if(first==null) return;
                var dir=Path.Combine(BepInEx.Paths.ConfigPath,"TrainersVFX"); Directory.CreateDirectory(dir);
                var roots=new HashSet<object>(new RefComparer());
                foreach(var c in all)
                {
                    if(c==null) continue; roots.Add(c);
                    try { var unit=c.GetSpawnCharacterData(); if(unit!=null) roots.Add(unit); } catch { }
                }
                foreach(var r in Resources.FindObjectsOfTypeAll<ScriptableObject>()) if(r!=null && IsData(r.GetType())) roots.Add(r);
                roots.Add(first);
                slots=0; populated=0;
                var tmp=Path.Combine(dir,"VFX_References.csv.tmp"); var dest=Path.Combine(dir,"VFX_References.csv");
                using(var w=new StreamWriter(tmp,false,new UTF8Encoding(true)))
                {
                    Row(w,"Scope","Owner type","Owner asset name","Owner ID","Display name","Field path","Declared field type","Runtime value type","Asset references","Placement / metadata","Status");
                    foreach(var root in roots.OrderBy(x=>x.GetType().Name).ThenBy(NameOf,StringComparer.Ordinal))
                    {
                        var name=NameOf(root); var id=CallString(root,"GetID"); var display=CallString(root,"GetName");
                        try { Scan(root,root.GetType().Name,Scope(name),root.GetType().Name,name,id,display,w,new HashSet<object>(new RefComparer()),0); } catch(Exception ex) { Warn("Scan failed for "+name+": "+ex.Message); }
                    }
                }
                if(File.Exists(dest)) File.Delete(dest); File.Move(tmp,dest);
                int keys=0;
                try { keys=AddressableKeys(Path.Combine(dir,"VFX_AddressableKeys.csv")); } catch(Exception ex) { Warn("Optional addressable keys scan failed: "+ex.Message); }
                Info("Complete: "+roots.Count+" data roots; "+slots+" VFX slots; "+populated+" populated reference slots; "+keys+" named addressable keys. Output: "+dir);
                finished=true;
            }
            catch(Exception ex) { Warn("Export attempt failed: "+ex); if(++failures>=5) finished=true; }
        }
    }
}
