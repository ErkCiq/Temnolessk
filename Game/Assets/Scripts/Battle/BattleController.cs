using System.Collections.Generic;
using System.Collections;
using Temnolessk.UI;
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

        [SerializeField] TMP_FontAsset bodyFont, headingFont;
        BattleLogic logic;
        BattlePresentation presentation;
        BattlePause pause;
        Coroutine rollAnimation;
        bool showingRoll, ending;
        int lastPlayerHp, lastEnemyHp;
        public void ConfigureFonts(TMP_FontAsset body,TMP_FontAsset heading){bodyFont=body;headingFont=heading;}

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

            endTurnButton.onClick = new Button.ButtonClickedEvent();
            endTurnButton.onClick.AddListener(HandleEndTurnButton);
            presentation = new BattlePresentation(intentText,logText,actionPointsText,diceText,playerHpBar,enemyHpBar,playerHpLabel,enemyHpLabel,handPanel,endTurnButton,bodyFont,headingFont);
            pause=gameObject.AddComponent<BattlePause>();pause.Initialize((RectTransform)intentText.transform.parent,endTurnButton,intentText);
            lastPlayerHp=player.Hp;lastEnemyHp=logic.Enemy.Hp;
            playerHpBar.maxValue = player.MaxHp;

            diceText.text = "";
            logic.StartTurn();
        }

        void Refresh()
        {
            intentText.text = DescribeIntent(logic.CurrentIntent);
            actionPointsText.text = "Действия: " + logic.ActionPoints + "/" + BattleLogic.ActionsPerTurn;
            presentation.SetHealth(logic.Player.Hp,logic.Player.MaxHp,logic.Enemy.Hp,logic.Enemy.MaxHp);
            if(logic.Player.Hp<lastPlayerHp||logic.Enemy.Hp<lastEnemyHp)presentation.Pulse(logic.Player.Hp<lastPlayerHp);
            lastPlayerHp=logic.Player.Hp;lastEnemyHp=logic.Enemy.Hp;
            if (playerHpLabel != null)
                playerHpLabel.text = $"{logic.Player.Name} · {logic.Player.Hp}/{logic.Player.MaxHp}";

            if (enemyHpLabel != null)
                enemyHpLabel.text = $"{logic.Enemy.Name} · {logic.Enemy.Hp}/{logic.Enemy.MaxHp}";

            for (int i = handPanel.childCount - 1; i >= 0; i--)
                {var old=handPanel.GetChild(i);old.gameObject.SetActive(false);Destroy(old.gameObject);}

            foreach (var card in logic.Hand)
            {
                var c = card;
                var btn = Instantiate(cardPrefab, handPanel);
                btn.Setup(c, logic.CanPlay(c), () => {if(!ScreenFader.IsBusy&&!showingRoll&&!ending&&!pause.Paused)logic.PlayCard(c);});
                btn.ApplyPresentation(c,bodyFont,headingFont, c.type==CardType.Attack?logic.EnemyInfo.DcFor(c.zone):c.difficulty);
            }

            endTurnButton.interactable = !showingRoll && !ending && logic.Outcome == BattleOutcome.None;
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
            if(rollAnimation!=null)StopCoroutine(rollAnimation);
            showingRoll=true;
            rollAnimation=StartCoroutine(AnimateRoll(r));
        }
        IEnumerator AnimateRoll(RollResult r)
        {
            presentation.ShowRoll(true);
            if(DialoguePreferences.Transitions){for(float t=0;t<.38f;){if(pause.Paused){yield return null;continue;}t+=Time.unscaledDeltaTime;presentation.RollNumber(1+((int)(t*45)%20),false);diceText.text="Бросок…";yield return null;}}
            presentation.RollNumber(r.roll,true);
            string result=r.crit?"Критический успех":r.fumble?"Критический провал":r.success?"Успех":"Неудача";
            string color=r.success?"#BDD5A4":"#F2A6A6";
            string details=r.crit||r.fumble?"Натуральный бросок: "+r.roll:"Итог: "+r.Total+" · Сложность: "+r.dc;
            diceText.text=$"<size=42><color={color}>{result}</color></size>\n<size=27>{details}</size>";
            if(DialoguePreferences.Transitions){for(float t=0;t<.42f;){if(!pause.Paused)t+=Time.unscaledDeltaTime;yield return null;}}else yield return null;
            showingRoll=false;rollAnimation=null;
            endTurnButton.interactable=ending ? BattleNavigation.CanReturn||!BattleNavigation.IsEncounterActive : logic.Outcome==BattleOutcome.None;
            if(ending)presentation.ShowOutcome(logic.Outcome);
        }

        void AddLog(string line)
        {
            logLines.Add(line);
            int removed = 0;
            if (logLines.Count > 40)
            {
                removed = logLines[0].Length + 1;
                logLines.RemoveAt(0);
            }
            var text = string.Join("\n", logLines);
            if (presentation != null) presentation.RefreshLog(text, removed);
            else logText.text = text;
        }

        void HandleEndTurnButton()
        {
            if(ScreenFader.IsBusy||showingRoll||pause.Paused)return;
            if (logic.Outcome == BattleOutcome.None) { presentation.ShowRoll(false);diceText.text="";logic.EndTurn(); }
            else if (BattleNavigation.CanReturn) { if(BattleNavigation.TryReturn(logic.Outcome))endTurnButton.interactable=false; }
            else if(!BattleNavigation.IsEncounterActive) { if(SceneNavigation.TryLoad("MainMenu"))endTurnButton.interactable=false; }
            else Debug.LogWarning("Encounter return unavailable; source scene must remain loaded.");
        }

        void EndBattle(BattleOutcome outcome)
        {
            ending=true;
            intentText.text = outcome == BattleOutcome.Win ? "Победа" : "Поражение";
            TMP_Text label = endTurnButton.GetComponentInChildren<TMP_Text>();
            if(label)label.text=BattleNavigation.IsEncounterActive||BattleNavigation.CanReturn?"Продолжить историю":"В главное меню";
            endTurnButton.interactable=!showingRoll;
            if(!showingRoll)presentation.ShowOutcome(outcome);
            // Integrated encounters must return through the callback, not invoke scene-switch UnityEvents.
            if(!BattleNavigation.IsEncounterActive&&!BattleNavigation.CanReturn){
                if(outcome==BattleOutcome.Win)onWin?.Invoke();else onLose?.Invoke();
            }
        }
        void Update(){if(presentation!=null&&(pause==null||!pause.Paused))presentation.Tick();}
        void OnDestroy(){if(logic!=null){logic.OnLog-=AddLog;logic.OnRoll-=ShowRoll;logic.OnStateChanged-=Refresh;logic.OnBattleEnd-=EndBattle;}}
    }
}
