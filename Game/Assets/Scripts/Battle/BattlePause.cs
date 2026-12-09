using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Temnolessk.UI;
using Temnolessk.Navigation;
namespace Temnolessk.Battle {
 internal sealed class BattlePause : MonoBehaviour {
  RectTransform overlay, current, confirm; SettingsPanel settings; SaveSlotsPanel saves; TMP_Text question; Action accepted; bool moving; public bool Paused {get;private set;}
  Button template; TMP_Text font;
  public void Initialize(RectTransform parent, Button style, TMP_Text body){template=style;font=body;
   Make(parent,"Меню",.82f,.91f,.975f,.975f,Open);
   overlay=Overlay(parent,"Combat pause");var panel=Card(overlay);Text(panel,"Пауза",.1f,.86f,.9f,.98f,46);
   string[] names={"Продолжить","Настройки","Повторить бой","Загрузить игру","В главное меню","Выйти из игры"};
   Action[] actions={Close,()=>{settings.Prepare();Move(settings.Root);},()=>Ask("Повторить бой из автосохранения?",()=>{if(!PrototypeSaves.Load(PrototypeSaves.CheckpointSlot))question.text="Автосохранение недоступно.";}),()=>{saves.Prepare(false);Move(saves.Root);},()=>Ask("Вернуться в главное меню?",()=>SceneNavigation.TryLoad("MainMenu")),()=>Ask("Выйти из игры?",()=>ScreenFader.QuitWithFade(Quit))};
   for(int i=0;i<names.Length;i++){var y=.72f-i*.116f;var a=actions[i];Make(panel,names[i],.12f,y,.88f,y+.09f,a);}
   settings=new SettingsPanel(parent,template,font,BackSettings,()=>{});saves=new SaveSlotsPanel(parent,template,font,()=>Move(overlay),true);
   confirm=Overlay(parent,"Combat confirmation");var c=Card(confirm);question=Text(c,"",.08f,.43f,.92f,.9f,36);Make(c,"Отмена",.1f,.2f,.47f,.32f,()=>Move(overlay));Make(c,"Да",.53f,.2f,.9f,.32f,()=>accepted?.Invoke());confirm.gameObject.SetActive(false);overlay.gameObject.SetActive(false);
  }
  void Open(){if(Paused||moving||ScreenFader.IsBusy)return;Paused=true;DialoguePreferences.PauseActive=true;Move(overlay);}
  void Close(){if(moving)return;StartCoroutine(Change(null));}
  void Move(RectTransform to){if(!moving&&!ScreenFader.IsBusy)StartCoroutine(Change(to));}
  IEnumerator Change(RectTransform to){moving=true;yield return ModalMotion.Move(current,to);current=to;moving=false;if(!to){Paused=false;DialoguePreferences.PauseActive=false;}}
  void Ask(string q,Action a){question.text=q;accepted=a;Move(confirm);}
  void BackSettings(){if(settings.HandleEscape())return;settings.BeforeClose();Move(overlay);}
  void Update(){if(settings!=null)settings.Tick();var k=UnityEngine.InputSystem.Keyboard.current;if(k==null||!k.escapeKey.wasPressedThisFrame||moving||ScreenFader.IsBusy)return;if(!Paused)Open();else if(current==settings.Root)BackSettings();else if(current==overlay)Close();else Move(overlay);}
  void OnDestroy(){if(Paused)DialoguePreferences.PauseActive=false;}
  static void Quit(){
#if UNITY_EDITOR
   UnityEditor.EditorApplication.isPlaying=false;
#else
   Application.Quit();
#endif
  }
  static RectTransform Rect(Transform p,string n,float x,float y,float a,float b){var r=new GameObject(n,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(p,false);r.anchorMin=new Vector2(x,y);r.anchorMax=new Vector2(a,b);r.offsetMin=r.offsetMax=Vector2.zero;return r;}
  static RectTransform Overlay(Transform p,string n){var r=Rect(p,n,0,0,1,1);r.gameObject.AddComponent<Image>().color=new Color(0,0,0,.85f);return r;}
  static RectTransform Card(Transform p){var r=Rect(p,"Panel",.30f,.11f,.70f,.89f);r.gameObject.AddComponent<Image>().color=new Color(.075f,.045f,.045f);var o=r.gameObject.AddComponent<Outline>();o.effectColor=new Color(.8f,.66f,.43f);return r;}
  TMP_Text Text(Transform p,string s,float x,float y,float a,float b,float size){var t=Rect(p,"Label",x,y,a,b).gameObject.AddComponent<TextMeshProUGUI>();t.font=font.font;t.fontSharedMaterial=font.fontSharedMaterial;t.color=new Color(.96f,.89f,.75f);t.text=s;t.fontSize=size;t.enableAutoSizing=true;t.fontSizeMin=size*.65f;t.fontSizeMax=size;t.alignment=TextAlignmentOptions.Center;t.raycastTarget=false;return t;}
  void Make(Transform p,string s,float x,float y,float a,float b,Action action){var r=Rect(p,s,x,y,a,b);var im=r.gameObject.AddComponent<Image>();im.sprite=template.image.sprite;im.type=template.image.type;im.pixelsPerUnitMultiplier=template.image.pixelsPerUnitMultiplier;im.color=template.image.color;var btn=r.gameObject.AddComponent<Button>();btn.targetGraphic=im;btn.colors=template.colors;btn.onClick.AddListener(()=>action());r.gameObject.AddComponent<AnimatedButton>();Text(r,s,.06f,.06f,.94f,.94f,34);}
 }
}
