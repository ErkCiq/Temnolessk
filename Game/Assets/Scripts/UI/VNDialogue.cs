using System;
using System.Collections;
using Temnolessk.Battle;
using Temnolessk.Navigation;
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
        [SerializeField] private string battleScene;
        [SerializeField] private Line[] victoryLines;
        [SerializeField] private Line[] defeatLines;
        [SerializeField, Min(1)] private float charactersPerSecond = 45f;
        private int index;
        private bool battleResolved;

        private bool CanStartBattle => !battleResolved && !string.IsNullOrEmpty(battleScene);
        private Coroutine typing;
        public void Configure(TMP_Text speaker, TMP_Text body, TMP_Text next, Button button, Line[] content)
        { speakerLabel=speaker; bodyLabel=body; nextLabel=next; nextButton=button; lines=content; }
        private void Start()
        {
            BattleOutcome outcome = BattleNavigation.TakeOutcome(gameObject.scene.name, gameObject.name);
            if (outcome != BattleOutcome.None)
            {
                battleResolved = true;
                lines = outcome == BattleOutcome.Win ? victoryLines : defeatLines;
                if (lines == null || lines.Length == 0)
                {
                    lines = new[]
                    {
                        new Line
                        {
                            speaker = "Рассказчик",
                            text = outcome == BattleOutcome.Win ? "Вы победили." : "Вы проиграли бой."
                        }
                    };
                }
            }

            if (lines != null && lines.Length > 0)
                Show(0);
        }
        private void OnDisable() { if(typing != null) StopCoroutine(typing); typing=null; if(bodyLabel) bodyLabel.maxVisibleCharacters=int.MaxValue; }
        public void Advance()
        {
            if (lines == null || lines.Length == 0 || !nextButton.interactable)
                return;

            if(typing != null) { StopCoroutine(typing); typing=null; bodyLabel.maxVisibleCharacters=int.MaxValue; RefreshButton(); return; }
            if (index + 1 < lines.Length)
            {
                Show(index + 1);
                return;
            }

            if (CanStartBattle && BattleNavigation.TryStart(battleScene, gameObject.scene.name, gameObject.name))
                nextButton.interactable = false;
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
        private void RefreshButton()
        {
            bool more = index + 1 < lines.Length;
            if (more)
                nextLabel.text = "Далее >";
            else
                nextLabel.text = CanStartBattle ? "Начать бой" : "Конец реплики";

            nextButton.interactable = more || CanStartBattle;
        }
    }
}
