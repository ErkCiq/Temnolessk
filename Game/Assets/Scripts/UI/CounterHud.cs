using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Temnolessk.UI
{
    // Retain the R1 entry point. The same HUD now lives for the full narrative scene.
    internal sealed class CounterHud
    {
        readonly CinematicSurface fade;
        readonly RectTransform panel, name, viewport, rule;
        readonly TMP_Text body, speaker;

        static void Place(RectTransform r,float l,float b,float right,float t)
        {
            r.anchorMin=new Vector2(l,b); r.anchorMax=new Vector2(right,t);
            r.offsetMin=r.offsetMax=Vector2.zero;
        }

        static void Control(Button button,float x)
        {
            Place((RectTransform)button.transform,x,.915f,x+.099f,.98f);
            Label(button,27);
        }

        internal static void Label(Button button,float max)
        {
            var label=button.GetComponentInChildren<TMP_Text>(true);
            if(!label) return;
            label.enableAutoSizing=true;
            label.fontSizeMin=20;
            label.fontSizeMax=max;
            label.textWrappingMode=TextWrappingModes.Normal;
            label.alignment=TextAlignmentOptions.Center;
        }

        public CounterHud(RectTransform hud,Image frame,RectTransform caption,RectTransform clip,
            TMP_Text text,Button toggle,Button next,Button[] choices)
        {
            panel=frame.rectTransform; name=caption; viewport=clip; body=text;
            foreach(string id in new[]{"Bottom shade","Top shade","Nameplate accent","Gold rule","Nameplate","Dialogue gradient"})
            {
                var old=hud.Find(id);
                if(old) old.gameObject.SetActive(false);
            }
            fade=CinematicSurface.Paint(frame,CinematicSurface.Kind.Dialogue);
            panel.SetAsFirstSibling();
            var header=DialogueStage.Create(hud,"Header fade",0,1);
            Place(header.rectTransform,0,.81f,1,1);
            header.transform.SetAsFirstSibling();
            CinematicSurface.Paint(header,CinematicSurface.Kind.Header);
            header.enabled=true;
            speaker=name.GetComponent<TMP_Text>();
            speaker.alignment=TextAlignmentOptions.Left;
            speaker.color=CinematicSurface.Gold;
            speaker.fontSizeMin=22; speaker.fontSizeMax=33; speaker.enableAutoSizing=true;
            var gem=DialogueStage.Create(name,"Brass diamond",0,0);
            Place(gem.rectTransform,0,.5f,0,.5f);
            gem.rectTransform.sizeDelta=new Vector2(10,10);
            gem.rectTransform.anchoredPosition=new Vector2(-22,0);
            gem.rectTransform.localRotation=Quaternion.Euler(0,0,45);
            gem.color=CinematicSurface.Gold; gem.enabled=true;
            var line=DialogueStage.Create(name,"Speaker rule",0,1);
            rule=line.rectTransform;
            line.color=new Color(.77f,.54f,.29f,.68f); line.enabled=true;
            body.color=new Color(1,.956f,.88f);
            body.lineSpacing=2;
            // Instance material only. Keep the shared TMP atlas and the other labels untouched.
            if (body.fontSharedMaterial && body.fontSharedMaterial.HasProperty("_OutlineWidth"))
            {
                body.outlineColor=new Color32(15,9,7,255);
                body.outlineWidth=.105f;
            }
            Control(toggle,.645f);
            Control(hud.Find("History").GetComponent<Button>(),.755f);
            Control(hud.Find("Menu").GetComponent<Button>(),.865f);
            Label(next,29);
            for(int i=0;i<choices.Length;i++)
            {
                Label(choices[i],29);
                Choice((RectTransform)choices[i].transform,i,choices.Length);
            }
        }

        public void Layout()
        {
            float scale=DialoguePreferences.TextScale;
            body.fontSize=36*scale;
            var parent=(RectTransform)viewport.parent;
            float height=Mathf.Max(1,parent.rect.height);
            float width=Mathf.Max(1,parent.rect.width);
            float wanted=body.GetPreferredValues(body.text,width*.84f,0).y+12;
            // Expand for wrapped passages up to the reading preference, then use the existing ScrollRect.
            float limit=DialoguePreferences.Height-.035f+.105f*Mathf.Max(0,scale-1);
            float top=.104f+Mathf.Clamp(wanted/height,.059f*scale,limit);
            Place(viewport,.08f,.104f,.92f,top);
            float caption=top+.006f;
            float nameWidth=Mathf.Clamp((speaker.preferredWidth+12)/width,.034f,.39f);
            Place(name,.09f,caption,.09f+nameWidth,caption+.044f);
            Place(rule,1,.5f,1,.5f);
            rule.offsetMin=new Vector2(9,-.75f);
            rule.offsetMax=new Vector2((.83f-nameWidth)*width,.75f);
            float solid=top+(name.gameObject.activeSelf ? .04f : 0);
            Place(panel,0,0,1,solid+.185f);
            fade.SetFade(solid/(solid+.185f));
        }

        public static void Next(Button button,string title)
        {
            float width=title=="Далее" ? .105f : Mathf.Clamp(.07f+.009f*title.Length,.16f,.66f);
            Place((RectTransform)button.transform,.94f-width,.017f,.94f,.086f);
        }

        public static void Choice(RectTransform r,int i,int count)
        {
            float step=.887f/count;
            Place(r,.06f+i*step,.017f,.06f+(i+1)*step-.007f,.086f);
        }
    }
}
