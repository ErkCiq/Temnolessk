# Темнолесск: API нарративной системы

Рабочая ветка — `feature/game-state`. Исходная реализация маршрутов до боёв: `72501e344cd35fd85d34cc99d663601e9515e645`; дополнения по сохранению и исходам описаны в [API_SaveAndCombat.md](API_SaveAndCombat.md). Актуальный HEAD ветки можно посмотреть через `git rev-parse HEAD`.

## Устройство

Сюжетные узлы и выборы находятся в JSON `Game/Assets/Resources/Narrative/FirstDaySlice.json`. `NarrativeStory` загружает и проверяет граф; `NarrativeController` исполняет его с переданным `GameState`. В игре передавайте `GameSession.GetOrCreate().State`: контроллер не создаёт собственное состояние. Отдельный экземпляр `GameState` допустим для изолированных тестов.

Система не зависит от Canvas, TMP, кнопок, сцен или графических ресурсов. `BackgroundId` — строковый идентификатор для будущего UI; он сам по себе не загружает картинку. Боевая граница — тип узла и `EncounterId`; результат передаётся в контроллер через API из [API_SaveAndCombat.md](API_SaveAndCombat.md), без зависимости от боевого модуля.

Согласованный API `GameState` и `GameSession` сохранён; в `GameState` добавлены свойства и методы для поручения и первого ночлега, перечисленные ниже. Во время сюжетного перехода внутреннее уведомление `StateChanged` откладывается до момента, когда состояние и текущий узел уже согласованы. Прямые вызовы методов `GameState` вне сюжетного перехода по-прежнему уведомляют синхронно.

## Публичный API

Пространство имён: `Temnolessk.Gameplay.Narrative`. Тип состояния: `Temnolessk.Gameplay.GameState`.

```csharp
public enum NarrativeNodeKind { Dialogue, CombatHandoff }
public enum CombatOutcome { Victory, Defeat }

public sealed class NarrativeStory
{
    public string StartNodeId { get; private set; }
    public IReadOnlyList<NarrativeNode> Nodes { get; }
    public static NarrativeStory LoadJson(string json);
    public bool TryGetNode(string nodeId, out NarrativeNode node);
}

public sealed class NarrativeNode
{
    public string Id { get; private set; }
    public string Speaker { get; private set; }
    public string Text { get; private set; }
    public string BackgroundId { get; private set; }
    public string SourcePassageId { get; private set; }
    public NarrativeNodeKind Kind { get; private set; }
    public string EncounterId { get; private set; }
}

public sealed class NarrativeChoice
{
    public string Id { get; private set; }
    public string Text { get; private set; }
    public string TargetNodeId { get; private set; }
}

public sealed class NarrativeController : IDisposable
{
    public NarrativeStory Story { get; private set; }
    public GameState State { get; private set; }
    public NarrativeNode CurrentNode { get; private set; }
    public event Action<NarrativeNode> NodeChanged;
    public event Action ChoicesChanged;
    public NarrativeController(NarrativeStory story, GameState state);
    public void StartNewGame();
    public IReadOnlyList<NarrativeChoice> GetAvailableChoices();
    public bool TryChoose(string choiceId);
    public NarrativeSaveData ExportState();
    public bool TryRestoreState(NarrativeSaveData saved);
    public bool TryResolveCombat(string encounterId, CombatOutcome outcome);
    public void Dispose();
}
```

`NarrativeCondition` и `NarrativeAction` — внутренние детали реализации, не публичный API. `LoadJson` выбрасывает `ArgumentException` для неподдерживаемых или некорректных данных, в том числе отсутствующих целевых узлов и повторяющихся идентификаторов. `TryGetNode` возвращает `false` и `null` для неизвестного ID.

Дополнения в пространстве имён `Temnolessk.Gameplay`:

```csharp
public enum FirstNightLodging { None, Room, Stable }
public enum FirstNightLocation { Unknown, Street, Room, Stable }

// Новые члены существующего класса GameState:
public bool BoxQuestActive { get; private set; }
public FirstNightLodging Lodging { get; private set; }
public FirstNightLocation NightLocation { get; private set; }
public bool NightFightStarted { get; private set; }
public bool NightWounded { get; private set; }
public bool TryBookFirstNightLodging(FirstNightLodging lodging);
public bool RecordBoxQuestAccepted();
public bool RecordFirstNightLocation();
public bool RecordNightFightStarted();
```

`TryBookFirstNightLodging` списывает 8 золотых за `Room` или 3 за `Stable` и записывает бронь как одну операцию; при недостатке денег, недопустимом значении, существующей брони или уже определённом месте ночлега возвращает `false` без изменений. `RecordBoxQuestAccepted` фиксирует принятие поручения. `RecordFirstNightLocation` один раз определяет место по брони: `Room`, `Stable` или `Street` без брони. `RecordNightFightStarted` устанавливает `NightFightStarted` и `NightWounded` вместе, повторный вызов не меняет состояние. Все эти поля сбрасываются при `ResetNewGame`. Каждое успешное изменение вызывает одно `StateChanged`.

