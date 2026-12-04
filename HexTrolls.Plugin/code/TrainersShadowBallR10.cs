using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.UI;
using TrainworksReloaded.Core.Interfaces;

namespace HexTrolls.Plugin.code
{
    // Screen-space overlay avoids the default world SpriteRenderer shader/sorting/camera layer issue.
    // Native strike trigger is a second dispatch route if the direct damage coroutine is not used.
    internal static class TrainersShadowBallR10
    {
        private sealed class Recent { internal CharacterState target; internal float time; internal bool strike; }
        private static readonly ConditionalWeakTable<CharacterState,Recent> recent=new ConditionalWeakTable<CharacterState,Recent>();
        private static bool logged, warned, skipped;
        private static void Warn(string text){if(!warned){warned=true;Plugin.Logger.LogWarning("[TrainersShadowBall R10] "+text);}}
        private static bool Project(Camera camera,Vector3 point,out Vector3 screen)
        {
            screen=camera.WorldToScreenPoint(point);
            return screen.z>0 && screen.x>=-32 && screen.x<=Screen.width+32 && screen.y>=-32 && screen.y<=Screen.height+32;
        }
        private static Camera FindCamera(Vector3 a,Vector3 b,Renderer layer)
        {
            Camera best=null; float score=float.MinValue;
            foreach(var cam in Camera.allCameras)
            {
                if(cam==null||!cam.isActiveAndEnabled||cam.targetTexture!=null)continue;
                if(!Project(cam,a,out Vector3 x)||!Project(cam,b,out Vector3 y))continue;
                float n=0;
                if(layer!=null && (cam.cullingMask & (1<<layer.gameObject.layer))!=0)n+=100;
                if(cam==Camera.main)n+=20;
                n+=Mathf.Min(10,Vector2.Distance(new Vector2(x.x,x.y),new Vector2(y.x,y.y))/50);
                if(n>score){score=n;best=cam;}
            }
            return best;
        }
        private sealed class Overlay:IDisposable
        {
            internal GameObject root; internal Image[] images; internal Texture2D[] tex=new Texture2D[7]; internal Sprite[] sprites=new Sprite[7];
            internal Overlay()
            {
                try
                {
                    root=new GameObject("TrainersShadowBallR10",typeof(RectTransform),typeof(Canvas));
                    var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=32000;canvas.pixelPerfect=false;
                    images=new Image[14];
                    for(int i=0;i<images.Length;i++)
                    {
                        var child=new GameObject("ShadowParticle"+i,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));
                        child.transform.SetParent(root.transform,false);var im=child.GetComponent<Image>();im.raycastTarget=false;im.enabled=false;
                        im.rectTransform.anchorMin=Vector2.zero;im.rectTransform.anchorMax=Vector2.zero;im.rectTransform.pivot=new Vector2(.5f,.5f);images[i]=im;
                    }
                }catch{Dispose();throw;}
            }
            internal void Draw(int i,int kind,Vector2 pos,float size,Color color,float angle=0,float stretch=1)
            {
                if(sprites[kind]==null){tex[kind]=kind>=4?MakeShape(kind):TrainersCustomCombatVfx.Texture(kind);sprites[kind]=Sprite.Create(tex[kind],new Rect(0,0,96,96),new Vector2(.5f,.5f),96f);}
                var im=images[i];im.sprite=sprites[kind];im.color=color;im.enabled=color.a>.001f;
                im.rectTransform.anchoredPosition=pos;im.rectTransform.sizeDelta=new Vector2(size*stretch,size);im.rectTransform.localRotation=Quaternion.Euler(0,0,angle);
            }
            internal void Hide(){foreach(var im in images)im.enabled=false;}
            public void Dispose(){if(root!=null)UnityEngine.Object.Destroy(root);foreach(var s in sprites)if(s!=null)UnityEngine.Object.Destroy(s);foreach(var t in tex)if(t!=null)UnityEngine.Object.Destroy(t);}
        }
        // R12: a dark crescent and a narrow silk strand, generated without native prefabs.
        private static Texture2D MakeShape(int kind)
        {
            const int n=96;
            var tex=new Texture2D(n,n,TextureFormat.RGBA32,false);
            tex.filterMode=FilterMode.Bilinear;tex.wrapMode=TextureWrapMode.Clamp;
            var pixels=new Color32[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++)
            {
                float a=(x+.5f)/n*2-1,b=(y+.5f)/n*2-1;
                Color c;
                if(kind==4)
                {
                    float outer=1-Mathf.Sqrt(Mathf.Pow((a+.06f)/.81f,2)+Mathf.Pow(b/.92f,2));
                    float inner=Mathf.Sqrt(Mathf.Pow((a+.45f)/.81f,2)+Mathf.Pow(b/.93f,2))-1;
                    float edge=Mathf.Min(outer,inner);
                    c=Color.Lerp(new Color(.27f,.09f,.39f),new Color(.012f,.008f,.022f),Mathf.Clamp01(edge*18));
                    c.a=Mathf.Clamp01(edge*45);
                }
                else if(kind==6) // Pair of narrow, angled crimson predator eyes.
                {
                    float ex=Mathf.Abs(a)-.45f;
                    float u=ex/.38f;
                    float v=(b-.13f*Mathf.Abs(a)+.055f)/.24f;
                    float lens=1-Mathf.Abs(u)*.92f-Mathf.Abs(v)*1.16f;
                    float core=Mathf.Clamp01(lens*7);
                    float halo=Mathf.Clamp01((lens+.25f)*1.6f)*.42f;
                    float slit=Mathf.Clamp01((.065f-Mathf.Abs(ex))*70)*Mathf.Clamp01(lens*8);
                    c=Color.Lerp(new Color(.24f,.005f,.018f),new Color(.77f,.035f,.045f),core*.82f);
                    c=Color.Lerp(c,new Color(.055f,.002f,.006f),slit*.85f);
                    c.a=Mathf.Max(core,halo);
                }
                else
                {
                    c=new Color(.96f,.97f,1f,Mathf.Clamp01((.15f-Mathf.Abs(b))*12)*Mathf.Clamp01((1-Mathf.Abs(a))*9));
                }
                pixels[y*n+x]=(Color32)c;
            }
            tex.SetPixels32(pixels);tex.Apply();return tex;
        }
        private static void Strand(Overlay scene,int i,Vector2 start,Vector2 end,float width,Color tint)
        {
            Vector2 d=end-start;
            scene.Draw(i,5,(start+end)*.5f,width,tint,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg,Mathf.Max(1,d.magnitude/width));
        }
        internal static IEnumerator PlayAbility(CharacterState caster,CharacterState target,int kind)
        {
            if(caster==null||target==null||caster==target||caster.PreviewMode||target.PreviewMode)yield break;
            Overlay scene=null;Vector2 a=Vector2.zero,b=Vector2.zero;float h=80;
            try
            {
                if(TrainersDragonBreathVfx.TryBounds(caster,out Bounds cb,out Renderer layer)&&TrainersDragonBreathVfx.TryBounds(target,out Bounds tb,out Renderer ignored))
                {
                    float sign=tb.center.x>=cb.center.x?1:-1;
                    Vector3 origin=cb.center+new Vector3(sign*cb.extents.x*.65f,cb.extents.y*.12f,0);
                    var cam=FindCamera(origin,tb.center,layer);
                    if(cam!=null)
                    {
                        a=cam.WorldToScreenPoint(origin);b=cam.WorldToScreenPoint(tb.center+Vector3.up*tb.extents.y*(kind==2?.50f:0));
                        var top=cam.WorldToScreenPoint(tb.center+Vector3.up*tb.extents.y);
                        var bottom=cam.WorldToScreenPoint(tb.center-Vector3.up*tb.extents.y);
                        h=Mathf.Clamp(Mathf.Abs(top.y-bottom.y),Screen.height*.065f,Screen.height*.23f);
                        scene=new Overlay();
                    }
                }
            }catch(Exception e){Warn("Ability setup failed: "+e);}
            if(scene==null)yield break;
            try
            {
                for(float t=0;t<.48f;t+=Mathf.Max(.001f,Time.unscaledDeltaTime))
                {
                    bool ok=true;
                    try
                    {
                        scene.Hide();float q=Mathf.Clamp01(t/.22f);
                        Vector2 pos=Vector2.Lerp(a,b,q);
                        if(kind==1)
                        {
                            if(t<.22f)
                            {
                                for(int j=0;j<3;j++)
                                {
                                    Vector2 end=pos+Vector2.up*((j-1)*h*.075f*q);
                                    Vector2 mid=Vector2.Lerp(a,end,.55f)+Vector2.up*(Mathf.Sin(t*24+j)*h*.06f);
                                    Strand(scene,j*2,a,mid,Mathf.Max(4,h*.045f),new Color(.95f,.98f,1,.85f));
                                    Strand(scene,j*2+1,mid,end,Mathf.Max(4,h*.045f),Color.white);
                                }
                            }
                            else
                            {
                                float f=1-Mathf.Clamp01((t-.22f)/.26f);
                                for(int j=0;j<5;j++)
                                {
                                    Vector2 center=b+Vector2.up*((j-2)*h*.12f);
                                    scene.Draw(j,2,center,h*.25f,new Color(.93f,.97f,1,f*.85f),j%2==0?15:-15,2.6f);
                                }
                            }
                        }
                        else
                        {
                            if(t<.22f)
                            {
                                for(int j=0;j<4;j++)
                                {
                                    Vector2 p=Vector2.Lerp(a,b,Mathf.Clamp01(q-j*.12f));
                                    scene.Draw(j,2,p,h*(.35f+j*.10f),new Color(.73f,.38f,1f,.70f*(1-j*.15f)),0,.65f);
                                }
                            }
                            else
                            {
                                float f=Mathf.Clamp01((t-.22f)/.26f);
                                for(int j=0;j<3;j++)scene.Draw(j,2,b,h*(.30f+j*.17f+f*.22f),new Color(.75f,.42f,1,(1-f)*.82f),j*30,1.2f);
                            }
                        }
                    }catch(Exception e){Warn("Ability draw failed: "+e);ok=false;}
                    if(!ok)break;yield return null;
                }
            }finally{scene.Dispose();}
        }
        private sealed class MarkEyes : IDisposable
        {
            internal CharacterState target;
            internal Overlay scene;
            public void Dispose(){scene?.Dispose();}
        }
        internal static IEnumerator PlayMarkEyes(IEnumerable<CharacterState> targets)
        {
            var eyes=new List<MarkEyes>();
            try
            {
                try
                {
                    foreach(var target in targets)
                        if(target!=null && target.IsAlive && !target.PreviewMode)
                            eyes.Add(new MarkEyes{target=target,scene=new Overlay()});
                }catch(Exception e){Warn("Mark eyes setup: "+e.Message);}
                if(eyes.Count==0)yield break;
                for(float t=0;t<.92f;t+=Mathf.Max(.001f,Time.unscaledDeltaTime))
                {
                    float alpha=Mathf.Clamp01(t/.14f)*Mathf.Clamp01((.92f-t)/.27f);
                    foreach(var eye in eyes)
                    {
                        try
                        {
                            eye.scene.Hide();
                            if(!eye.target.IsAlive || !TrainersDragonBreathVfx.TryBounds(eye.target,out Bounds b,out Renderer layer))continue;
                            var top=b.center+Vector3.up*b.extents.y;
                            var cam=FindCamera(b.center,top,layer);
                            if(cam==null)continue;
                            Vector2 center=cam.WorldToScreenPoint(top);
                            Vector2 bottom=cam.WorldToScreenPoint(b.center-Vector3.up*b.extents.y);
                            float h=Mathf.Clamp(Vector2.Distance(center,bottom),Screen.height*.055f,Screen.height*.22f);
                            center+=Vector2.up*h*.10f;
                            eye.scene.Draw(0,6,center,h*.48f,new Color(1,1,1,alpha*(.91f+.09f*Mathf.Sin(t*14))),0,1.7f);
                        }catch(Exception e){Warn("Mark eyes draw: "+e.Message);}
                    }
                    yield return null;
                }
            }finally{foreach(var eye in eyes)eye.Dispose();}
        }
        private static Vector2 Point(Vector2 a,Vector2 b,float q,float h)
        {var p=Vector2.Lerp(a,b,Mathf.Clamp01(q));p.y+=Mathf.Sin(Mathf.Clamp01(q)*Mathf.PI)*h*.16f;return p;}
        internal static IEnumerator Play(CharacterState caster,CharacterState target,bool strike)
        {
            if(caster==null||target==null||caster==target||caster.PreviewMode||target.PreviewMode)yield break;
            // Pair the two routes once, never suppress consecutive hits on the same route.
            if(recent.TryGetValue(caster,out Recent prev)&&prev.target==target&&prev.strike!=strike&&Time.unscaledTime-prev.time<1.25f)
            {recent.Remove(caster);yield break;}
            Overlay scene=null;Vector2 a=Vector2.zero,b=Vector2.zero;float h=80;
            try
            {
                if(TrainersDragonBreathVfx.TryBounds(caster,out Bounds cb,out Renderer layer)&&TrainersDragonBreathVfx.TryBounds(target,out Bounds tb,out Renderer ignored))
                {
                    float sign=tb.center.x>=cb.center.x?1:-1;
                    Vector3 origin=cb.center+new Vector3(sign*cb.extents.x*.65f,cb.extents.y*.18f,0);
                    var cam=FindCamera(origin,tb.center,layer);
                    if(cam!=null)
                    {
                        a=cam.WorldToScreenPoint(origin);b=cam.WorldToScreenPoint(tb.center);
                        var top=cam.WorldToScreenPoint(cb.center+Vector3.up*cb.extents.y);
                        var bottom=cam.WorldToScreenPoint(cb.center-Vector3.up*cb.extents.y);
                        h=Mathf.Clamp(Mathf.Abs(top.y-bottom.y),Screen.height*.075f,Screen.height*.25f);
                        scene=new Overlay();
                    }
                    else Warn("No visible combat camera for source and target.");
                }
                else Warn("No character bounds; native attack fallback may be needed.");
            }catch(Exception e){Warn("Setup failed: "+e);}
            if(scene==null)yield break;
            recent.Remove(caster);recent.Add(caster,new Recent{target=target,time=Time.unscaledTime,strike=strike});
            if(!logged){logged=true;Plugin.Logger.LogInfo("[TrainersShadowBall R10] Playing via "+(strike?"native strike":"direct damage")+"; screen origin="+a+" target="+b+"; foreground canvas active.");}
            try
            {
                for(float t=0;t<.43f;t+=Mathf.Max(.001f,Time.unscaledDeltaTime))
                {
                    bool ok=true;
                    try
                    {
                        scene.Hide();
                        if(t<.28f)
                        {
                            float q=t/.28f;var pos=Point(a,b,q,h);
                            for(int i=1;i<=12;i++){float k=Mathf.Max(0,q-i*.035f);var p=Point(a,b,k,h);p.y+=Mathf.Sin(i*2.399f+t*28)*h*.045f;scene.Draw(i,3,p,h*(.28f-i*.012f),new Color(.22f,.08f,.34f,Mathf.Clamp01(q*20)*(1-i/13f)*.48f));}
                            float angle=Mathf.Atan2(b.y-a.y,b.x-a.x)*Mathf.Rad2Deg;
                            scene.Draw(0,4,pos,h*.78f,Color.white,angle-18);
                            scene.Draw(13,4,Point(a,b,Mathf.Max(0,q-.11f),h),h*.74f,new Color(.65f,.42f,.83f,.28f),angle-18);
                        }
                        else
                        {
                            float q=Mathf.Clamp01((t-.28f)/.15f);scene.Draw(0,4,b,h*(.75f+q*.20f),new Color(1,1,1,(1-q)*.86f),Mathf.Atan2(b.y-a.y,b.x-a.x)*Mathf.Rad2Deg-18);
                            for(int i=1;i<=12;i++){float angle=i*Mathf.PI/6;var p=b+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*h*q*.57f;scene.Draw(i,3,p,h*(.25f-q*.12f),new Color(.27f,.09f,.40f,(1-q)*.70f));}
                        }
                    }catch(Exception e){Warn("Draw failed: "+e);recent.Remove(caster);ok=false;}
                    if(!ok)break;
                    yield return null;
                }
            }finally{scene.Dispose();}
        }
        internal static void NoTarget(){if(!skipped){skipped=true;Plugin.Logger.LogWarning("[TrainersShadowBall R10] Native strike invoked without last attacked character.");}}
    }
    // Cosmetic companion to the existing native Mark effect, not a new character trigger.
    public sealed class CardEffectTrainersMarkEyes : CardEffectBase
    {
        public override bool CanApplyInPreviewMode=>false;
        public override PropDescriptions CreateEditorInspectorDescriptions()=>new PropDescriptions();
        public override bool TestEffect(CardEffectState state,CardEffectParams args,ICoreGameManagers core)
        {var save=core?.GetSaveManager();return save!=null&&!save.PreviewMode&&args?.targets!=null;}
        public override IEnumerator ApplyEffect(CardEffectState state,CardEffectParams args,ICoreGameManagers core,ISystemManagers systems)
        {if(TestEffect(state,args,core))yield return TrainersShadowBallR10.PlayMarkEyes(args.targets);}
    }
    public sealed class CardEffectTrainersShadowBallR10 : CardEffectBase
    {
        public override bool CanApplyInPreviewMode=>false;
        public override PropDescriptions CreateEditorInspectorDescriptions()=>new PropDescriptions();
        public override bool TestEffect(CardEffectState state,CardEffectParams args,ICoreGameManagers core)
        {var save=core?.GetSaveManager();return save!=null&&!save.PreviewMode&&args?.selfTarget!=null;}
        public override IEnumerator ApplyEffect(CardEffectState state,CardEffectParams args,ICoreGameManagers core,ISystemManagers systems)
        {
            var save=core?.GetSaveManager();if(save==null||save.PreviewMode||args?.selfTarget==null)yield break;
            CharacterState target=null;if(args.targets!=null)foreach(var t in args.targets)if(t!=null&&t!=args.selfTarget){target=t;break;}
            if(target==null){TrainersShadowBallR10.NoTarget();yield break;}
            int kind=state.GetParamInt();
            if(kind==1||kind==2)yield return TrainersShadowBallR10.PlayAbility(args.selfTarget,target,kind);
            else yield return TrainersShadowBallR10.Play(args.selfTarget,target,true);
        }
    }
}
