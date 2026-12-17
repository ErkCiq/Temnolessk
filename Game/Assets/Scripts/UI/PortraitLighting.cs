using UnityEngine;
using UnityEngine.UI;
using Temnolessk.Gameplay.Narrative;

namespace Temnolessk.UI
{
    // One reusable pair of portrait layers. The HUD stays above CharacterLayer.
    internal sealed class PortraitLighting
    {
        readonly Image[] faces = new Image[2];
        readonly Image[] lights = new Image[2];
        readonly Image[] dust = new Image[12];
        readonly Texture2D texture;
        readonly Sprite halo;
        int front;
        float time, blend, opacity, target, brightness = 1, mood = 1;
        bool inside;

        public PortraitLighting(Transform layer)
        {
            texture = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[4096];
            for (int i=0; i<pixels.Length; ++i)
            {
                float x=(i%64-31.5f)/32, y=(i/64-31.5f)/32;
                pixels[i]=new Color(1,1,1,Mathf.Pow(Mathf.Max(0,1-x*x-y*y),4));
            }
            texture.SetPixels32(pixels);
            texture.Apply(false);
            halo = Sprite.Create(texture, new Rect(0,0,64,64), new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
            for (int i=0;i<2;i++)
            {
                lights[i]=DialogueStage.Create(layer,"Warm light "+i,0,1);
                lights[i].sprite=halo;
                var r=lights[i].rectTransform;
                var center=i==0 ? new Vector2(.089f,.735f) : new Vector2(.035f,.585f);
                r.anchorMin=center-new Vector2(.125f,.22f);
                r.anchorMax=center+new Vector2(.125f,.22f);
            }
            for(int i=0;i<dust.Length;++i)
            {
                var img=dust[i]=DialogueStage.Create(layer,"Mote "+i,0,1);
                img.sprite=halo;
                img.rectTransform.anchorMin=img.rectTransform.anchorMax=new Vector2(.34f,.55f);
                img.rectTransform.sizeDelta=Vector2.one*(6+i%4);
            }
            // Clip both portraits together at the back edge of the counter, even with HUD hidden.
            var rail=new GameObject("Counter edge",typeof(RectTransform),typeof(RectMask2D));
            rail.layer=layer.gameObject.layer;
            var clip=(RectTransform)rail.transform;
            clip.SetParent(layer,false);
            clip.anchorMin=new Vector2(0,.218f);
            clip.anchorMax=Vector2.one;
            clip.offsetMin=clip.offsetMax=Vector2.zero;
            for(int i=0;i<2;++i)
            {
                var face=faces[i]=DialogueStage.Create(clip,"Portrait "+i,.46f,.95f);
                face.preserveAspect=true;
                face.rectTransform.anchorMin=new Vector2(.46f,-.024f);
                face.rectTransform.anchorMax=new Vector2(.84f,.885f);
            }
        }

        public void Show(Sprite sprite, bool active, bool restored, DialogueVisual cue)
        {
            inside=active;
            bool animate=DialoguePreferences.Transitions && !restored && active;
            foreach(var light in lights) light.enabled=active;
            foreach(var particle in dust) particle.enabled=active && DialoguePreferences.Transitions;
            target=sprite ? 1f : 0f;
            mood=cue==DialogueVisual.Dim ? .83f : 1f;
            if(sprite && faces[front].sprite!=sprite)
            {
                if(blend<.5f && faces[1-front].sprite) front=1-front;
                front=1-front;
                faces[front].sprite=sprite;
                faces[front].transform.SetAsLastSibling();
                blend=opacity>0 && animate ? 0 : 1;
            }
            if(!animate) { opacity=target; blend=1; brightness=mood; }
            Tick(0);
        }

        public void Tick(float dt)
        {
            if(!inside && opacity<=0 && !faces[front].enabled) return;
            bool motion=DialoguePreferences.Transitions;
            if(motion) time+=Mathf.Min(dt,.05f);
            else { blend=1; opacity=target; brightness=mood; }
            opacity=Mathf.MoveTowards(opacity,target,dt*3.2f);
            brightness=Mathf.MoveTowards(brightness,mood,dt*.8f);
            blend=Mathf.MoveTowards(blend,1,dt*5);
            float mix=Mathf.SmoothStep(0,1,blend);
            float fade=Mathf.SmoothStep(0,1,opacity);
            for(int i=0;i<2;i++)
            {
                var face=faces[i];
                float a=fade*(i==front ? mix : 1-mix);
                face.enabled=a>0 && face.sprite!=null;
                if(face.enabled)
                {
                    face.color=new Color(.94f*brightness,.875f*brightness,.805f*brightness,a);
                    face.rectTransform.anchoredPosition=new Vector2(0,(motion ? 2.2f*Mathf.Sin(time*1.6f) : 0)-9*(1-fade));
                }
                float flicker=motion ? .018f*Mathf.Sin(time*5+i)+.009f*Mathf.Sin(time*11+3*i) : 0;
                lights[i].color=new Color(1,.55f,.19f,(.125f+flicker)*brightness);
            }
            for(int i=0;i<dust.Length;i++)
            {
                var img=dust[i];
                img.enabled=motion && inside;
                if (!img.enabled) continue;
                float phase=Mathf.Repeat(i*.618f+time*(.023f+i*.001f),1);
                img.rectTransform.anchoredPosition=new Vector2((i*137%510)-255+16*Mathf.Sin(time*.42f+i),phase*420-120);
                img.color=new Color(1,.81f,.5f,.35f*Mathf.Sin(phase*Mathf.PI));
            }
        }

        public void Dispose()
        {
            if(halo) Object.Destroy(halo);
            if(texture) Object.Destroy(texture);
        }
    }
}
