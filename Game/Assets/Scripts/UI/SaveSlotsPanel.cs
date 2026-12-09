using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace Temnolessk.UI
{
    internal sealed class SaveSlotsPanel
    {
        public RectTransform Root {get;}
        private readonly RectTransform card;
        private readonly Button template;
        private readonly TMP_Text font,heading,status;
        private readonly Button[] slots=new Button[PrototypeSaves.Slots];
        private readonly Action back; private readonly bool confirmLoad;
        private VNDialogue source;
        private string location;
        private bool saving;
        private int armed;
        private static readonly Color Gold=new Color(.8f,.66f,.43f),Paper=new Color(.96f,.89f,.76f),Ink=new Color(.075f,.045f,.045f);
        public SaveSlotsPanel(RectTransform parent,Button style,TMP_Text body,Action onBack,bool confirmLoad=false)
        {
            template=style;font=body;back=onBack;this.confirmLoad=confirmLoad;
            Root=Rect(parent,"Save slots",0,0,1,1);Image(Root,new Color(0,0,0,.92f));
            card=Rect(Root,"Slots panel",.13f,.08f,.87f,.92f);Image(card,Ink);var outline=card.gameObject.AddComponent<Outline>();outline.effectColor=Gold;outline.effectDistance=new Vector2(2,-2);
            heading=Text(card,"",.05f,.86f,.95f,.98f,46,Gold);
            for(int i=0;i<slots.Length;i++){int slot=i+1;float x=.05f+(i%3)*.305f;float y=.64f-(i/3)*.21f;slots[i]=Make(card,"",x,y,x+.29f,y+.18f,()=>Choose(slot),30);}
            status=Text(card,"",.05f,.10f,.95f,.22f,28,Gold);
            Make(card,"Назад",.34f,.025f,.66f,.115f,()=>back?.Invoke(),32);Root.gameObject.SetActive(false);
        }
        public void Prepare(bool save,VNDialogue vn=null,string place=null){saving=save;source=vn;location=place;armed=0;heading.text=save?"Сохранить игру":"Загрузить игру";Refresh();status.text=save?"Выберите слот.":"Выберите сохранение.";}
        private void Refresh(){for(int i=0;i<slots.Length;i++){var d=PrototypeSaves.Read(i+1);var b=slots[i];b.GetComponentInChildren<TMP_Text>().text=(i+1==PrototypeSaves.CheckpointSlot?"Перед боем":"Слот "+(i+1))+"\n"+(d==null?(PrototypeSaves.Exists(i+1)?"Повреждён":"Пусто"):d.location+"\n"+d.date);b.gameObject.SetActive(!saving||i+1!=PrototypeSaves.CheckpointSlot);b.interactable=saving||d!=null;}}
        private void Choose(int slot)
        {
            if(ScreenFader.IsBusy)return;
            if(saving){if(PrototypeSaves.Exists(slot)&&armed!=slot){armed=slot;status.text="Нажмите слот ещё раз для перезаписи.";return;}if(PrototypeSaves.Write(slot,source,location,out string error)){armed=0;Refresh();status.text="Игра сохранена.";}else status.text=error;}
            else {if((source||confirmLoad)&&armed!=slot){armed=slot;status.text="Нажмите слот ещё раз. Текущий прогресс будет потерян.";return;}if(!PrototypeSaves.Load(slot))status.text="Не удалось загрузить сохранение.";}
        }
        private Button Make(RectTransform p,string label,float x,float y,float x1,float y1,UnityEngine.Events.UnityAction click,int size)
        {var r=Rect(p,label,x,y,x1,y1);var im=Image(r,Color.white);var sprite=template.image.sprite;if(!sprite)sprite=Resources.Load<Sprite>("TemnolesskGothic/button_hover");im.sprite=sprite;im.type=sprite&&sprite.border.sqrMagnitude>0?UnityEngine.UI.Image.Type.Sliced:UnityEngine.UI.Image.Type.Simple;im.pixelsPerUnitMultiplier=3;im.color=sprite?Color.white:new Color(.32f,.11f,.16f);var b=r.gameObject.AddComponent<Button>();b.targetGraphic=im;b.colors=template.colors;b.onClick.AddListener(click);r.gameObject.AddComponent<AnimatedButton>();Text(r,label,.06f,.06f,.94f,.94f,size,Paper);return b;}
        private TMP_Text Text(RectTransform p,string label,float x,float y,float x1,float y1,int size,Color color){var t=Rect(p,"Label",x,y,x1,y1).gameObject.AddComponent<TextMeshProUGUI>();t.font=font.font;t.fontSharedMaterial=font.fontSharedMaterial;t.text=label;t.fontSize=size;t.enableAutoSizing=true;t.fontSizeMin=size*.65f;t.fontSizeMax=size;t.alignment=TextAlignmentOptions.Center;t.color=color;t.raycastTarget=false;return t;}
        private static RectTransform Rect(RectTransform p,string name,float x,float y,float x1,float y1){var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(p,false);r.anchorMin=new Vector2(x,y);r.anchorMax=new Vector2(x1,y1);r.offsetMin=r.offsetMax=Vector2.zero;return r;}
        private static Image Image(RectTransform r,Color color){var i=r.gameObject.AddComponent<Image>();i.color=color;i.raycastTarget=true;return i;}
    }
}
