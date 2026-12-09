# Темнолесск: API нарративной системы

Реализация: коммит `beeba767f3e0ca3cb5e442516f151f30530b616a`, ветка `feature/game-state`. Этот документ добавлен отдельным коммитом после реализации; актуальный HEAD ветки можно посмотреть через `git rev-parse HEAD`.

## Устройство

Сюжетные узлы и выборы находятся в JSON `Game/Assets/Resources/Narrative/FirstDaySlice.json`. `NarrativeStory` загружает и проверяет граф; `NarrativeController` исполняет его с переданным `GameState`. В игре передавайте `GameSession.GetOrCreate().State`: контроллер не создаёт собственное состояние. Отдельный экземпляр `GameState` допустим для изолированных тестов.

Система не зависит от Canvas, TMP, кнопок, сцен или графических ресурсов. `BackgroundId` — строковый идентификатор для будущего UI; он сам по себе не загружает картинку. Боевая граница — только тип узла и `EncounterId`, API боя здесь нет.

Публичный API `GameState` и `GameSession` не менялся. Во время сюжетного перехода внутреннее уведомление `StateChanged` откладывается до момента, когда состояние и текущий узел уже согласованы. Прямые вызовы методов `GameState` вне сюжетного перехода по-прежнему уведомляют синхронно.

## Публичный API

Пространство имён: `Temnolessk.Gameplay.Narrative`. Тип состояния: `Temnolessk.Gameplay.GameState`.

```csharp
public enum NarrativeNodeKind { Dialogue, CombatHandoff }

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
    public void Dispose();
}
```

`NarrativeCondition` и `NarrativeAction` — внутренние детали реализации, не публичный API. `LoadJson` выбрасывает `ArgumentException` для неподдерживаемых или некорректных данных, в том числе отсутствующих целевых узлов и повторяющихся идентификаторов. `TryGetNode` возвращает `false` и `null` для неизвестного ID.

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

Действия: `spend_gold` и `add_gold` с положительным `value`; `record_visit` с именем локации; `record_fact` с именем `rum_consumed`, `casino_clue`, `crypt_found`, `deacon_letter_read`, `isolda_met` или `isolda_invitation`. Повторная фиксация уже установленного факта успешна и не вызывает изменения состояния. Учёт визита вызывает существующий `TryRecordFirstVisit`; он сам по себе не является общим правилом запрета повторного входа в локацию.

Для отсутствия частичных изменений на одном переходе допускается максимум одно действие: либо в `actions` выбора, либо в `onEnter` целевого узла. Стартовый узел не может иметь `onEnter`. Действие тоже проверяется на возможность выполнения до перехода, даже если соответствующее условие не записано. `JsonUtility` игнорирует неизвестные поля JSON; поддержка новых типов условий и действий требует изменения кода.

Обычный `kind` — `dialogue` или отсутствует. `combat_handoff` требует непустой `encounterId` и не может содержать выборы. Попав в такой узел, внешний код может распознать необходимость передачи управления; остановка боя, результат и продолжение сценария пока не реализованы.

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

## Реализованный маршрут и ограничения

Новая игра → улица → трактир → разговор о празднике → покупка рома за 2 золотых → разговор → улица → церковь → осмотр → крипта. Вода доступна за 1 золотой по решению Бонарта. Покупка рома и его употребление разделены: `IsIntoxicated` меняется только при употреблении; `CryptFound` — при входе в крипту, а не при входе в церковь.

Это ограниченный маршрут, а не полный импорт Twine. В нём предлагается однократное первое посещение церкви; поведение повторного входа в основные локации требует согласования и не задаётся как общее правило. Другие выборы исходных passage пока не перенесены. Дешёвая комната, второй день, `night_seen` и волчий квест не добавлены. Сохранение на диск, восстановление из произвольного узла, полноценная Harlowe-совместимость и интеграция боя не реализованы.

Открытые вопросы автору: награда за ящик (PID 18), правила выбора похитителя (PID 87–89), подтверждение перехода после письма (PID 81), а также поведение повторного входа в основные локации. До решения эти ветки в срез не включены.

## Проверки

Unity 6000.6.12f1, PlayMode, набор `Temnolessk.Gameplay.Tests`: **34 из 34 прошли**, включая 21 прежний тест и 13 новых тестов нарративной системы. Проверены загрузка и повреждённые ссылки, маршрут и выборы, покупки и недостаток золота, однократность действий при чтении, факты и посещения, события, исключение подписчика, повторный вход в крипту, сброс, отписка и граница боя.
