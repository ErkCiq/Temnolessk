# Сохранение повествования и результат боя

## Сохранение

`Temnolessk.Gameplay.GameStateSnapshot` и `Temnolessk.Gameplay.Narrative.NarrativeSaveData` — `[Serializable]` классы с публичными полями, совместимые с `JsonUtility`. Нарративный снимок содержит `int Version`, `string NodeId` и `GameStateSnapshot State`. Снимок GameState включает все его текущие сохраняемые поля и собственный `Version`; вычисляемый `IsFirstDayEvening` восстанавливается из остальных данных. Текущая версия обоих форматов — 1.

```csharp
GameStateSnapshot GameState.ExportState();
bool GameState.TryRestoreState(GameStateSnapshot snapshot);
NarrativeSaveData NarrativeController.ExportState();
bool NarrativeController.TryRestoreState(NarrativeSaveData saved);
```

`ExportState` создаёт независимый снимок. Вызов у контроллера до запуска повествования или во время перехода вызывает `InvalidOperationException`. `TryRestoreState` проверяет версию, данные состояния и существование сюжетного узла; при ошибке возвращает `false` без изменений. Успешное восстановление одновременно устанавливает общее состояние и узел, затем синхронно вызывает `StateChanged`, `NodeChanged` и `ChoicesChanged`. Действия при входе в узел повторно не выполняются. Исключения подписчиков распространяются вызывающей стороне после совершённого восстановления. Код дискового сохранения остаётся у интегратора.

```csharp
string json = JsonUtility.ToJson(narrative.ExportState());
// Записать json своей системой сохранений.
NarrativeSaveData data = JsonUtility.FromJson<NarrativeSaveData>(json);
bool restored = narrative.TryRestoreState(data);
```

Снимок хранит точку передачи управления бою, но не внутреннее состояние уже запущенной боевой системы. Проверяется существование ID узла и инварианты GameState; совместимость состояния с конкретным узлом целиком не доказывается. Старые форматы и миграция пока не реализованы.

## Результат боя

```csharp
public enum CombatOutcome { Victory, Defeat }
public bool NarrativeController.TryResolveCombat(string encounterId, CombatOutcome outcome);
```

После окончания боя вызовите, например, `narrative.TryResolveCombat("hunters_alchemist", CombatOutcome.Victory)`. Метод принимает только результат текущего узла с тем же `EncounterId`. Неизвестный бой, результат, повторный вызов или отсутствие соответствующего перехода дают `false` без изменений. Результаты задаются в JSON узла `combatOutcomes`: `result` равен `victory` или `defeat`, `targetNodeId` — существующий узел. Переход и изменение фактов используют обычные события контроллера и GameState.

| Бой | Победа | Поражение |
| --- | --- | --- |
| `hunters_alchemist` | PID 68, победа над охотниками и помощь алхимику | PID 69, изгнание алхимика |
| `night_vampire` | PID 85 | PID 86 |

После охотников доступен выход на улицу. После ночного результата повествование пока останавливается: правила выбора похитителя не согласованы. Повторный доступ к маршруту боя с охотниками закрыт в этом срезе. Оставленные алхимиком зелья упомянуты в тексте; система инвентаря не подключена.

## Сценарий fixed5

Сверены 90 passage по PID, названию и содержимому: единственное изменение относительно переданного `story_fixed4` — исправление цены воды в PID 6 с двух золотых на один. В Unity уже списывается один золотой. Решения об исключении дешёвой комнаты, `night_seen`, волчьего квеста и второго дня сохраняются.
