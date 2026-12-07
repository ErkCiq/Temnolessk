using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Temnolessk.Battle
{
    public class BattleController : MonoBehaviour
    {
        [Header("Данные (если пусто — берутся демо-данные)")]
        [SerializeField] EnemyData enemy;
        [SerializeField] List<CardData> startingDeck = new List<CardData>();
        [SerializeField] int playerHp = 20, strength = 1, agility = 2, stamina = 1;

        [Header("UI")]
        [SerializeField] TMP_Text intentText;
        [SerializeField] TMP_Text logText;
        [SerializeField] TMP_Text actionPointsText;
        [SerializeField] TMP_Text diceText;
        [SerializeField] Slider playerHpBar;
        [SerializeField] Slider enemyHpBar;
        [SerializeField] TMP_Text playerHpLabel;
        [SerializeField] TMP_Text enemyHpLabel;
        [SerializeField] Transform handPanel;
        [SerializeField] CardButton cardPrefab;
        [SerializeField] Button endTurnButton;

        [Header("Куда идти после боя")]
        public UnityEvent onWin;
        public UnityEvent onLose;

        BattleLogic logic;
        readonly List<string> logLines = new List<string>();

        void Start()
        {
            if (enemy == null) enemy = DemoData.VampireAssassin();
            if (startingDeck.Count == 0) startingDeck = DemoData.StarterDeck();

            var player = new Fighter("Наёмник", playerHp, strength, agility, stamina);
            logic = new BattleLogic(player, enemy, startingDeck);

            logic.OnLog += AddLog;
            logic.OnRoll += ShowRoll;
            logic.OnStateChanged += Refresh;
            logic.OnBattleEnd += EndBattle;

            endTurnButton.onClick.AddListener(() => logic.EndTurn());
            playerHpBar.maxValue = player.MaxHp;
            enemyHpBar.maxValue = logic.Enemy.MaxHp;

            logic.StartTurn();
        }

        void Refresh()
        {
            intentText.text = logic.CurrentIntent != null ? logic.CurrentIntent.text : "";
            actionPointsText.text = "Действия: " + logic.ActionPoints + "/" + BattleLogic.ActionsPerTurn;
            playerHpBar.value = logic.Player.Hp;
            enemyHpBar.value = logic.Enemy.Hp;
            if (playerHpLabel != null)
                playerHpLabel.text = $"{logic.Player.Name} · {logic.Player.Hp}/{logic.Player.MaxHp}";

            if (enemyHpLabel != null)
                enemyHpLabel.text = $"{logic.Enemy.Name} · {logic.Enemy.Hp}/{logic.Enemy.MaxHp}";

            for (int i = handPanel.childCount - 1; i >= 0; i--)
                Destroy(handPanel.GetChild(i).gameObject);

            foreach (var card in logic.Hand)
            {
                var c = card;
                var btn = Instantiate(cardPrefab, handPanel);
                btn.Setup(c, logic.CanPlay(c), () => logic.PlayCard(c));
            }

            endTurnButton.interactable = logic.Outcome == BattleOutcome.None;
        }

        void ShowRoll(RollResult r)
        {
            diceText.text = "d20: " + r.roll + (r.bonus != 0 ? " + " + r.bonus : "") + " = " + r.Total;
        }

        void AddLog(string line)
        {
            logLines.Add(line);
            if (logLines.Count > 6) logLines.RemoveAt(0);
            logText.text = string.Join("\n", logLines);
        }

        void EndBattle(BattleOutcome outcome)
        {
            intentText.text = outcome == BattleOutcome.Win ? "Победа" : "Поражение";
            if (outcome == BattleOutcome.Win) onWin.Invoke();
            else onLose.Invoke();
        }
    }
}
