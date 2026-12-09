using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace Temnolessk.UI
{
    // Shared view for the main menu and the in-game pause menu. Runtime-only UI, no scene edits.
    internal sealed class SettingsPanel
    {
        private readonly RectTransform root,card;
        private readonly Button template;
        private readonly TMP_Text font;
        private readonly Action back,changed;
        private RectTransform page,popup;
        private readonly Button[] tabs=new Button[3];
        private int tab;
        private DialoguePreferences.Video draft,previous;
        private bool confirming;
        private float deadline;
        private TMP_Text countdown;
        private Selectable[] blockedControls;
        private bool[] controlStates;
        private static readonly Color Gold=new Color(.80f,.66f,.43f),Paper=new Color(.96f,.89f,.76f),Ink=new Color(.075f,.045f,.045f),Muted=new Color(.70f,.63f,.55f),Wine=new Color(.32f,.11f,.16f);
        internal RectTransform Root=>root;
        internal SettingsPanel(RectTransform parent,Button style,TMP_Text bodyFont,Action onBack,Action onChanged)
        {
            template=style;font=bodyFont;back=onBack;changed=onChanged;
            root=Rect(parent,"Settings",0,0,1,1);ImageAt(root,new Color(0,0,0,.88f),true);
            card=Rect(root,"Settings panel",.12f,.09f,.88f,.91f);Frame(card,Ink);
            Label(card,"Heading","Настройки",.06f,.88f,.94f,.99f,46,Gold,TextAlignmentOptions.Center);
            string[] names={"Графика","Интерфейс","Аудио"};
            for(int i=0;i<3;i++){int k=i;float x=.06f+i*.30f;tabs[i]=ButtonAt(card,"Tab "+i,names[i],x,.775f,x+.28f,.865f,()=>Select(k),34);}
            ButtonAt(card,"Defaults","По умолчанию",.06f,.035f,.37f,.115f,ResetTab,28);
            ButtonAt(card,"Back","Назад",.67f,.035f,.94f,.115f,()=>back?.Invoke(),30);
            root.gameObject.SetActive(false);
        }
        internal void Prepare(){draft=DialoguePreferences.CurrentVideo;Select(tab);}
        internal void Tick()
        {if(!confirming)return;float left=deadline-Time.realtimeSinceStartup;if(left<=0){RevertVideo();return;}if(countdown)countdown.text="Сохранить параметры экрана?\nАвтоматический возврат через "+Mathf.CeilToInt(left)+" с.";}
        internal bool HandleEscape(){if(confirming){RevertVideo();return true;}if(popup){ClosePopup();return true;}return false;}
        internal void BeforeClose(){if(confirming)RevertVideo();ClosePopup();DialoguePreferences.Flush();}
        private void Select(int value)
        {
            if(confirming)return;ClosePopup();tab=value;
            if(page){page.gameObject.SetActive(false);UnityEngine.Object.Destroy(page.gameObject);}
            page=Rect(card,"Tab content",.06f,.14f,.94f,.75f);
            for(int i=0;i<tabs.Length;i++){var c=tabs[i].colors;c.normalColor=i==tab?Color.white:new Color(.65f,.58f,.54f);tabs[i].colors=c;tabs[i].interactable=i!=tab;c.disabledColor=Color.white;tabs[i].colors=c;}
            if(tab==0)GraphicsPage();else if(tab==1)InterfacePage();else AudioPage();
        }
        private void ResetTab()
        {
            if(confirming)return;
            if(tab==0)draft=DialoguePreferences.DefaultVideo;
            else if(tab==1){DialoguePreferences.ResetInterface();changed?.Invoke();}
            else DialoguePreferences.ResetAudio();
            Select(tab);
        }
        private void GraphicsPage()
        {
            var modes=new[]{FullScreenMode.ExclusiveFullScreen,FullScreenMode.FullScreenWindow,FullScreenMode.Windowed};
            int mi=Array.IndexOf(modes,draft.Mode);if(mi<0){mi=1;draft.Mode=modes[mi];}
            Choice("Режим экрана",.86f,new[]{"Полноэкранный","Без рамки","Оконный"},mi,i=>{draft.Mode=modes[i];});
            var sizes=Screen.resolutions.Select(r=>new Vector2Int(r.width,r.height)).Concat(new[]{new Vector2Int(Screen.width,Screen.height)}).Where(v=>v.x>=640&&v.y>=360).Distinct().OrderBy(v=>v.x).ThenBy(v=>v.y).ToList();
            if(sizes.Count==0)sizes.Add(new Vector2Int(1280,720));
            int ri=sizes.FindIndex(v=>v.x==draft.Width&&v.y==draft.Height);if(ri<0){ri=sizes.Count-1;draft.Width=sizes[ri].x;draft.Height=sizes[ri].y;}
            Choice("Разрешение",.67f,sizes.Select(v=>v.x+" x "+v.y).ToArray(),ri,i=>{draft.Width=sizes[i].x;draft.Height=sizes[i].y;});
            int[] rates={30,60,120,144,240,-1};int fi=Array.IndexOf(rates,draft.FPS);if(fi<0){fi=1;draft.FPS=rates[fi];}
            Choice("Ограничение FPS",.48f,new[]{"30 FPS","60 FPS","120 FPS","144 FPS","240 FPS","Без ограничений"},fi,i=>draft.FPS=rates[i]);
            ToggleRow("Вертикальная синхронизация",.29f,draft.VSync,v=>draft.VSync=v);
            Label(page,"Hint","При включённой синхронизации лимит FPS определяется частотой экрана.",0,.13f,.64f,.29f,25,Muted,TextAlignmentOptions.Left);
            ButtonAt(page,"Apply","Применить",.69f,.02f,1,.15f,ApplyVideo,30);
#if UNITY_EDITOR
            Label(page,"Editor note","Режим экрана и разрешение проверяются в сборке.",0,0,.66f,.12f,22,Muted,TextAlignmentOptions.Left);
#endif
        }
        private void InterfacePage()
        {
            SliderRow("Размер текста",.87f,75,175,DialoguePreferences.TextScale*100,5,"%",v=>{DialoguePreferences.Set(DialoguePreferences.Height,DialoguePreferences.Opacity,v/100);changed?.Invoke();});
            SliderRow("Высота окна",.70f,18,45,DialoguePreferences.Height*100,1,"%",v=>{DialoguePreferences.Set(v/100,DialoguePreferences.Opacity,DialoguePreferences.TextScale);changed?.Invoke();});
            SliderRow("Непрозрачность окна",.53f,20,100,DialoguePreferences.Opacity*100,5,"%",v=>{DialoguePreferences.Set(DialoguePreferences.Height,v/100,DialoguePreferences.TextScale);changed?.Invoke();});
            SliderRow("Скорость текста",.36f,10,120,DialoguePreferences.TextSpeed,5," симв./сек.",DialoguePreferences.SetSpeed);
            ToggleRow("Мгновенное появление текста",.18f,DialoguePreferences.InstantText,DialoguePreferences.SetInstant);
            ToggleRow("Плавные переходы",.02f,DialoguePreferences.Transitions,DialoguePreferences.SetTransitions);
        }
        private void AudioPage()
        {
            SliderRow("Общая громкость",.84f,0,100,DialoguePreferences.Master*100,1,"%",v=>DialoguePreferences.SetMaster(v/100));
            SliderRow("Музыка",.61f,0,100,DialoguePreferences.Music*100,1,"%",v=>DialoguePreferences.SetMusic(v/100));
            ToggleRow("Музыка во время паузы",.35f,DialoguePreferences.MusicDuringPause,DialoguePreferences.SetPauseMusic);
            Label(page,"Audio note","Отдельная громкость эффектов появится после подключения звуков боя и окружения.",0,.03f,1,.28f,29,Muted,TextAlignmentOptions.TopLeft);
        }
        private void ApplyVideo()
        {
            previous=DialoguePreferences.CurrentVideo;DialoguePreferences.ApplyVideo(draft);
#if UNITY_EDITOR
            DialoguePreferences.SaveVideo(draft);return;
#else
            ClosePopup();BlockControls();confirming=true;deadline=Time.realtimeSinceStartup+12;
            popup=Rect(card,"Video confirmation",0,0,1,1);ImageAt(popup,new Color(0,0,0,.85f),true);
            var p=Rect(popup,"Confirm",.16f,.28f,.84f,.72f);Frame(p,Ink);
            countdown=Label(p,"Question","",.06f,.42f,.94f,.94f,36,Paper,TextAlignmentOptions.Center);
            ButtonAt(p,"Keep","Сохранить",.06f,.08f,.48f,.33f,()=>{DialoguePreferences.SaveVideo(draft);confirming=false;ClosePopup();},30);
            ButtonAt(p,"Revert","Отменить",.52f,.08f,.94f,.33f,RevertVideo,30);Tick();
#endif
        }
        private void RevertVideo(){DialoguePreferences.ApplyVideo(previous);draft=previous;confirming=false;ClosePopup();Select(0);}
        private void SliderRow(string name,float y,float min,float max,float initial,float step,string suffix,Action<float> apply)
        {
            Label(page,name,name,0,y,.43f,y+.125f,31,Paper,TextAlignmentOptions.Left);
            var value=Label(page,name+" value",Mathf.RoundToInt(initial)+suffix,.79f,y,1,y+.125f,27,Gold,TextAlignmentOptions.Right);
            var r=Rect(page,name+" slider",.45f,y+.015f,.77f,y+.105f);
            ImageAt(r,new Color(0,0,0,0),true);
            var track=Rect(r,"Track",.035f,.37f,.965f,.63f);ImageAt(track,new Color(.27f,.20f,.16f),false);
            var fillArea=Rect(r,"Fill area",.035f,.37f,.965f,.63f);var fill=Rect(fillArea,"Fill",0,0,1,1);ImageAt(fill,Wine,false);
            var handleArea=Rect(r,"Handle area",.035f,0,.965f,1);var handle=Rect(handleArea,"Handle",0,.08f,0,.92f);handle.sizeDelta=new Vector2(23,0);var hi=ImageAt(handle,Gold,true);
            var slider=r.gameObject.AddComponent<Slider>();slider.fillRect=fill;slider.handleRect=handle;slider.targetGraphic=hi;slider.minValue=min;slider.maxValue=max;slider.wholeNumbers=true;slider.SetValueWithoutNotify(initial);
            slider.onValueChanged.AddListener(v=>{float n=Mathf.Clamp(Mathf.Round((v-min)/step)*step+min,min,max);slider.SetValueWithoutNotify(n);value.text=Mathf.RoundToInt(n)+suffix;apply(n);});
        }
        private void ToggleRow(string name,float y,bool initial,Action<bool> apply)
        {
            Label(page,name,name,0,y,.73f,y+.13f,31,Paper,TextAlignmentOptions.Left);
            bool current=initial;TMP_Text label=null;
            var b=ButtonAt(page,name+" toggle",current?"Вкл.":"Выкл.",.77f,y+.01f,1,y+.125f,()=>{current=!current;label.text=current?"Вкл.":"Выкл.";apply(current);},29);
            label=b.GetComponentInChildren<TMP_Text>();
        }
        private void Choice(string name,float y,string[] values,int selected,Action<int> apply)
        {
            Label(page,name,name,0,y,.43f,y+.13f,31,Paper,TextAlignmentOptions.Left);
            TMP_Text label=null;int chosen=Mathf.Clamp(selected,0,values.Length-1);
            var b=ButtonAt(page,name+" dropdown",values[chosen]+"  >",.45f,y+.005f,1,y+.135f,()=>OpenChoices(name,values,chosen,i=>{chosen=i;label.text=values[i]+"  >";apply(i);}),30);
            label=b.GetComponentInChildren<TMP_Text>();
        }
        private void OpenChoices(string title,string[] values,int selected,Action<int> apply)
        {
            ClosePopup();BlockControls();popup=Rect(card,"Dropdown",0,0,1,1);ImageAt(popup,new Color(0,0,0,.62f),true);
            var p=Rect(popup,"Choice list",.30f,.13f,.94f,.87f);Frame(p,Ink);
            Label(p,"Heading",title,.05f,.85f,.95f,.99f,36,Gold,TextAlignmentOptions.Center);
            var view=Rect(p,"Viewport",.05f,.16f,.92f,.84f);view.gameObject.AddComponent<RectMask2D>();ImageAt(view,Color.clear,true);
            var content=Rect(view,"Items",0,1,1,1);content.pivot=new Vector2(.5f,1);
            Canvas.ForceUpdateCanvases();float h=Mathf.Max(view.rect.height,values.Length*57f+8);content.sizeDelta=new Vector2(0,h);
            for(int i=0;i<values.Length;i++){int k=i;float top=1-(i*57f+4)/h;float bottom=top-50f/h;var option=ButtonAt(content,"Option "+i,values[i],.02f,bottom,.98f,top,()=>{apply(k);ClosePopup();},28); if(i==selected){option.GetComponentInChildren<TMP_Text>().color=Gold;var colors=option.colors;colors.normalColor=Color.white;option.colors=colors;}}
            var scroll=view.gameObject.AddComponent<ScrollRect>();scroll.viewport=view;scroll.content=content;scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;
            var track=Rect(p,"Scrollbar",.94f,.16f,.97f,.84f);var ti=ImageAt(track,new Color(.25f,.18f,.13f),true);var area=Rect(track,"Sliding area",0,0,1,1);var handle=Rect(area,"Handle",0,0,1,1);var hi=ImageAt(handle,Gold,true);var bar=track.gameObject.AddComponent<Scrollbar>();bar.handleRect=handle;bar.targetGraphic=hi;bar.direction=Scrollbar.Direction.BottomToTop;scroll.verticalScrollbar=bar;track.gameObject.SetActive(h>view.rect.height+.5f);
            Canvas.ForceUpdateCanvases();scroll.verticalNormalizedPosition=1;
            ButtonAt(p,"Close","Отмена",.30f,.025f,.70f,.135f,ClosePopup,26);
        }
        private void BlockControls()
        {
            if(UnityEngine.EventSystems.EventSystem.current)UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
            blockedControls=card.GetComponentsInChildren<Selectable>(true);controlStates=blockedControls.Select(c=>c.interactable).ToArray();
            foreach(var c in blockedControls)c.interactable=false;
        }
        private void ClosePopup()
        {
            if(popup){popup.gameObject.SetActive(false);UnityEngine.Object.Destroy(popup.gameObject);popup=null;}
            if(blockedControls!=null){for(int i=0;i<blockedControls.Length;i++)if(blockedControls[i])blockedControls[i].interactable=controlStates[i];blockedControls=null;controlStates=null;}
        }
        private Button ButtonAt(RectTransform parent,string name,string text,float x0,float y0,float x1,float y1,UnityEngine.Events.UnityAction click,int size)
        {
            var r=Rect(parent,name,x0,y0,x1,y1);var im=ImageAt(r,Color.white,true);
            var sprite=template&&template.image?template.image.sprite:null;if(!sprite)sprite=Resources.Load<Sprite>("TemnolesskGothic/button_hover");
            im.sprite=sprite;im.type=sprite&&sprite.border.sqrMagnitude>0?Image.Type.Sliced:Image.Type.Simple;im.pixelsPerUnitMultiplier=3;im.color=sprite?Color.white:Wine;
            var b=r.gameObject.AddComponent<Button>();b.targetGraphic=im;if(template)b.colors=template.colors;b.onClick.AddListener(click);r.gameObject.AddComponent<AnimatedButton>();
            Label(r,"Label",text,.045f,.06f,.955f,.94f,size,Paper,TextAlignmentOptions.Center);return b;
        }
        private TMP_Text Label(RectTransform parent,string name,string value,float x0,float y0,float x1,float y1,float size,Color color,TextAlignmentOptions align)
        {var t=Rect(parent,name,x0,y0,x1,y1).gameObject.AddComponent<TextMeshProUGUI>();t.font=font.font;t.fontSharedMaterial=font.fontSharedMaterial;t.text=value;t.color=color;t.alignment=align;t.fontSize=size;t.enableAutoSizing=true;t.fontSizeMin=size*.68f;t.fontSizeMax=size;t.raycastTarget=false;return t;}
        private static RectTransform Rect(RectTransform p,string name,float x0,float y0,float x1,float y1){var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(p,false);r.anchorMin=new Vector2(x0,y0);r.anchorMax=new Vector2(x1,y1);r.offsetMin=r.offsetMax=Vector2.zero;return r;}
        private static Image ImageAt(RectTransform r,Color color,bool raycast){var i=r.gameObject.AddComponent<Image>();i.color=color;i.raycastTarget=raycast;return i;}
        private static void Frame(RectTransform r,Color c){ImageAt(r,c,true);var o=r.gameObject.AddComponent<Outline>();o.effectColor=Gold;o.effectDistance=new Vector2(2,-2);}
    }
}
