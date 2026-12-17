using System;
using System.Collections;
using System.Linq;
using Temnolessk.Gameplay;
using Temnolessk.Gameplay.Narrative;
using Temnolessk.Navigation;
using Temnolessk.Battle;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Temnolessk.UI
{
    // Uses the existing TownSquare HUD as the persistent narrative view.
    [DisallowMultipleComponent]
    public sealed class NarrativePresenter : MonoBehaviour
    {
        [Serializable] public sealed class Art { public string id, title; public Sprite sprite; public AudioClip music; }
        [SerializeField] private Art[] artwork;
        public void Configure(Art[] entries) => artwork=entries;
        private VNDialogue view;
        private DialogueExtras extras;
        private NarrativeController controller;
        private DialogueCursor cursor;
        private DialogueStage stage;
        public DialogueBookmark CaptureDialogue() => cursor.Capture();
        private TMP_Text title, gold;
        private BackgroundCover cover;
        private LocationMusic music;
        private Button[] buttons;
        private string background;
        private Sprite counter;
        internal bool AtCounter => cursor != null && cursor.Node.BackgroundId == "tavern" &&
            cursor.Current.Actors.Any(a => a.Id == "keeper" && a.Slot == DialogueSlot.Right);
        private bool moving, fighting, failed;
        public bool Busy => moving || fighting;
        internal NarrativeStory Story => controller.Story;
        public bool CanSave => controller!=null && cursor!=null && cursor.Node==controller.CurrentNode && controller.CurrentNode!=null && !Busy && controller.CurrentNode.Kind==NarrativeNodeKind.Dialogue;
        public NarrativeSaveData Export() => controller.ExportState();
        public void Initialize(VNDialogue vn, PrototypeSaves.Data restored)
        {
            view=vn; extras=GetComponent<DialogueExtras>();
            var hud=transform.Find("Stage 4 HUD"); title=hud.Find("Location").GetComponent<TMP_Text>();
            cover=transform.Find("Artwork viewport/BackgroundImage").GetComponent<BackgroundCover>();
            music=GetComponent<LocationMusic>();
            buttons=hud.GetComponentsInChildren<Button>(true).Where(b=>b.GetComponent<SceneNavigation>() && b.name!="Menu").OrderBy(b=>b.transform.GetSiblingIndex()).ToArray();
            if(buttons.Length<4)throw new InvalidOperationException("Stage 5 requires four existing location buttons.");
            foreach(var b in buttons){b.onClick=new Button.ButtonClickedEvent();b.GetComponent<SceneNavigation>().enabled=false;b.gameObject.SetActive(false);}
            var r=new GameObject("Gold HUD",typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(hud,false);r.anchorMin=new Vector2(.04f,.84f);r.anchorMax=new Vector2(.47f,.895f);r.offsetMin=r.offsetMax=Vector2.zero;
            gold=r.gameObject.AddComponent<TextMeshProUGUI>();gold.font=title.font;gold.fontSharedMaterial=title.fontSharedMaterial;gold.fontSize=32;gold.color=title.color;gold.raycastTarget=false;gold.alignment=TextAlignmentOptions.Left;
            var asset=Resources.Load<TextAsset>("Narrative/FirstDaySlice");if(!asset)throw new InvalidOperationException("Narrative data missing");
            controller=new NarrativeController(NarrativeStory.LoadJson(asset.text),GameSession.GetOrCreate().State);
            stage = new DialogueStage(transform);
            if (restored != null)
            {
                if (!restored.TryRestore(controller, out cursor))
                    throw new InvalidOperationException("Invalid narrative save");
                DialogueHistory.Restore(restored.history);
            }
            else controller.StartNewGame();
            controller.ChoicesChanged += RefreshChoices;
            Render(restored != null);
        }

        private void Render(bool restored=false)
        {
            if (!restored) cursor = new DialogueCursor(controller.CurrentNode);
            var n=controller.CurrentNode; var art=artwork.FirstOrDefault(a=>a.id==n.BackgroundId);
            if(art!=null){title.text=art.title;if(background!=art.id){if(art.sprite)cover.SetSprite(art.sprite);if(music)music.ChangeClip(art.music);background=art.id;}}
            else {title.text=n.BackgroundId;Debug.LogWarning("Unmapped narrative background: "+n.BackgroundId);}
            gold.text="День "+controller.State.Day+"   |   Золото: "+controller.State.Gold;
            failed=false; HideChoices();
            PresentLine(restored);
        }

        private void PresentLine(bool restored)
        {
            HideChoices();
            if (cursor.Node.BackgroundId == "tavern")
            {
                var hall=artwork.FirstOrDefault(a=>a.id=="tavern")?.sprite;
                if (AtCounter && !counter) counter=Resources.Load<Sprite>("Dialogue/Counter");
                var shot=AtCounter && counter ? counter : hall;
                if (shot) cover.SetSprite(shot);
            }
            stage.Present(cursor.Current, restored, cursor.Node.BackgroundId);
            view.ShowNarrative(cursor);
        }

        private void HideChoices(){if(buttons!=null)foreach(var b in buttons)b.gameObject.SetActive(false);}
        public void RefreshChoices()
        {
            if(controller==null||view==null||controller.CurrentNode==null)return;
            if(gold)gold.text="День "+controller.State.Day+"   |   Золото: "+controller.State.Gold;
            HideChoices();
            if(Busy || cursor == null || cursor.Node != controller.CurrentNode || !cursor.AtBoundary || !view.TextComplete){view.SetNext(!Busy,"Далее");return;}
            if(controller.CurrentNode.Kind==NarrativeNodeKind.CombatHandoff){view.SetNext(true,failed?"Повторить":"Начать бой");return;}
            var choices=controller.GetAvailableChoices();
            if(choices.Count==0){view.SetNext(true,"Завершить");return;}
            if(choices.Count==1){view.SetNext(true,choices[0].Text);return;}
            view.SetNext(false,"Далее");
            for(int i=0;i<choices.Count&&i<buttons.Length;i++){
                var owner=cursor;var c=choices[i];var b=buttons[i];
                CounterHud.Choice((RectTransform)b.transform,i,choices.Count);
                var label=b.GetComponentInChildren<TMP_Text>(true);
                label.text=c.Text;
                CounterHud.Label(b,29);
                b.onClick=new Button.ButtonClickedEvent();b.onClick.AddListener(()=>{ if(owner == cursor && view.TryConsumeInput()) Choose(c); });b.interactable=true;b.gameObject.SetActive(true);
            }
        }
        internal void Advance()
        {
            if(controller==null||Busy||!view.TextComplete||extras.Blocked||ScreenFader.IsBusy)return;
            if (cursor.MoveNext())
            {
                PresentLine(false);
                return;
            }
            if (!cursor.AtBoundary) return;
            if(controller.CurrentNode.Kind==NarrativeNodeKind.CombatHandoff){StartBattle();return;}
            var c=controller.GetAvailableChoices();if(c.Count==1)Choose(c[0]);else if(c.Count==0){extras.OpenEnding();}
        }
        private void Choose(NarrativeChoice choice)
        {
            if(Busy || extras.Blocked || ScreenFader.IsBusy || !view.TextComplete || !cursor.AtBoundary || cursor.Node != controller.CurrentNode) return;
            string previous=title.text;controller.Story.TryGetNode(choice.TargetNodeId,out var target);
            bool change=target!=null&&target.BackgroundId!=background;
            moving=true;HideChoices();view.SetNext(false,"Далее");
            if(change && ScreenFader.TryOperation(()=>ChooseRoutine(choice,previous)))return;
            ApplyChoice(choice,previous);moving=false;RefreshChoices();
        }
        private IEnumerator ChooseRoutine(NarrativeChoice choice,string previous){ApplyChoice(choice,previous);yield return null; moving=false;RefreshChoices();}
        private void ApplyChoice(NarrativeChoice choice,string previous){if(controller.TryChoose(choice.Id)){DialogueHistory.Add(previous,"Ваш выбор",choice.Text);Render();}}
        private void StartBattle()
        {
            string id=controller.CurrentNode.EncounterId;string battle=id=="hunters_alchemist"?BattleNavigation.HuntersEncounterId:id=="night_vampire"?BattleNavigation.VampireEncounterId:null;
            if(battle==null){Debug.LogError("Unknown encounter: "+id);return;}
            if(!PrototypeSaves.WriteCheckpoint(view,title.text,out var error))
            {
                // Never advertise a stale checkpoint as a retry of the current fight.
                Debug.LogWarning(error);
                view.SetNext(true, "Повторить запись перед боем");
                return;
            }
            fighting=true;view.SetNext(false,"Далее");
            if(!ScreenFader.TryOperation(()=>Launch(battle,id))){fighting=false;RefreshChoices();}
        }
        private IEnumerator Launch(string battle,string id)
        {
            var source=gameObject.scene;
            bool started=false;
            try{started=BattleNavigation.TryStartEncounter(battle,result=>OnBattleFinished(id,result));}catch(Exception e){Debug.LogException(e);}
            if(!started){fighting=false;failed=true;RefreshChoices();yield break;}
            while(fighting&&UnityEngine.SceneManagement.SceneManager.GetActiveScene()==source)yield return null;
        }
        private void OnBattleFinished(string id,BattleOutcome result)
        {
            if (!this || !fighting || controller == null || controller.CurrentNode.EncounterId != id) return;
            bool resolved = result != BattleOutcome.None &&
                controller.TryResolveCombat(id, result == BattleOutcome.Win ? CombatOutcome.Victory : CombatOutcome.Defeat);
            fighting=false;
            if(resolved)Render();
            else {failed=true;Debug.LogWarning("Combat did not resolve: "+id);RefreshChoices();}
        }
        private void Update()
        {
            if (stage != null && !Busy && !extras.Blocked && !ScreenFader.IsBusy)
                stage.Tick(Time.unscaledDeltaTime);
        }

        private void OnDestroy(){stage?.Dispose();if(controller!=null){controller.ChoicesChanged-=RefreshChoices;controller.Dispose();}}
    }
}
