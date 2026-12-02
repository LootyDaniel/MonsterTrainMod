using System;
using System.Collections;
using UnityEngine;

namespace HexTrolls.Plugin.code
{
    // Drawn at runtime from original mathematical textures. No native effect prefab or projectile is borrowed.
    internal static class TrainersCustomCombatVfx
    {
        private static bool warned;
        private static void Warn(Exception e){if(warned)return;warned=true;Plugin.Logger.LogWarning("[TrainersCustomVFX] Cosmetic effect skipped: "+e.Message);}
        private static float Clamp(float f)=>Mathf.Clamp01(f);
        private static float Ring(float r,float radius,float width)=>Clamp(1-Mathf.Abs(r-radius)/width);
        internal static Texture2D Texture(int kind)
        {
            const int n=96;var tex=new Texture2D(n,n,TextureFormat.RGBA32,false);tex.name="TrainersR09Shape"+kind;tex.filterMode=FilterMode.Bilinear;tex.wrapMode=TextureWrapMode.Clamp;
            Color32[] pixels=new Color32[n*n];
            for(int j=0;j<n;j++)for(int i=0;i<n;i++)
            {
                float x=(i+.5f)/n*2-1,y=(j+.5f)/n*2-1,r=Mathf.Sqrt(x*x+y*y),a=Mathf.Atan2(y,x);
                Color c=Color.clear;
                if(kind==0) // Dark core surrounded by a violet plasma shell and filaments.
                {
                    float edge=.62f+.033f*Mathf.Sin(7*a)+.026f*Mathf.Cos(11*a);
                    float haze=Clamp(1-r)*.75f;
                    float corona=Ring(r,edge,.14f),filament=Ring(r,edge+.018f*Mathf.Sin(13*a+r*18),.034f);
                    float body=Clamp((edge-r)*12);
                    c=Color.Lerp(new Color(.12f,.025f,.25f),new Color(.57f,.12f,.95f),Clamp(corona*.88f+haze*.45f));
                    c=Color.Lerp(c,new Color(.93f,.59f,1f),filament*.85f);
                    c=Color.Lerp(c,new Color(.025f,.008f,.065f),body*Clamp(1-corona*.7f));
                    c.a=Mathf.Max(body,Mathf.Max(corona*.97f,haze*.65f));
                }
                else if(kind==1) // gold capture shell with dark steel band and circular latch
                {
                    if(r<.91f)
                    {
                        float shade=Clamp(.43f+.35f*y-.28f*x+.35f*Mathf.Sqrt(Clamp(1-r*r)));
                        bool gold=Mathf.Abs(y+.19f*x)>.36f;
                        c=gold?Color.Lerp(new Color(.45f,.19f,.045f),new Color(1f,.77f,.30f),shade):Color.Lerp(new Color(.07f,.09f,.14f),new Color(.44f,.49f,.56f),shade);
                        float latch=Mathf.Sqrt(Mathf.Pow(x-.20f,2)+Mathf.Pow(y+.04f,2));
                        c=Color.Lerp(c,new Color(.07f,.055f,.045f),Ring(latch,.29f,.035f));
                        c=Color.Lerp(c,new Color(1f,.78f,.34f),Ring(latch,.25f,.035f));
                        c=Color.Lerp(c,new Color(.24f,.21f,.19f),Clamp((.22f-latch)*28)*.92f);
                        c=Color.Lerp(c,new Color(1f,.91f,.65f),Ring(r,.84f,.035f)*Clamp(.65f+y));
                        c.a=Clamp((.91f-r)*40);
                    }
                }
                else if(kind==2){c=Color.white;c.a=Ring(r,.72f,.105f)*.92f+Ring(r,.72f,.22f)*.08f;}
                else {c=Color.white;c.a=Mathf.Pow(Clamp(1-r),1.7f);}
                pixels[j*n+i]=(Color32)c;
            }
            tex.SetPixels32(pixels);tex.Apply();return tex;
        }
        private sealed class Scene : IDisposable
        {
            internal GameObject root;internal Texture2D[] textures=new Texture2D[4];internal Sprite[] sprites=new Sprite[4];internal SpriteRenderer[] particles;
            internal Scene(Renderer layer,int count)
            {
                try
                {
                    root=new GameObject("TrainersR09TransientVFX");particles=new SpriteRenderer[count];
                    for(int i=0;i<count;i++)
                    {var g=new GameObject("Particle"+i);g.transform.SetParent(root.transform,false);var sr=g.AddComponent<SpriteRenderer>();sr.enabled=false;if(layer!=null){sr.sortingLayerID=layer.sortingLayerID;sr.sortingOrder=layer.sortingOrder+22;}particles[i]=sr;}
                }
                catch{Dispose();throw;}
            }
            internal void Draw(int i,int shape,Vector3 pos,float size,Color color,float angle=0,float stretch=1)
            {
                if(sprites[shape]==null){textures[shape]=Texture(shape);sprites[shape]=Sprite.Create(textures[shape],new Rect(0,0,96,96),new Vector2(.5f,.5f),96f);}
                var sr=particles[i];sr.enabled=color.a>.001f;sr.sprite=sprites[shape];sr.color=color;sr.transform.position=pos;sr.transform.localScale=new Vector3(size*stretch,size,1);sr.transform.rotation=Quaternion.Euler(0,0,angle);
            }
            internal void Hide(){foreach(var p in particles)if(p!=null)p.enabled=false;}
            public void Dispose(){if(root!=null)UnityEngine.Object.Destroy(root);foreach(var s in sprites)if(s!=null)UnityEngine.Object.Destroy(s);foreach(var t in textures)if(t!=null)UnityEngine.Object.Destroy(t);}
        }
        private static Vector3 Foreground(Vector3 p){var cam=Camera.main;return cam==null?p:p-cam.transform.forward*.10f;}
        private static Color Tint(float r,float g,float b,float a)=>new Color(r,g,b,Clamp(a));
        private static bool UpdateShadow(Scene s,Vector3 start,Vector3 end,float h,float t)
        {
            s.Hide();const float flight=.25f;
            if(t<flight)
            {
                float q=Clamp(t/flight);Vector3 p=Vector3.Lerp(start,end,q);p.y+=Mathf.Sin(q*Mathf.PI)*h*.12f;
                // Trailing wisps move along the same path, not across the entire row.
                for(int i=0;i<12;i++)
                {float k=Clamp(q-i*.032f);Vector3 trail=Vector3.Lerp(start,end,k);trail.y+=Mathf.Sin(k*Mathf.PI)*h*.12f+Mathf.Sin(i*2.399f+t*28)*h*.065f;trail.z=p.z;float alpha=Clamp(q*18)*(1-i/12f)*.68f;s.Draw(i+1,3,trail,h*(.26f-i*.012f),Tint(.55f,.13f,.94f,alpha));}
                s.Draw(0,0,p,h*.48f,Color.white,t*430);s.Draw(13,2,p,h*.59f,Tint(.74f,.27f,1f,.55f),-t*470,.88f);
            }
            else
            {
                float q=Clamp((t-flight)/.13f);s.Draw(0,2,end,h*(.27f+q*.86f),Tint(.81f,.39f,1f,(1-q)*.8f));
                for(int i=0;i<12;i++){float a=i*Mathf.PI/6;Vector3 p=end+new Vector3(Mathf.Cos(a),Mathf.Sin(a),0)*h*q*.55f;s.Draw(i+1,3,p,h*(.23f-.11f*q),Tint(.60f,.15f,.97f,(1-q)*.88f));}
            }
            return true;
        }
        internal static IEnumerator ShadowBall(CharacterState caster,CharacterState target)
        {
            Scene scene=null;Vector3 start=Vector3.zero,end=Vector3.zero;float h=.5f;
            try
            {
                if(TrainersDragonBreathVfx.TryBounds(caster,out Bounds cb,out Renderer layer)&&TrainersDragonBreathVfx.TryBounds(target,out Bounds tb,out Renderer ignored))
                {float sign=tb.center.x>=cb.center.x?1:-1;h=Mathf.Clamp(cb.size.y,.4f,4f);start=Foreground(cb.center+new Vector3(sign*cb.extents.x*.72f,cb.extents.y*.21f,0));end=Foreground(tb.center);scene=new Scene(layer,14);}
            }catch(Exception e){Warn(e);}
            if(scene==null)yield break;
            try
            {
                for(float t=0;t<.38f;t+=Mathf.Max(.001f,Time.unscaledDeltaTime))
                {bool ok=true;try{UpdateShadow(scene,start,end,h,t);}catch(Exception e){Warn(e);ok=false;}if(!ok)break;yield return null;}
            }finally{scene.Dispose();}
        }
        private static void UpdateCapture(Scene s,Vector3 start,Vector3 end,float h,float t,int threshold)
        {
            s.Hide();Color gold=new Color(1f,.74f,.25f);Color light=new Color(1f,.96f,.65f);
            if(t<.27f)
            {
                float q=Clamp(t/.27f);Vector3 p=Vector3.Lerp(start,end,q);p.y+=Mathf.Sin(q*Mathf.PI)*h*.68f;
                for(int i=1;i<=9;i++){float k=Clamp(q-i*.042f);Vector3 trail=Vector3.Lerp(start,end,k);trail.y+=Mathf.Sin(k*Mathf.PI)*h*.68f;s.Draw(i,3,trail,h*(.18f-i*.009f),Tint(1f,.57f,.11f,(1-i/10f)*.72f));}
                s.Draw(0,1,p,h*.34f,Color.white,-t*1000);
            }
            else
            {
                float q=Clamp((t-.27f)/.40f);float power=threshold>=999?1.18f:1f;
                Vector3 p=end+new Vector3(0,-h*.16f,0);
                s.Draw(0,1,p,h*.34f, Tint(1,1,1,1-Clamp((q-.8f)*5)));
                float rad=h*(1.28f-.86f*q)*power;
                s.Draw(10,2,end,rad,Tint(gold.r,gold.g,gold.b,(1-q)*.94f),q*160);
                s.Draw(11,2,end,rad*.76f,Tint(light.r,light.g,light.b,(1-q)*.78f),-q*190,.82f);
                for(int i=1;i<=9;i++){float a=i*2*Mathf.PI/9+q*6;Vector3 mote=p+new Vector3(Mathf.Cos(a),Mathf.Sin(a),0)*rad*.53f;s.Draw(i,3,mote,h*.18f,Tint(1,.82f,.31f,1-q));}
                s.Draw(12,3,p,h*(.18f+.25f*Mathf.Sin(q*Mathf.PI)),Tint(1,.94f,.55f,Mathf.Sin(q*Mathf.PI)*.85f));
            }
        }
        internal static IEnumerator Capture(CharacterState target,int threshold)
        {
            Scene scene=null;Vector3 start=Vector3.zero,end=Vector3.zero;float h=.7f;
            try
            {
                if(TrainersDragonBreathVfx.TryBounds(target,out Bounds b,out Renderer layer))
                {h=Mathf.Clamp(b.size.y,.55f,4f);end=Foreground(b.center);start=end+new Vector3(-h*1.65f,h*.34f,0);scene=new Scene(layer,13);}
            }catch(Exception e){Warn(e);}
            if(scene==null)yield break;
            try
            {for(float t=0;t<.67f;t+=Mathf.Max(.001f,Time.unscaledDeltaTime)){bool ok=true;try{UpdateCapture(scene,start,end,h,t,threshold);}catch(Exception e){Warn(e);ok=false;}if(!ok)break;yield return null;}}
            finally{scene.Dispose();}
        }
    }
}
