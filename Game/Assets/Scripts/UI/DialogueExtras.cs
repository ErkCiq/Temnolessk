using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace Temnolessk.UI
{
    [DisallowMultipleComponent]
    public sealed class DialogueExtras : MonoBehaviour
    {
        private static bool introSeen;
        public bool IntroSeen=>introSeen;
        public static void ResetSession(){introSeen=false;DialogueHistory.Clear();PrototypeSaves.ClearPending();}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Reset()=>ResetSession();
        private RectTransform hud, panel, plate, speaker, body, viewport, modal;
        private TMP_Text bodyText, logText;
        private ScrollRect bodyScroll, logScroll;
        private Button[] nav;
        private Button toggle;
        private CanvasGroup hudGroup;
        private Image bg;
        private RectTransform pause, settings, confirm, ending;
        private bool paused;
        private SettingsPanel settingsView;
        private SaveSlotsPanel saves;
        private bool modalBusy;
        private TMP_Text confirmText;
        private System.Action confirmed;
        private Sprite square;
        private BackgroundCover cover;
        private bool hidden, history, swapping;
        public bool Blocked=>hidden||history||swapping||paused||modalBusy;
        public string Location=>transform.Find("Stage 4 HUD/Location").GetComponent<TMP_Text>().text;
        private static readonly Color Paper=new Color(.96f,.89f,.76f), Gold=new Color(.8f,.66f,.43f);
        private void Start()
        {
            hud=transform.Find("Stage 4 HUD") as RectTransform;if(!hud)return;
            panel=hud.Find("Dialogue panel") as RectTransform;plate=hud.Find("Nameplate") as RectTransform;
            speaker=hud.Find("Speaker") as RectTransform;body=hud.Find("Dialogue text") as RectTransform;
            if(!panel||!plate||!speaker||!body)return;
            hudGroup=hud.GetComponent<CanvasGroup>();bodyText=body.GetComponent<TMP_Text>();
            var frame=panel.GetComponent<Image>();
            frame.fillCenter=true;
            frame.raycastTarget=false;
            var gradient=hud.Find("Dialogue gradient");if(gradient)gradient.gameObject.SetActive(false);
            nav=hud.GetComponentsInChildren<Button>(true).Where(b=>b.GetComponent<Temnolessk.Navigation.SceneNavigation>() && b.name!="Menu").ToArray();
            if(!GetComponent<NarrativePresenter>())foreach(var b in nav){var captured=b;b.onClick.AddListener(()=>{if(!Blocked)DialogueHistory.Add(Location,"Ваш выбор",captured.GetComponentInChildren<TMP_Text>().text);});}
            viewport=Rect(hud,"Dialogue scroll viewport",.065f,.18f,.935f,.335f);viewport.gameObject.AddComponent<RectMask2D>();
            var hit=viewport.gameObject.AddComponent<Image>();hit.color=new Color(0,0,0,0);hit.raycastTarget=true;
            var dialogue = GetComponent<VNDialogue>();
            if (dialogue && GetComponent<NarrativePresenter>())
            {
                // A child handles clicks. Its parent owns drags, so scrolling cancels the click.
                var target = Rect(viewport, "Advance line", 0, 0, 1, 1);
                var graphic = target.gameObject.AddComponent<Image>();
                graphic.color = Color.clear;
                var advance = target.gameObject.AddComponent<Button>();
                advance.targetGraphic = graphic;
                advance.transition = Selectable.Transition.None;
                advance.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
                advance.onClick.AddListener(dialogue.Advance);
            }
            body.SetParent(viewport,false);bodyText.enableAutoSizing=false;bodyText.overflowMode=TextOverflowModes.Overflow;
            bodyText.raycastTarget=false;bodyText.alignment=TextAlignmentOptions.TopLeft;
            bodyScroll=viewport.gameObject.AddComponent<ScrollRect>();bodyScroll.viewport=viewport;bodyScroll.content=body;bodyScroll.horizontal=false;bodyScroll.movementType=ScrollRect.MovementType.Clamped;
            Place((RectTransform)hud.Find("Location"),.04f,.895f,.47f,.975f);
            var menu=hud.Find("Menu");var template=menu.GetComponent<Button>();
            MakeButton(hud,template,"History","История",.66f,.90f,.81f,.97f,OpenHistory);
            toggle=MakeButton((RectTransform)transform,template,"Toggle HUD","Скрыть",.49f,.90f,.64f,.97f,ToggleHud);
            template.onClick=new Button.ButtonClickedEvent();
            template.onClick.AddListener(OpenPause);
            BuildLog(template);BuildPause(template);BuildEnding(template);ApplyPreferences();
        }
        private CounterHud counterHud;
        private Vector2 lastCanvas;
        internal void EnsureCinema(Button next)
        {
            if(counterHud!=null || !panel || !next) return;
            counterHud=new CounterHud(hud,panel.GetComponent<Image>(),speaker,viewport,bodyText,toggle,next,nav);
        }
        public void ApplyPreferences()
        {
            if(counterHud!=null) RefreshBody();
        }
        internal void SetSpeakerVisible(bool visible)
        {
            if(speaker) speaker.gameObject.SetActive(visible);
            if(plate) plate.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            if(counterHud==null || hud.rect.size==lastCanvas) return;
            float position=bodyScroll.verticalNormalizedPosition;
            RefreshBody();
            bodyScroll.verticalNormalizedPosition=position;
        }

        public void RefreshBody()
        {
            if(!bodyScroll)return;
            bodyScroll.StopMovement();
            Canvas.ForceUpdateCanvases();
            lastCanvas=hud.rect.size;
            counterHud?.Layout();
            body.anchorMin=new Vector2(0,1);body.anchorMax=new Vector2(1,1);body.pivot=new Vector2(.5f,1);
            float needed=bodyText.GetPreferredValues(bodyText.text,viewport.rect.width,0).y+12;
            body.offsetMin=new Vector2(0,-Mathf.Max(viewport.rect.height,needed));body.offsetMax=Vector2.zero;
            bodyScroll.verticalNormalizedPosition=1;
        }
        public void BeginIntro(Sprite street)
        {
            var t=transform.Find("Artwork viewport/BackgroundImage");if(!t)return;
            bg=t.GetComponent<Image>();cover=t.GetComponent<BackgroundCover>();square=bg.sprite;
            if(cover)cover.SetSprite(street);else bg.sprite=street;
            foreach(var b in nav)b.gameObject.SetActive(false);
        }
        public void EndIntro(){introSeen=true;StartCoroutine(ReturnSquare());}
        private IEnumerator ReturnSquare()
        {
            swapping=true;var shade=Rect((RectTransform)transform,"Street transition",0,0,1,1).gameObject.AddComponent<Image>();shade.color=Color.clear;shade.raycastTarget=true;
            for(float t=0;DialoguePreferences.Transitions&&t<.35f;t+=Time.unscaledDeltaTime){shade.color=new Color(0,0,0,t/.35f);yield return null;}
            shade.color=Color.black;if(bg){if(cover)cover.SetSprite(square);else bg.sprite=square;}
            foreach(var b in nav)b.gameObject.SetActive(true);
            if(DialoguePreferences.Transitions)yield return new WaitForSecondsRealtime(.15f);
            for(float t=0;DialoguePreferences.Transitions&&t<.45f;t+=Time.unscaledDeltaTime){shade.color=new Color(0,0,0,1-t/.45f);yield return null;}
            Destroy(shade.gameObject);swapping=false;
        }
        private void ToggleHud()
        {
            if(history||paused||modalBusy||swapping||ScreenFader.IsBusy||!hudGroup||!hudGroup.interactable&&!hidden)return;
            hidden=!hidden;hudGroup.alpha=hidden?0:1;hudGroup.interactable=!hidden;hudGroup.blocksRaycasts=!hidden;
            toggle.GetComponentInChildren<TMP_Text>().text=hidden?"Показать":"Скрыть";
        }
        private void SetHudVisible(bool visible)
        {
            hudGroup.alpha=visible?1:0;hudGroup.interactable=visible;hudGroup.blocksRaycasts=visible;
            toggle.gameObject.SetActive(visible);
        }
        private void OpenHistory()
        {
            if(Blocked||ScreenFader.IsBusy||!hudGroup.interactable)return;
            history=true;SetHudVisible(false);modal.gameObject.SetActive(true);ModalMotion.Group(modal).alpha=0;
            logText.text=DialogueHistory.Entries.Count==0?"История пока пуста.":string.Join("\n\n",DialogueHistory.Entries);
            Canvas.ForceUpdateCanvases();var r=logText.rectTransform;
            r.sizeDelta=new Vector2(0,Mathf.Max(logScroll.viewport.rect.height,logText.GetPreferredValues(logText.text,logScroll.viewport.rect.width,0).y+20));
            Canvas.ForceUpdateCanvases();logScroll.verticalNormalizedPosition=0;AnimateModal(null,modal);
        }
        private void CloseHistory(){if(modalBusy)return;AnimateModal(modal,null,()=>{history=false;SetHudVisible(true);});}
        private RectTransform Overlay(string name)
        {
            var r=Rect((RectTransform)transform,name,0,0,1,1);var image=r.gameObject.AddComponent<Image>();image.color=CinematicSurface.Backdrop;image.raycastTarget=true;return r;
        }
        private RectTransform Card(RectTransform parent,string name,float x0,float y0,float x1,float y1)
        {
            var r=Rect(parent,name,x0,y0,x1,y1);var im=r.gameObject.AddComponent<Image>();im.color=new Color(.07f,.045f,.04f,1);im.raycastTarget=true;
            CinematicSurface.Paint(im);return r;
        }
        private void Heading(RectTransform parent,string value)
        {var t=Text(Rect(parent,"Heading",.08f,.84f,.92f,.97f),value,48);t.alignment=TextAlignmentOptions.Center;t.color=CinematicSurface.Gold;
            if(parent.name=="Pause panel")
            {
                var rule=Rect(parent,"Divider",.28f,.834f,.72f,.836f);
                var ink=rule.gameObject.AddComponent<Image>();ink.raycastTarget=false;ink.color=Gold;
                var gem=Rect(parent,"Diamond",.26f,.835f,.26f,.835f);
                gem.sizeDelta=Vector2.one*10;gem.localRotation=Quaternion.Euler(0,0,45);
                ink=gem.gameObject.AddComponent<Image>();ink.raycastTarget=false;ink.color=CinematicSurface.Gold;
            }
        }
        private void BuildLog(Button template)
        {
            modal=Overlay("Dialogue history");var card=Card(modal,"History panel",.09f,.07f,.91f,.93f);Heading(card,"История диалогов");
            var view=Rect(card,"History viewport",.07f,.16f,.92f,.82f);view.gameObject.AddComponent<RectMask2D>();var hit=view.gameObject.AddComponent<Image>();hit.color=Color.clear;
            var content=Rect(view,"Entries",0,1,1,1);content.pivot=new Vector2(.5f,1);logText=Text(content,"",33);logText.lineSpacing=5;logText.richText=false;
            logScroll=view.gameObject.AddComponent<ScrollRect>();logScroll.viewport=view;logScroll.content=content;logScroll.horizontal=false;logScroll.movementType=ScrollRect.MovementType.Clamped;
            var track=Rect(card,"Scrollbar",.94f,.16f,.96f,.82f);var trackImage=track.gameObject.AddComponent<Image>();trackImage.color=new Color(.25f,.18f,.13f);
            var area=Rect(track,"Sliding area",0,0,1,1);var handle=Rect(area,"Handle",0,0,1,1);var hi=handle.gameObject.AddComponent<Image>();hi.color=Gold;
            var bar=track.gameObject.AddComponent<Scrollbar>();bar.handleRect=handle;bar.targetGraphic=hi;bar.direction=Scrollbar.Direction.BottomToTop;logScroll.verticalScrollbar=bar;
            MakeButton(card,template,"Close history","Вернуться",.35f,.035f,.65f,.115f,CloseHistory);modal.gameObject.SetActive(false);
        }
        private void OpenPause()
        {if(Blocked||ScreenFader.IsBusy||!hudGroup.interactable)return;paused=true;DialoguePreferences.PauseActive=true;SetHudVisible(false);AnimateModal(null,pause);}
        private void ClosePause()
        {if(modalBusy)return;AnimateModal(pause,null,()=>{paused=false;DialoguePreferences.PauseActive=false;SetHudVisible(true);});}
        private void BuildEnding(Button template)
        {
            ending=Overlay("End of chapter");var card=Card(ending,"End panel",.26f,.20f,.74f,.80f);
            Heading(card,"Конец главы");
            var message=Text(Rect(card,"Summary",.10f,.58f,.90f,.80f),"Вы достигли конца доступной части истории. Прогресс можно сохранить в меню паузы.",32);message.alignment=TextAlignmentOptions.Center;
            MakeButton(card,template,"Retry","Повторить последний бой",.12f,.40f,.88f,.53f,()=>{if(!PrototypeSaves.Load(PrototypeSaves.CheckpointSlot))message.text="Автосохранение недоступно.";});
            MakeButton(card,template,"Back","Вернуться к истории",.12f,.24f,.88f,.37f,CloseEnding);
            MakeButton(card,template,"Main","В главное меню",.12f,.08f,.88f,.21f,()=>Temnolessk.Navigation.SceneNavigation.TryLoad("MainMenu"));
            ending.gameObject.SetActive(false);
        }
        public void OpenEnding(){if(Blocked||ScreenFader.IsBusy||!ending)return;paused=true;DialoguePreferences.PauseActive=true;SetHudVisible(false);AnimateModal(null,ending);}
        private void CloseEnding(){if(modalBusy)return;AnimateModal(ending,null,()=>{paused=false;DialoguePreferences.PauseActive=false;SetHudVisible(true);});}
        private void BuildPause(Button template)
        {
            pause=Overlay("Pause menu");var card=Card(pause,"Pause panel",.30f,.13f,.70f,.87f);Heading(card,"Пауза");
            MakeButton(card,template,"Resume","Продолжить",.13f,.73f,.87f,.82f,ClosePause);
            MakeButton(card,template,"Settings","Настройки",.13f,.43f,.87f,.52f,OpenSettings);
            MakeButton(card,template,"Main menu","В главное меню",.13f,.28f,.87f,.37f,()=>Ask("Вернуться в главное меню? Несохранённый прогресс будет потерян.",()=>Temnolessk.Navigation.SceneNavigation.TryLoad("MainMenu")));
            MakeButton(card,template,"Quit","Выйти из игры",.13f,.13f,.87f,.22f,()=>Ask("Выйти из игры? Несохранённый прогресс будет потерян.",()=>ScreenFader.QuitWithFade(QuitNow)));
            MakeButton(card,template,"Save","Сохранить",.13f,.58f,.48f,.67f,()=>OpenSaves(true));
            MakeButton(card,template,"Load","Загрузить",.52f,.58f,.87f,.67f,()=>OpenSaves(false));
            pause.gameObject.SetActive(false);
            saves=new SaveSlotsPanel((RectTransform)transform,template,bodyText,CloseSaves);
            settingsView=new SettingsPanel((RectTransform)transform,template,bodyText,BackFromSettings,ApplyPreferences);
            settings=settingsView.Root;
            confirm=Overlay("Confirm exit");var cc=Card(confirm,"Confirm panel",.23f,.30f,.77f,.70f);confirmText=Text(Rect(cc,"Question",.08f,.40f,.92f,.89f),"",40);confirmText.alignment=TextAlignmentOptions.Center;
            MakeButton(cc,template,"Cancel","Отмена",.08f,.09f,.46f,.30f,CancelConfirm);
            MakeButton(cc,template,"Confirm","Да",.54f,.09f,.92f,.30f,()=>{if(!ScreenFader.IsBusy)confirmed?.Invoke();});confirm.gameObject.SetActive(false);
        }
        private void OpenSaves(bool save){if(modalBusy)return;saves.Prepare(save,GetComponent<VNDialogue>(),Location);AnimateModal(pause,saves.Root);}
        private void CloseSaves(){if(!modalBusy)AnimateModal(saves.Root,pause);}
        private void OpenSettings(){if(modalBusy)return;settingsView.Prepare();AnimateModal(pause,settings);}
        private void BackFromSettings(){if(modalBusy)return;if(settingsView.HandleEscape())return;settingsView.BeforeClose();AnimateModal(settings,pause);}
        private void Ask(string question,System.Action action){if(modalBusy)return;confirmed=action;confirmText.text=question;AnimateModal(pause,confirm);}
        private void CancelConfirm(){if(modalBusy)return;confirmed=null;AnimateModal(confirm,pause);}
        private void AnimateModal(RectTransform from,RectTransform to,System.Action done=null)
        {if(modalBusy)return;modalBusy=true;StartCoroutine(ModalRoutine(from,to,done));}
        private IEnumerator ModalRoutine(RectTransform from,RectTransform to,System.Action done)
        {yield return ModalMotion.Move(from,to);modalBusy=false;done?.Invoke();}
        private void OnDestroy(){if(paused)DialoguePreferences.PauseActive=false;}
        private static void QuitNow(){
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying=false;
#else
            Application.Quit();
#endif
        }
        private void Update()
        {
            if(settingsView!=null)settingsView.Tick();
            var kb=UnityEngine.InputSystem.Keyboard.current;
            if(kb==null||!kb.escapeKey.wasPressedThisFrame||ScreenFader.IsBusy||modalBusy||!hudGroup)return;
            if(history)CloseHistory();else if(ending&&ending.gameObject.activeSelf)CloseEnding();else if(paused){if(confirm.gameObject.activeSelf)CancelConfirm();else if(saves!=null&&saves.Root.gameObject.activeSelf)CloseSaves();else if(settings.gameObject.activeSelf)BackFromSettings();else ClosePause();}else if(hidden)ToggleHud();else OpenPause();
        }
        private TMP_Text Text(RectTransform r,string text,float size){var t=r.gameObject.AddComponent<TextMeshProUGUI>();t.font=bodyText.font;t.fontSharedMaterial=bodyText.fontSharedMaterial;t.text=text;t.fontSize=size;t.color=Paper;t.alignment=TextAlignmentOptions.TopLeft;t.raycastTarget=false;return t;}
        private Button MakeButton(RectTransform parent,Button template,string name,string text,float x0,float y0,float x1,float y1,UnityEngine.Events.UnityAction action)
        {
            var r=Rect(parent,name,x0,y0,x1,y1);var image=r.gameObject.AddComponent<Image>();image.sprite=template.image.sprite;image.type=template.image.type;image.pixelsPerUnitMultiplier=template.image.pixelsPerUnitMultiplier;image.color=image.sprite?Color.white:new Color(.28f,.10f,.13f);
            var b=r.gameObject.AddComponent<Button>();b.targetGraphic=image;b.colors=template.colors;b.onClick.AddListener(action);r.gameObject.AddComponent<AnimatedButton>();var label=Text(Rect(r,"Label",.05f,.05f,.95f,.95f),text,32);label.alignment=TextAlignmentOptions.Center;label.enableAutoSizing=true;label.fontSizeMin=20;label.fontSizeMax=32;return b;
        }
        private static RectTransform Rect(RectTransform p,string n,float x0,float y0,float x1,float y1){var r=new GameObject(n,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(p,false);Place(r,x0,y0,x1,y1);return r;}
        private static void Place(RectTransform r,float x0,float y0,float x1,float y1){r.anchorMin=new Vector2(x0,y0);r.anchorMax=new Vector2(x1,y1);r.offsetMin=r.offsetMax=Vector2.zero;}
    }
}