В `story_fixed4` PID 83 записывает ранение при начале столкновения; здесь воспроизведено это поведение. Нужно подтверждение автора, когда именно должен появляться факт ранения и как его будет устанавливать будущая боевая система.

До `StartNewGame()` текущий узел равен `null`, а список выборов пуст. `StartNewGame()` вызывает `ResetNewGame()` общего состояния и устанавливает стартовый узел. Чтение узла и `GetAvailableChoices()` не выполняют действий; список — снимок, поэтому при нажатии нужно передать ID в `TryChoose`, который заново проверит актуальные условия. Недоступный или неизвестный выбор возвращает `false`, не меняя ни узел, ни состояние.

При успешном переходе уведомляются подписчики `NodeChanged` и `ChoicesChanged`. Если переход изменил `GameState`, `StateChanged` вызывается после установки нового узла, до этих двух событий. Внешнее изменение `GameState` тоже вызывает `ChoicesChanged`, чтобы UI перечитал доступные варианты. События синхронные. Повторный переход из обработчика во время уже выполняющегося перехода не допускается: `TryChoose` вернёт `false`, `StartNewGame` выбросит `InvalidOperationException`. `Dispose()` отписывает контроллер от `StateChanged`.

Как и у обычных событий C#, исключение обработчика распространяется вызывающему коду. Если исключение возникло в уведомлении после успешного действия, переход уже совершён; повторять покупку автоматически не следует. Узел и состояние при этом остаются согласованными.

## Формат JSON

Корень содержит `startNodeId` и массив `nodes`. У каждого узла обязательный уникальный `id`, необязательные `speaker`, `text`, `backgroundId`, `sourcePassageId`, `kind`, `encounterId`, `onEnter` и `choices`. Вариант содержит уникальный во всём графе `id`, непустой `text`, существующий `targetNodeId`, необязательные массивы `conditions` и `actions`. Идентификаторы регистрозависимы. В текущем срезе `sourcePassageId` сохраняет PID рабочего `story_fixed4.html`.

```json
{
  "startNodeId": "drinks",
  "nodes": [
    {
      "id": "drinks", "speaker": "Трактирщик",
      "text": "Вода — одно золотое. Ром — два. Выбирай.",
      "backgroundId": "tavern",
      "choices": [
        {
          "id": "buy_rum", "text": "Ром.", "targetNodeId": "rum",
          "conditions": [{ "kind": "gold_at_least", "value": 2 }],
          "actions": [{ "kind": "spend_gold", "value": 2 }]
        }
      ]
    },
    { "id": "rum", "text": "Вы отсчитываете два золотых.", "backgroundId": "tavern" }
  ]
}
```

Все условия выбора должны выполняться одновременно. Поддерживаются:

| `kind` условия | Параметр | Проверка |
| --- | --- | --- |
| `gold_at_least` | положительный `value` | достаточно золота |
| `day_is` | положительный `value` | текущий день равен значению |
| `visited`, `not_visited`, `can_record_visit` | `name`: `church`, `casino`, `mayor_house` | посещение или возможность зарегистрировать первое посещение |
| `fact_true`, `fact_false` | `name` из списка фактов ниже | наличие или отсутствие факта |
| `first_day_evening` | нет | наступил вечер первого дня по `GameState.IsFirstDayEvening` |
| `night_location_is` | `name`: `street`, `room`, `stable` | выбранное место первого ночлега |

Действия: `spend_gold` и `add_gold` с положительным `value`; `record_visit` с именем локации; `book_lodging` с `name` `room` или `stable`; `record_fact` с именем `rum_consumed`, `casino_clue`, `crypt_found`, `deacon_letter_read`, `isolda_met`, `isolda_invitation`, `box_quest_active`, `first_night_location` или `night_fight_started`. Цены ночлега определяются `GameState.TryBookFirstNightLodging`. Повторная фиксация уже установленного факта успешна и не вызывает изменения состояния. Учёт визита вызывает существующий `TryRecordFirstVisit`; он сам по себе не является общим правилом запрета повторного входа в локацию.

Для отсутствия частичных изменений на одном переходе допускается максимум одно действие: либо в `actions` выбора, либо в `onEnter` целевого узла. Стартовый узел не может иметь `onEnter`. Действие тоже проверяется на возможность выполнения до перехода, даже если соответствующее условие не записано. `JsonUtility` игнорирует неизвестные поля JSON; поддержка новых типов условий и действий требует изменения кода.

