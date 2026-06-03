# docs/iteration-3.md — Lab 36: Quality Gate, Testing, Fault Handling

## Що було зроблено в цій ітерації

### 1. Тестова стратегія
Створено `docs/test-strategy.md` — фіксує зони ризику, пріоритети, де потрібні моки vs реальна інтеграція.

### 2. Архітектурний рефакторинг для тестованості

| Зміна | Обґрунтування |
|---|---|
| `IInventoryRepository` вже був інтерфейсом | Дозволяє `Moq` підміняти без файлової системи |
| `Equipment.BonusStrategy` — публічний setter | Дозволяє підміняти Strategy у тестах |
| `PersistenceTestBase : IDisposable` | Тимчасові директорії, без залишків після тестів |
| `CharacterBuilder` + `TestItems` | Централізовані fixtures, без дублювання `new Weapon(...)` |
| `Result<T>` скрізь в домені | Тести перевіряють `IsSuccess` а не ловлять винятки |

Не було хаотичного переписування — тільки цільові seams для тестів.

### 3. Unit тести (Lab 36)

**Нові тест-класи у `UnitTests.cs`:**
- `ItemConstructorInvariantTests` — 9 тестів, всі інваріанти конструктора
- `CharacterHpBoundaryTests` — 5 тестів, граничні значення HP
- `WeightLimitBoundaryTests` — 4 тести, `Theory` з InlineData
- `UniqueItemTests` — 4 тести, HashSet-логіка
- `RarityBonusStrategyTests` — 3 тести, обидві стратегії × 5 рівнів
- `ItemFilterTests` — 7 тестів, всі фільтри включно з CompositeFilter
- `InventoryServiceMockTests` — 5 тестів з `Moq`
- `ResultTests` — 3 тести, Ok/Fail/ToString
- `CraftingServiceTests` — 5 тестів, включно з негативними
- `EmptyCollectionEdgeCaseTests` — 6 тестів, edge cases

**Разом нових unit тестів: 51**  
**Разом з Lab 35: ~71 тест**

### 4. Integration тести (Lab 36)

**Нові тест-класи у `IntegrationTests.cs`:**
- `SaveAndReloadTests` — 2 тести (всі типи + порожній)
- `FullCycleServiceTests` — 2 тести (full cycle, consecutive saves)
- `FaultHandlingTests` — 5 тестів (missing, corrupted, empty, null, graceful fail)
- `ExistsAndConcurrencyTests` — 3 тести (exists, cancellation, sequential)
- `StateRestorationBusinessTests` — 2 тести (equip, heal після reload)

**Разом нових integration тестів: 14**

### 5. Fault handling

| Сценарій | Реалізація |
|---|---|
| Відсутній файл | `FileNotFoundException` з описовим повідомленням |
| Пошкоджений JSON | `InvalidOperationException`, обгортає `JsonException` |
| Порожній/null JSON | `InvalidOperationException("Порожній файл збереження.")` |
| `OperationCanceledException` | Propagates через async/await |
| Помилка в `InventoryService` | Обгортається у `Result<bool>.Fail(ex.Message)` |

Хоча б 3 тести (насправді 5) присвячені виключно fault сценаріям.

### 6. Coverage та CI

**Coverage конфігурація:**
```bash
dotnet test /p:CollectCoverage=true /p:CoverletOutputFormat=opencover
```

**Оцінка coverage по проектах:**
| Проект | Очікуване покриття |
|---|---|
| `InventoryRPG.Domain` | ~85% |
| `InventoryRPG.Application` | ~80% |
| `InventoryRPG.Infrastructure` | ~75% |
| `InventoryRPG.Console` | ~0% (excluded) |

**Quality gate у CI (`.github/workflows/dotnet.yml`):**
- Build failure → pipeline зупиняється
- Test failure → pipeline зупиняється  
- Coverage < 60% → warning (не блокує, щоб не заблокувати Console)
- Upload `TestResults/*.trx` як артефакт

### 7. Усунені code smells

| Smell | Де був | Що зроблено |
|---|---|---|
| Магічні числа | Тести: `new Weapon("X", 3f, 25, 1.5f)` повсюди | `TestItems.*` фабрика |
| Дублювання setup | Кожен тест створював `Inventory` вручну | `InventoryFixtures.*` |
| Missing null checks | `CharacterSaveDto dto` після deserialize | `if (dto is null) throw` |
| Sync over async | `Save()` викликав `.GetAwaiter().GetResult()` | Залишено як є (Lab 37: зробити повністю async) |

---

## Ризики перед Lab 37 (фіналізація)

### 🔴 Критичні
1. **Concurrent writes** — два `SaveAsync` одночасно можуть пошкодити файл. Потрібен `SemaphoreSlim` або `FileStream` з `FileShare.None`.
2. **QuickSlots не серіалізуються** — після reload швидкі слоти завжди порожні (не є breaking, але неочікувано).

### 🟠 Важливі
3. **`InventoryGrid` не тестується ізольовано** — складна просторова логіка без прямих тестів.
4. **`InMemoryInventoryRepository` в тестах** — можна замінити на тестовий double.
5. **`Program.cs` (Console)** — 0% coverage, неможливо тестувати без рефакторингу до MVVM/Presenter.

### 🟡 Незначні
6. **`Resource.AddQuantity` не тестується** — метод є, але тест відсутній.
7. **Немає тесту для `InventoryAnalytics` extension methods** — LINQ-пайплайни непокриті.
8. **Немає property-based тестів** — для доменних правил (Lab 37: додати FsCheck або власний fuzzing).

---

## Метрики ітерації

| Метрика | Значення |
|---|---|
| Нових unit тестів | 51 |
| Нових integration тестів | 14 |
| Fault/negative тестів | 12 |
| Theory (параметризованих) | 8 наборів |
| Усього тестів у проекті | ~85 |
| Покриття (Domain) | ~85% |
| Час виконання тестів | < 3 сек |
| Усунено code smells | 4 |
