using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace Temnolessk.UI
{
    public sealed class VNDialogue : MonoBehaviour
    {
        [Serializable] public struct Line { public string speaker; [TextArea(2,5)] public string text; }
        [SerializeField] private TMP_Text speakerLabel, bodyLabel, nextLabel;
        [SerializeField] private Button nextButton;
        [SerializeField] private Line[] lines;
        [SerializeField, Min(1)] private float charactersPerSecond = 45f;
        [SerializeField] private Sprite introStreet;
        private int index;
        private Coroutine typing;
        private DialogueExtras extras;
        private bool intro;
        private bool logged;
        public void SetIntroStreet(Sprite sprite) => introStreet=sprite;
        public void Configure(TMP_Text speaker,TMP_Text body,TMP_Text next,Button button,Line[] content)
        { speakerLabel=speaker;bodyLabel=body;nextLabel=next;nextButton=button;lines=content; }
        private IEnumerator Start()
        {
            if(lines==null || lines.Length==0) yield break;
            extras=GetComponent<DialogueExtras>();
            bodyLabel.maxVisibleCharacters=0; nextButton.interactable=false;
            yield return null;
            intro=false; // One background per location, including the first visit.
            while(ScreenFader.IsBusy) yield return null;
            var restored=PrototypeSaves.TakePending(gameObject.scene.name);
            if(restored!=null){DialogueHistory.Restore(restored.history);Show(Mathf.Clamp(restored.line,0,lines.Length-1),true);}else Show(0);
        }
        private void OnDisable(){ if(typing!=null) StopCoroutine(typing);typing=null; if(bodyLabel)bodyLabel.maxVisibleCharacters=int.MaxValue; }
        public void Advance()
        {
            if(ScreenFader.IsBusy || (extras && extras.Blocked) || lines==null || lines.Length==0) return;
            if(typing!=null){StopCoroutine(typing);typing=null;Finish();return;}
            if(intro){intro=false;extras.EndIntro();if(index+1<lines.Length)Show(index+1);else RefreshButton();return;}
            if(index+1<lines.Length)Show(index+1);
        }
        private static string Narration(string s)=> (s??"").Replace("Ты стоишь","Вы стоите").Replace("Куда отправишься?","Куда отправитесь?").Replace("Ты решаешь","Вы решаете");
        public int CurrentLine => index;
        public bool ReadyToSave => lines!=null && lines.Length>0 && bodyLabel && nextLabel;
        public string PendingHistoryEntry => logged || !bodyLabel ? null : (extras?extras.Location:gameObject.scene.name)+" · "+speakerLabel.text+"\n"+bodyLabel.text;
        private void Show(int i,bool restored=false)
        {
            index=i;logged=restored;
            speakerLabel.text=lines[i].speaker=="Рассказчик"?"Вы":lines[i].speaker;
            bodyLabel.text=Narration(lines[i].text);bodyLabel.maxVisibleCharacters=0;
            if(extras)extras.RefreshBody();
            bodyLabel.ForceMeshUpdate();nextButton.interactable=true;nextLabel.text="Далее";
            if(restored || (DialoguePreferences.InstantText && (!extras || !extras.Blocked)))Finish();else typing=StartCoroutine(Reveal(bodyLabel.textInfo.characterCount));
        }
        private IEnumerator Reveal(int count)
        {
            float visible=0;yield return null;
            while(visible<count){if(!extras || !extras.Blocked){if(DialoguePreferences.InstantText)visible=count;else visible+=Time.unscaledDeltaTime*DialoguePreferences.TextSpeed;bodyLabel.maxVisibleCharacters=Mathf.Min(count,(int)visible);}yield return null;}
            typing=null;Finish();
        }
        private void Finish(){bodyLabel.maxVisibleCharacters=int.MaxValue;if(!logged){DialogueHistory.Add(extras?extras.Location:gameObject.scene.name,speakerLabel.text,bodyLabel.text);logged=true;}RefreshButton();}
        private void RefreshButton(){nextLabel.text="Далее";nextButton.interactable=intro||index+1<lines.Length;}
    }
}
