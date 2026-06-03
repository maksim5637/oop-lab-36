# docs/test-strategy.md — Стратегія тестування Lab 36

## 1. Критичні сценарії

Визначені на основі бізнес-правил BR-01..BR-05 та ризиків Lab 35:

| Пріоритет | Сценарій | Тип тесту |
|---|---|---|
| 🔴 Критичний | Ваговий ліміт 25 кг: граничні значення | Unit |
| 🔴 Критичний | Унікальність предметів (HashSet) | Unit |
| 🔴 Критичний | Серіалізація/десеріалізація всіх типів Item | Integration |
| 🔴 Критичний | Пошкоджений або відсутній файл збереження | Integration |
| 🟠 Важливий | Strategy-бонус рідкісності для всіх 5 рівнів | Unit |
| 🟠 Важливий | Крафтинг: рівень, інгредієнти, результат | Unit |
| 🟠 Важливий | Result<T>.Fail при будь-якій помилці домену | Unit |
| 🟡 Середній | Composite-фільтр AND | Unit |
| 🟡 Середній | Equipment.BonusStrategy підміна | Unit |
| 🟡 Середній | Відновлення стану + бізнес-операція | Integration |

---

## 2. Частини коду, найважчі для тестування

### `Program.cs` (Console)
**Проблема**: весь UI — вивід у консоль, `Console.ReadLine()`.  
**Рішення**: не тестуємо напряму. Application-шар тестується через unit tests.

### `JsonInventoryRepository` (async I/O)
**Проблема**: залежить від файлової системи, реального диска.  
**Рішення**: Integration tests з `Path.GetTempPath()` + `IDisposable` cleanup. Не мокаємо FS.

### `InventoryGrid` (2D placement)
**Проблема**: складна просторова логіка розміщення в сітці.  
**Рішення**: тестуємо через `Inventory.AddItem()` (not `InventoryGrid` directly).

### `CraftingService.ConsumeResource` (private)
**Проблема**: приватний метод.  
**Рішення**: тестуємо через публічний `Craft()`, перевіряємо побічний ефект (кількість ресурсів).

---

## 3. Де потрібні моки, де реальна інтеграція

### Моки (`Moq`)
- `IInventoryRepository` у `InventoryServiceMockTests` — перевіряємо що `Save()` викликається **лише при успіху**
- Перевірка кількості викликів (`Times.Once`, `Times.Never`)
- Симуляція виняток від репозиторію

### Реальна інтеграція
- `JsonInventoryRepository` — реальна файлова система (tmpdir)
- Весь цикл: create → save → reload → business operation

---

## 4. Негативні сценарії, які можуть зламати проєкт

| Сценарій | Ризик |
|---|---|
| `LoadAsync` на порожній файл | `NullReferenceException` якщо `dto == null` не перевіряється |
| Concurrent write (два Save одночасно) | Гонка файлів (Lab 37) |
| `CancellationToken` при Save | `OperationCanceledException` — тест покриває |
| Inventory з 0 предметів → `GetStats()` | `MaxBy` повертає null — перевіряємо |
| `AdditiveRarityBonus` з від'ємним bonusPerTier | Може дати менше базового — не заборонено |
| Крафт коли інвентар заповнений | `AddItem` повертає Fail — `CraftingService` це обробляє |

---

## 5. Тест-піраміда

```
       ╱╲
      ╱  ╲          Integration Tests (14+)
     ╱ IT ╲         — persistence, full cycles, fault
    ╱──────╲
   ╱        ╲
  ╱  Unit    ╲      Unit Tests (35+)
 ╱  Tests    ╲     — domain logic, boundaries, mocks
╱─────────────╲
```

**Принцип**: доменна логіка (80%) покрита швидкими unit tests без I/O.  
Інтеграційні тести (20%) підтверджують взаємодію компонентів.
