using System.Collections.Generic;
using Temnolessk.Navigation;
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
        [SerializeField] List<EnemyData> nextEnemies = new List<EnemyData>();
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
            logic = new BattleLogic(player, enemy, startingDeck, nextEnemies);

            logic.OnLog += AddLog;
            logic.OnRoll += ShowRoll;
            logic.OnStateChanged += Refresh;
            logic.OnBattleEnd += EndBattle;

            endTurnButton.onClick.AddListener(HandleEndTurnButton);
            playerHpBar.maxValue = player.MaxHp;

            diceText.text = "";
            logic.StartTurn();
        }

        void Refresh()
        {
            intentText.text = DescribeIntent(logic.CurrentIntent);
            actionPointsText.text = "Действия: " + logic.ActionPoints + "/" + BattleLogic.ActionsPerTurn;
            playerHpBar.value = logic.Player.Hp;
            enemyHpBar.maxValue = logic.Enemy.MaxHp;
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
        static string DescribeIntent(IntentData intent)
        {
            if (intent == null) return "";

            string action = intent.effect == IntentEffect.Rest
                ? "Передышка"
                : intent.zone switch
                {
                    Zone.Head => "Удар в голову",
                    Zone.Body => "Удар в корпус",
                    Zone.Legs => "Удар по ногам",
                    _ => "Атака"
                };

            return $"<size=36>{intent.text}</size>\n"
                + $"<size=28><color=#F2C680>{action}</color></size>";
        }
        void ShowRoll(RollResult r)
        {
            string result = r.success ? "Успешный бросок" : "Неудачный бросок";
            if (r.crit)
                result = "Критический успех";
            else if (r.fumble)
                result = "Критический провал";

            string color = r.success ? "#B7D6A1" : "#F2A6A6";
            string modifier = r.bonus < 0 ? $"- {-(long)r.bonus}" : $"+ {r.bonus}";
            string details = r.crit || r.fumble
                ? $"d20: {r.roll}"
                : $"d20: {r.roll} {modifier} = {r.Total} · Нужно {r.dc}+";

            diceText.text = $"<size=42><color={color}>{result}</color></size>\n"
                + $"<size=26>{details}</size>";
        }

        void AddLog(string line)
        {
            logLines.Add(line);
            if (logLines.Count > 6) logLines.RemoveAt(0);
            logText.text = string.Join("\n", logLines);
        }

        void HandleEndTurnButton()
        {
            if (logic.Outcome == BattleOutcome.None)
                logic.EndTurn();
            else if (BattleNavigation.TryReturn(logic.Outcome))
                endTurnButton.interactable = false;
        }

        void EndBattle(BattleOutcome outcome)
        {
            intentText.text = outcome == BattleOutcome.Win ? "Победа" : "Поражение";
            if (BattleNavigation.CanReturn)
            {
                TMP_Text label = endTurnButton.GetComponentInChildren<TMP_Text>();
                if (label != null)
                    label.text = "Продолжить";
                endTurnButton.interactable = true;
            }

            if (outcome == BattleOutcome.Win)
                onWin?.Invoke();
            else
                onLose?.Invoke();
        }
    }
}
