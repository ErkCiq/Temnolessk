using Temnolessk.Gameplay.Narrative;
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
        private NarrativePresenter presenter;
        public NarrativePresenter Presenter => presenter;
        public bool TextComplete => typing==null && logged;
        public void SetNext(bool enabled, string text)
        {
            nextLabel.text = text;
            if (extras) CounterHud.Next(nextButton,text);
            nextButton.interactable = enabled;
            nextButton.gameObject.SetActive(enabled);
        }
        private DialogueCursor cursor;
        private int inputFrame = -1;

        internal bool TryConsumeInput()
        {
            if (!isActiveAndEnabled || inputFrame == Time.frameCount || ScreenFader.IsBusy ||
                (extras && extras.Blocked) || (presenter && presenter.Busy)) return false;
            inputFrame = Time.frameCount;
            return true;
        }

        internal void ShowNarrative(DialogueCursor current)
        {
            if (typing != null) StopCoroutine(typing);
            typing = null;
            suspended = false;
            cursor = current;
            var line = current.Current;
            logged = current.Complete;
            speakerLabel.text = line.Speaker;
            extras.EnsureCinema(nextButton);
            extras.SetSpeakerVisible(!string.IsNullOrEmpty(line.Speaker) && line.Text.Length != 0);
            bodyLabel.text = line.Text;
            bodyLabel.maxVisibleCharacters = current.Visible;
            extras.RefreshBody();
            bodyLabel.ForceMeshUpdate();
            int count = bodyLabel.textInfo.characterCount;
            SetNext(true, "Далее");
            if (logged || DialoguePreferences.InstantText || current.Visible >= count) Finish();
            else typing = StartCoroutine(Reveal(count, current.Visible));
        }

        private Coroutine typing;
        private DialogueExtras extras;
        private bool intro;
        private bool logged;
        public void SetIntroStreet(Sprite sprite) => introStreet=sprite;
        public void Configure(TMP_Text speaker,TMP_Text body,TMP_Text next,Button button,Line[] content)
        { speakerLabel=speaker;bodyLabel=body;nextLabel=next;nextButton=button;lines=content; }
        private IEnumerator Start()
        {
            presenter=GetComponent<NarrativePresenter>();
            if(!presenter && (lines==null || lines.Length==0)) yield break;
            extras=GetComponent<DialogueExtras>();
            bodyLabel.maxVisibleCharacters=0; nextButton.interactable=false;
            yield return null;
            intro=false; // One background per location, including the first visit.
            while(ScreenFader.IsBusy) yield return null;
            var restored=PrototypeSaves.TakePending(gameObject.scene.name);
            if(presenter){presenter.Initialize(this,restored);yield break;}
            if(restored!=null){DialogueHistory.Restore(restored.history);Show(Mathf.Clamp(restored.line,0,lines.Length-1),true);}else Show(0);
        }
        private bool suspended;
        private void OnDisable()
        {
            if (typing == null) return;
            StopCoroutine(typing);
            typing = null;
            suspended = true;
        }

        private void OnEnable()
        {
            if (!suspended || !bodyLabel) return;
            suspended = false;
            // Do not call PresentLine or enter a node here. A transient sound must not replay.
            bodyLabel.ForceMeshUpdate();
            int count = bodyLabel.textInfo.characterCount;
            int start = cursor?.Visible ?? bodyLabel.maxVisibleCharacters;
            typing = StartCoroutine(Reveal(count, Mathf.Clamp(start, 0, count)));
        }
        public void Advance()
        {
            if(ScreenFader.IsBusy || (extras && extras.Blocked) || (presenter && presenter.Busy)) return;
            if(!presenter && (lines==null || lines.Length==0))return;
            if (!TryConsumeInput()) return;
            if(typing!=null){StopCoroutine(typing);typing=null;Finish();return;}
            if(presenter){presenter.Advance();return;}
            if(intro){intro=false;extras.EndIntro();if(index+1<lines.Length)Show(index+1);else RefreshButton();return;}
            if(index+1<lines.Length)Show(index+1);
        }
        private static string Narration(string s)=> (s??"").Replace("Ты стоишь","Вы стоите").Replace("Куда отправишься?","Куда отправитесь?").Replace("Ты решаешь","Вы решаете");
        public int CurrentLine => cursor?.Index ?? index;
        public bool ReadyToSave => presenter ? presenter.CanSave : lines!=null && lines.Length>0 && bodyLabel && nextLabel;
        private void Show(int i,bool restored=false)
        {
            index=i;logged=restored;
            speakerLabel.text=lines[i].speaker=="Рассказчик"?"Вы":lines[i].speaker;
            bodyLabel.text=Narration(lines[i].text);bodyLabel.maxVisibleCharacters=0;
            if(extras)
            {
                extras.EnsureCinema(nextButton);
                extras.SetSpeakerVisible(!string.IsNullOrEmpty(speakerLabel.text));
                CounterHud.Next(nextButton,"Далее");
                extras.RefreshBody();
            }
            bodyLabel.ForceMeshUpdate();nextButton.interactable=true;nextLabel.text="Далее";
            if(restored || (DialoguePreferences.InstantText && (!extras || !extras.Blocked)))Finish();else typing=StartCoroutine(Reveal(bodyLabel.textInfo.characterCount));
        }
        private IEnumerator Reveal(int count, int start = 0)
        {
            float visible = start;
            float hold = 0;
            bool paced = cursor != null && cursor.Node.BackgroundId == "tavern";
            yield return null;
            while (visible < count)
            {
                if (!ScreenFader.IsBusy && (!extras || !extras.Blocked))
                {
                    if (hold > 0 && !DialoguePreferences.InstantText)
                    {
                        hold -= Time.unscaledDeltaTime;
                        yield return null;
                        continue;
                    }
                    int previous = (int)visible;
                    visible = DialoguePreferences.InstantText ? count :
                        visible + Time.unscaledDeltaTime * DialoguePreferences.TextSpeed;
                    if (paced && !DialoguePreferences.InstantText && DialoguePreferences.Transitions)
                    {
                        for (int i=previous; i < (int)visible && i < count-1; ++i)
                        {
                            char ch=bodyLabel.textInfo.characterInfo[i].character;
                            if ("…!?.,".IndexOf(ch)<0) continue;
                            visible=i+1;
                            hold=ch=='…' ? .26f : ch==',' ? .06f : .13f;
                            break;
                        }
                    }
                    bodyLabel.maxVisibleCharacters = Mathf.Min(count, (int)visible);
                    cursor?.Reveal(bodyLabel.maxVisibleCharacters);
                    if (visible >= count) break;
                }
                yield return null;
            }
            typing = null;
            Finish();
        }

        private void Finish()
        {
            bodyLabel.maxVisibleCharacters = int.MaxValue;
            var location = extras ? extras.Location : gameObject.scene.name;
            if (cursor != null) DialogueHistory.RecordCompletion(cursor, location);
            else if (!logged) DialogueHistory.Add(location, speakerLabel.text, bodyLabel.text);
            logged = true;
            RefreshButton();
        }
        private void RefreshButton(){if(presenter){presenter.RefreshChoices();return;}nextLabel.text="Далее";nextButton.interactable=intro||index+1<lines.Length;}
    }
}
