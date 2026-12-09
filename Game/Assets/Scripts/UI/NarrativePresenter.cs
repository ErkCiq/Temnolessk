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
        private TMP_Text title, gold;
        private BackgroundCover cover;
        private LocationMusic music;
        private Button[] buttons;
        private string background;
        private bool moving, fighting, failed;
        public bool Busy => moving || fighting;
        public bool CanSave => controller!=null && controller.CurrentNode!=null && !Busy && controller.CurrentNode.Kind==NarrativeNodeKind.Dialogue;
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
            controller.ChoicesChanged+=RefreshChoices;
            if(restored!=null){if(!controller.TryRestoreState(restored.narrative))throw new InvalidOperationException("Invalid narrative save");DialogueHistory.Restore(restored.history);}else {controller.StartNewGame();
                // The authored entry node is empty and its sole continuation has no actions.
                if(controller.CurrentNode.Id=="pid_38" && string.IsNullOrWhiteSpace(controller.CurrentNode.Text)){var first=controller.GetAvailableChoices();if(first.Count==1 && first[0].Id=="start_continue")controller.TryChoose(first[0].Id);}
            }
            Render(restored!=null);
        }
        private void Render(bool restored=false)
        {
            var n=controller.CurrentNode; var art=artwork.FirstOrDefault(a=>a.id==n.BackgroundId);
            if(art!=null){title.text=art.title;if(background!=art.id){if(art.sprite)cover.SetSprite(art.sprite);if(music)music.ChangeClip(art.music);background=art.id;}}
            else {title.text=n.BackgroundId;Debug.LogWarning("Unmapped narrative background: "+n.BackgroundId);}
            gold.text="День "+controller.State.Day+"   |   Золото: "+controller.State.Gold;
            failed=false; HideChoices();
            view.ShowNarrative(string.IsNullOrWhiteSpace(n.Speaker)||n.Speaker=="Рассказчик"?"Вы":n.Speaker,string.IsNullOrWhiteSpace(n.Text) && n.Kind==NarrativeNodeKind.Dialogue ? "Выберите дальнейшее действие." : n.Text,restored);
        }
        private void HideChoices(){if(buttons!=null)foreach(var b in buttons)b.gameObject.SetActive(false);}
        public void RefreshChoices()
        {
            if(controller==null||view==null||controller.CurrentNode==null)return;
            if(gold)gold.text="День "+controller.State.Day+"   |   Золото: "+controller.State.Gold;
            HideChoices();
            if(Busy||!view.TextComplete){view.SetNext(!Busy,"Далее");return;}
            if(controller.CurrentNode.Kind==NarrativeNodeKind.CombatHandoff){view.SetNext(true,failed?"Повторить":"Начать бой");return;}
            var choices=controller.GetAvailableChoices();
            if(choices.Count==0){view.SetNext(true,"Завершить");return;}
            if(choices.Count==1){view.SetNext(true,choices[0].Text);return;}
            view.SetNext(false,"Далее");
            for(int i=0;i<choices.Count&&i<buttons.Length;i++){
                var c=choices[i];var b=buttons[i];float width=.91f/choices.Count;var r=(RectTransform)b.transform;r.anchorMin=new Vector2(.045f+i*width,.012f);r.anchorMax=new Vector2(.045f+(i+1)*width-.009f,.099f);r.offsetMin=r.offsetMax=Vector2.zero;
                var label=b.GetComponentInChildren<TMP_Text>(true);label.text=c.Text;label.enableAutoSizing=true;label.fontSizeMin=18;label.fontSizeMax=32;
                b.onClick=new Button.ButtonClickedEvent();b.onClick.AddListener(()=>Choose(c));b.interactable=true;b.gameObject.SetActive(true);
            }
        }
        public void Advance()
        {
            if(controller==null||Busy||!view.TextComplete||extras.Blocked||ScreenFader.IsBusy)return;
            if(controller.CurrentNode.Kind==NarrativeNodeKind.CombatHandoff){StartBattle();return;}
            var c=controller.GetAvailableChoices();if(c.Count==1)Choose(c[0]);else if(c.Count==0){extras.OpenEnding();}
        }
        private void Choose(NarrativeChoice choice)
        {
            if(Busy||extras.Blocked||ScreenFader.IsBusy||!view.TextComplete)return;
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
            string id=controller.CurrentNode.EncounterId;string battle=id=="hunters_alchemist"?"hunters":id=="night_vampire"?"vampire":null;
            if(battle==null){Debug.LogError("Unknown encounter: "+id);return;}
            if(!PrototypeSaves.WriteCheckpoint(view,title.text,out var error)){Debug.LogWarning(error);}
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
            fighting=false;
            if(result!=BattleOutcome.None&&controller.TryResolveCombat(id,result==BattleOutcome.Win?CombatOutcome.Victory:CombatOutcome.Defeat))Render();
            else {failed=true;Debug.LogWarning("Combat did not resolve: "+id);RefreshChoices();}
        }
        private void OnDestroy(){if(controller!=null){controller.ChoicesChanged-=RefreshChoices;controller.Dispose();}}
    }
}
