using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace HexTrolls.Plugin.code
{
    // One procedural mouth-to-row sweep per invocation of the dragon floor-entry effect.
    // No borrowed prefab, scene singleton, damage event, or runtime mutation of native VFX.
    internal static class TrainersDragonBreathVfx
    {
        private sealed class Theme
        {
            internal Color primary, secondary;
            internal float spread, aspect;
            internal int shape;
            internal Theme(Color p, Color s, float w, float a, int k)
            { primary=p; secondary=s; spread=w; aspect=a; shape=k; }
        }
        private static Theme GetTheme(string element)
        {
            switch(element)
            {
                case "fire": return new Theme(new Color(1f,.29f,.035f),new Color(1f,.91f,.24f),.48f,1.7f,0);
                case "ice": return new Theme(new Color(.28f,.82f,1f),new Color(.91f,1f,1f),.52f,1.15f,1);
                case "electric": return new Theme(new Color(.55f,.71f,1f),new Color(1f,.98f,.34f),.43f,2.7f,2);
                case "water": return new Theme(new Color(.025f,.55f,.96f),new Color(.55f,1f,.95f),.52f,2f,3);
                case "plant": return new Theme(new Color(.18f,.71f,.12f),new Color(.80f,1f,.29f),.57f,1.45f,4);
                case "shadow": return new Theme(new Color(.36f,.12f,.59f),new Color(.83f,.37f,.98f),.58f,1.7f,5);
                case "light": return new Theme(new Color(1f,.68f,.14f),new Color(1f,1f,.83f),.48f,1.8f,6);
                default: return null;
            }
        }
        internal static bool TryBounds(CharacterState c, out Bounds b, out Renderer layer)
        {
            b=new Bounds(); layer=null;
            if(c==null) return false;
            var ui=c.GetCharacterUI();
            if(ui==null) return false;
            float best=0f;
            foreach(var r in ui.GetComponentsInChildren<Renderer>(false))
            {
                if(r==null || !r.enabled || !(r is SpriteRenderer || r is MeshRenderer)) continue;
                Bounds a=r.bounds;
                float area=a.size.x*a.size.y;
                if(area>best && area<10000f && a.size.x>.02f && a.size.y>.02f)
                { best=area; b=a; layer=r; }
            }
            if(layer!=null) return true;
            // UI root is a fallback for a character whose animated mesh is not ready yet.
            b=new Bounds(ui.transform.position,Vector3.one*.8f);
            return true;
        }
        private static float SegmentDistance(float x,float y,float ax,float ay,float bx,float by)
        {
            float dx=bx-ax,dy=by-ay;
            float t=Mathf.Clamp01(((x-ax)*dx+(y-ay)*dy)/Mathf.Max(.0001f,dx*dx+dy*dy));
            return Mathf.Sqrt(Mathf.Pow(x-ax-t*dx,2)+Mathf.Pow(y-ay-t*dy,2));
        }
        private static Texture2D MakeTexture(int shape)
        {
            const int n=64;
            var tex=new Texture2D(n,n,TextureFormat.RGBA32,false);
            tex.name="TrainersDragonBreathShape"+shape; tex.filterMode=FilterMode.Bilinear; tex.wrapMode=TextureWrapMode.Clamp;
            var pixels=new Color32[n*n];
            for(int j=0;j<n;j++) for(int i=0;i<n;i++)
            {
                float x=(i+.5f)/n*2-1,y=(j+.5f)/n*2-1;
                float r=Mathf.Sqrt(x*x+y*y),alpha=0;
                switch(shape)
                {
                    // Tapered tongues of flame with a hot core.
                    case 0: alpha=Mathf.Clamp01((1-Mathf.Abs(y+.09f*Mathf.Sin(x*5))/(.13f+.68f*(1-x)*.5f)-Mathf.Abs(x)*.30f)*2.2f); break;
                    // Angular, pointed frost shards.
                    case 1: alpha=Mathf.Clamp01((1-Mathf.Abs(x)*.81f-Mathf.Abs(y)*1.8f)*5); break;
                    // Jagged electrical arcs with a soft edge.
                    case 2:
                        float d=Mathf.Min(SegmentDistance(x,y,-.94f,-.20f,-.28f,.30f),Mathf.Min(SegmentDistance(x,y,-.28f,.30f,.04f,-.23f),SegmentDistance(x,y,.04f,-.23f,.93f,.25f)));
                        alpha=Mathf.Clamp01(1-d/.16f); break;
                    // Cresting water ribbons.
                    case 3: alpha=Mathf.Clamp01((1-Mathf.Abs(y-.22f*Mathf.Sin(x*3))/(.18f+.44f*(1-x)*.5f)-Mathf.Abs(x)*.65f)*3); break;
                    // Leaf silhouette, with a pale central vein.
                    case 4: alpha=Mathf.Clamp01((1-Mathf.Abs(y)/(.61f*Mathf.Max(.05f,1-x*x))-Mathf.Abs(x)*.13f)*4); break;
                    // Soft billowing shadow cloud.
                    case 5: alpha=Mathf.Pow(Mathf.Clamp01(1-r*(1+.12f*Mathf.Sin(8*Mathf.Atan2(y,x)))),1.5f); break;
                    // Radiant cross/star.
                    case 6: alpha=Mathf.Clamp01((1-Mathf.Min(Mathf.Abs(x)*4+Mathf.Abs(y),Mathf.Abs(y)*4+Mathf.Abs(x)))*2.7f); break;
                }
                alpha*=Mathf.Clamp01((1-Mathf.Max(Mathf.Abs(x),Mathf.Abs(y)))*10);
                float lum=shape==4?Mathf.Clamp01(1-Mathf.Abs(y)*2):Mathf.Clamp01(1-r*.65f);
                byte v=(byte)Mathf.RoundToInt(185+70*lum);
                pixels[j*n+i]=new Color32(v,v,v,(byte)Mathf.RoundToInt(alpha*255));
            }
            tex.SetPixels32(pixels);tex.Apply();return tex;
        }
        private sealed class Sweep : IDisposable
        {
            internal GameObject root;
            internal Texture2D texture;
            internal Sprite sprite;
            internal SpriteRenderer[] particles;
            internal Vector3 mouth, end;
            internal float height, length, sign;
            internal Theme theme;
            public void Dispose()
            {
                if(root!=null) UnityEngine.Object.Destroy(root);
                if(sprite!=null) UnityEngine.Object.Destroy(sprite);
                if(texture!=null) UnityEngine.Object.Destroy(texture);
            }
            internal void Update(float t)
            {
                // Staggered overlapping packets travel the whole row, then dissipate.
                for(int i=0;i<particles.Length;i++)
                {
                    var r=particles[i]; if(r==null) continue;
                    float delay=(i/4)*.025f;
                    float q=(t-delay)/.39f;
                    if(q<0 || q>1) {r.enabled=false;continue;}
                    r.enabled=true;
                    float phase=i*2.39996f;
                    float travel=Mathf.SmoothStep(0,1,q);
                    Vector3 p=Vector3.Lerp(mouth,end,travel);
                    float spread=height*theme.spread*(.10f+.9f*travel);
                    float wobble=Mathf.Sin(phase+q*(theme.shape==2?19f:6f));
                    p.y+=spread*(wobble*.62f+((i%4)-1.5f)*.32f);
                    r.transform.position=p;
                    float size=height*(.17f+.24f*travel)*(.74f+.09f*(i%5));
                    if(theme.shape==5)size*=1.6f;
                    r.transform.localScale=new Vector3(size*theme.aspect,size,1f);
                    float angle=theme.shape==4?Mathf.Sin(phase+q*9)*65f:Mathf.Sin(phase+q*5)*14f;
                    r.transform.rotation=Quaternion.Euler(0,0,angle);
                    r.flipX=sign<0;
                    Color c=Color.Lerp(theme.primary,theme.secondary,(i%4)/3f);
                    c.a=Mathf.Clamp01(q*10)*Mathf.Clamp01((1-q)*4)*.87f;
                    r.color=c;
                }
            }
        }
        private static Sweep Create(CharacterState caster, IEnumerable<CharacterState> targets, Theme theme)
        {
            if(!TryBounds(caster,out Bounds cb,out Renderer casterLayer)) return null;
            var bs=new List<Bounds>();
            foreach(var enemy in targets)
            {
                if(enemy==null || enemy==caster || !enemy.IsAlive)continue;
                if(TryBounds(enemy,out Bounds b,out Renderer ignored))bs.Add(b);
            }
            if(bs.Count==0) return null;
            float mean=0;foreach(var b in bs)mean+=b.center.x;mean/=bs.Count;
            float sign=mean>=cb.center.x?1f:-1f;
            float h=Mathf.Clamp(cb.size.y,.25f,5f);
            Vector3 mouth=cb.center+new Vector3(sign*cb.extents.x*.73f,cb.extents.y*.22f,0);
            float far=mouth.x; float y=0;
            foreach(var b in bs)
            {
                float edge=b.center.x+sign*b.extents.x;
                if((edge-far)*sign>0)far=edge;
                y+=b.center.y;
            }
            y/=bs.Count;
            Vector3 end=new Vector3(far+sign*h*.25f,y,mouth.z);
            // Place the sweep a small distance toward the world camera to reduce mesh occlusion.
            var camera=Camera.main;
            if(camera!=null){Vector3 shift=-camera.transform.forward*.08f;mouth+=shift;end+=shift;}
            var s=new Sweep{mouth=mouth,end=end,height=h,length=Mathf.Abs(end.x-mouth.x),sign=sign,theme=theme};
            try
            {
                s.root=new GameObject("TrainersDragonEntryBreath");
                s.texture=MakeTexture(theme.shape);
                s.sprite=Sprite.Create(s.texture,new Rect(0,0,64,64),new Vector2(.5f,.5f),64f);
                s.particles=new SpriteRenderer[32];
                for(int i=0;i<s.particles.Length;i++)
                {
                    var g=new GameObject("BreathPacket"+i);g.transform.SetParent(s.root.transform,false);
                    var r=g.AddComponent<SpriteRenderer>();r.sprite=s.sprite;r.enabled=false;
                    if(casterLayer!=null){r.sortingLayerID=casterLayer.sortingLayerID;r.sortingOrder=casterLayer.sortingOrder+20;}
                    s.particles[i]=r;
                }
                return s;
            }
            catch {s.Dispose();throw;}
        }
        private static bool warned;
        private static void Warn(Exception e)
        {
            if(warned)return;warned=true;
            Plugin.Logger.LogWarning("[TrainersDragonBreath] Visual setup/update skipped; floor-entry mechanics continue: "+e.Message);
        }
        internal static IEnumerator Play(CharacterState caster,IEnumerable<CharacterState> targets,string element)
        {
            Theme theme=GetTheme(element);if(theme==null||caster==null||targets==null)yield break;
            Sweep sweep=null;
            try{sweep=Create(caster,targets,theme);}catch(Exception e){Warn(e);}
            if(sweep==null)yield break;
            try
            {
                float elapsed=0;
                while(elapsed<.59f)
                {
                    bool ok=true;
                    try{sweep.Update(elapsed);}catch(Exception e){Warn(e);ok=false;}
                    if(!ok)break;
                    yield return null;
                    elapsed+=Mathf.Max(0,Time.unscaledDeltaTime);
                }
            }
            finally{sweep.Dispose();}
        }
    }
}