Обычный `kind` — `dialogue` или отсутствует. `combat_handoff` требует непустой `encounterId` и не может содержать выборы. Внешний код может распознать необходимость передачи управления и передать результат через `TryResolveCombat`.

| `EncounterId` | Узел | Точка начала боя |
| --- | --- | --- |
| `hunters_alchemist` | `pid_50`, PID 50 | игрок напал на охотников возле дома алхимика |
| `night_vampire` | `pid_83`, PID 83 | ночное столкновение с вампиром |

Подписчик `NodeChanged` получает узел с `Kind == NarrativeNodeKind.CombatHandoff` и соответствующим `EncounterId`. Это уведомление не вызывает боевой модуль; граф ожидает результата. После передачи победы или поражения `TryResolveCombat` переводит повествование в соответствующий узел.

## Пример подключения к существующему MonoBehaviour

Этот пример показывает контракт для интеграции и не добавлен в сцену. Вызовите `NewGame` из существующей логики начала игры, а `Choose` — с ID выбранного варианта. `GameSession.GetOrCreate()` работает только в Play Mode.

```csharp
using Temnolessk.Gameplay;
using Temnolessk.Gameplay.Narrative;
using UnityEngine;

public sealed class NarrativeIntegrationExample : MonoBehaviour
{
    private NarrativeController narrative;

    private void Awake()
    {
        TextAsset asset = Resources.Load<TextAsset>("Narrative/FirstDaySlice");
        if (asset == null) { Debug.LogError("Narrative data not found"); enabled = false; return; }
        NarrativeStory story = NarrativeStory.LoadJson(asset.text);
        narrative = new NarrativeController(story, GameSession.GetOrCreate().State);
        narrative.NodeChanged += OnNodeChanged;
        narrative.ChoicesChanged += OnChoicesChanged;
    }

    public void NewGame() => narrative.StartNewGame();

    public bool Choose(string choiceId) => narrative.TryChoose(choiceId);

    private void OnNodeChanged(NarrativeNode node)
    {
        Debug.Log($"{node.Speaker}: {node.Text} (background: {node.BackgroundId})");
        // Здесь существующий UI может отобразить реплику и выбрать фон по ID.
    }

    private void OnChoicesChanged()
    {
        foreach (NarrativeChoice choice in narrative.GetAvailableChoices())
            Debug.Log($"{choice.Id}: {choice.Text}");
        // Здесь существующий UI может перестроить кнопки, сохранив ID каждого выбора.
    }

    private void OnDestroy()
    {
        if (narrative == null) return;
        narrative.NodeChanged -= OnNodeChanged;
        narrative.ChoicesChanged -= OnChoicesChanged;
        narrative.Dispose();
    }
}
```

Для HUD состояние доступно как `GameSession.GetOrCreate().State` или `narrative.State`; золото — `State.Gold`, остальные характеристики и `StateChanged` описаны в существующем API `GameState`.

## Реализованные маршруты и ограничения

Новая игра → улица → трактир → разговор о празднике → покупка рома за 2 золотых → разговор → улица → церковь → осмотр → крипта. Вода доступна за 1 золотой по решению Бонарта. Покупка рома и его употребление разделены: `IsIntoxicated` меняется только при употреблении; `CryptFound` — при входе в крипту, а не при входе в церковь.

Дополнительно можно принять поручение на ящик в трактире, выйти к дому алхимика и выбрать нападение на охотников. Ко второму бою ведёт ночлег на улице, в комнате за 8 золотых или в конюшне за 3. После двух первых посещений церкви и казино на улице появляется вариант ночлега; через трактир переход ко сну также доступен в соответствии с исходным passage. При передаче управления в обоих случаях доступны указанные выше `EncounterId`.

Это ограниченные маршруты, а не полный импорт Twine. Дом бургомистра и другие варианты у дома алхимика пока не перенесены. Результаты боёв ведут к авторским узлам PID 68/69 и 85/86; после ночного боя дальнейший выбор похитителя ожидает согласования. Доступны только первые посещения церкви и казино; поведение повторного входа требует согласования. Дешёвая комната, второй день, `night_seen` и волчий квест не добавлены. Дисковое сохранение, состояние самого боя и полноценная Harlowe-совместимость остаются вне этого модуля.

Открытые вопросы автору, включая формулировку награды за поручение, место ночлега и время установки ранения, собраны в [Story_fixed4_open_questions.md](Story_fixed4_open_questions.md). После исключения дешёвой комнаты её обещание опущено из реплики PID 19; другую награду срез не задаёт.

## Проверки

Unity 6000.6.12f1, PlayMode, набор `Temnolessk.Gameplay.Tests`: **50 из 50 прошли**. Проверены сохранение и восстановление, оба исхода обоих боёв, маршруты, покупки, события и сброс. Система записи JSON на диск и внутренняя реализация боя в этот набор не входят.
