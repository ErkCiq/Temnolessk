using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Temnolessk.Battle
{
    public class CardButton : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text infoText;

        public void Setup(CardData card, bool interactable, Action onClick)
        {
            titleText.text = card.title;
            infoText.text = Describe(card);
            button.interactable = interactable;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => onClick());
        }

        public void ApplyPresentation(CardData card,TMP_FontAsset body,TMP_FontAsset heading,int difficulty)
        {
            BattlePresentation.StyleCard(button,titleText,infoText,card,body,heading,difficulty);
        }
        static string Describe(CardData c)
        {
            switch (c.type)
            {
                case CardType.Attack: return "Атака · " + ZoneNames.Ru(c.zone) + "\n" + c.value + " урона";
                case CardType.Defense: return "Защита · " + ZoneNames.Ru(c.zone) + "\nКС " + c.difficulty;
                default: return "Предмет\n+" + c.value + " здоровья";
            }
        }
    }
}
