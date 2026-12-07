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
        private int index;
        private Coroutine typing;
        public void Configure(TMP_Text speaker, TMP_Text body, TMP_Text next, Button button, Line[] content)
        { speakerLabel=speaker; bodyLabel=body; nextLabel=next; nextButton=button; lines=content; }
        private void Start() { if(lines != null && lines.Length > 0) Show(0); }
        private void OnDisable() { if(typing != null) StopCoroutine(typing); typing=null; if(bodyLabel) bodyLabel.maxVisibleCharacters=int.MaxValue; }
        public void Advance()
        {
            if(typing != null) { StopCoroutine(typing); typing=null; bodyLabel.maxVisibleCharacters=int.MaxValue; RefreshButton(); return; }
            if(index+1 < lines.Length) Show(index+1);
        }
        private void Show(int i)
        {
            index=i; speakerLabel.text=lines[i].speaker; bodyLabel.text=lines[i].text;
            bodyLabel.maxVisibleCharacters=0; bodyLabel.ForceMeshUpdate();
            nextButton.interactable=true; nextLabel.text="Пропустить";
            typing=StartCoroutine(Reveal(bodyLabel.textInfo.characterCount));
        }
        private IEnumerator Reveal(int count)
        {
            float visible=0; yield return null;
            while(visible<count) { visible+=Time.unscaledDeltaTime*charactersPerSecond; bodyLabel.maxVisibleCharacters=Mathf.Min(count,(int)visible); yield return null; }
            bodyLabel.maxVisibleCharacters=int.MaxValue; typing=null; RefreshButton();
        }
        private void RefreshButton() { bool more=index+1<lines.Length; nextLabel.text=more?"Далее >":"Конец реплики"; nextButton.interactable=more; }
    }
}
