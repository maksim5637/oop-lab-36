# TESTING.md — InventoryRPG Lab 36

## Як запустити тести

### Усі тести (базова команда)
```bash
dotnet test
```

### З детальним виводом
```bash
dotnet test --verbosity normal
```

### Тільки unit або integration тести
```bash
dotnet test --filter "FullyQualifiedName~UnitTests"
dotnet test --filter "FullyQualifiedName~IntegrationTests"
```

### З coverage (локально)
```bash
dotnet test \
  /p:CollectCoverage=true \
  /p:CoverletOutputFormat=opencover \
  /p:CoverletOutput=./TestResults/coverage.opencover.xml \
  /p:Exclude="[InventoryRPG.Console]*"
```

### HTML-звіт coverage
```bash
# Встановити reportgenerator (один раз)
dotnet tool install -g dotnet-reportgenerator-globaltool

# Згенерувати звіт
reportgenerator \
  -reports:"**/coverage.opencover.xml" \
  -targetdir:"coverage-report" \
  -reporttypes:Html

# Відкрити звіт
open coverage-report/index.html        # macOS
xdg-open coverage-report/index.html   # Linux
start coverage-report/index.html      # Windows
```

---

## Структура тестів

```
tests/InventoryRPG.Tests/
├── UnitTests.cs          ← 35+ unit тестів (критична доменна логіка)
├── IntegrationTests.cs   ← 14+ інтеграційних тестів (persistence, fault)
├── TestFixtures.cs       ← Builders та фікстури для тестових даних
├── InventoryTests.cs     ← Тести з Lab 35 (збережено, розширено)
└── Lab35Tests.cs         ← Тести з Lab 35 (збережено)
```

---

## Покриті сценарії

### Unit Tests

| Клас тестів | Що перевіряється |
|---|---|
| `ItemConstructorInvariantTests` | Порожня назва, нульова вага, некоректні параметри |
| `CharacterHpBoundaryTests` | HP clamp, IsAlive, HpPercent |
| `WeightLimitBoundaryTests` | Граничні значення 24.9 / 25.0 / 25.01 кг |
| `UniqueItemTests` | Дублікати, видалення та повторне додавання |
| `RarityBonusStrategyTests` | Всі 5 рівнів рідкісності, обидві стратегії |
| `ItemFilterTests` | TypeFilter, RarityFilter, MaxWeightFilter, NameFilter, CompositeFilter |
| `InventoryServiceMockTests` | Mock-репозиторій, Save викликається тільки при успіху |
| `ResultTests` | Ok / Fail, ToString |
| `CraftingServiceTests` | Успішний крафт, списання інгредієнтів, рівень, відсутній рецепт |
| `EmptyCollectionEdgeCaseTests` | Порожні колекції, відсутні предмети |

### Integration Tests

| Клас тестів | Що перевіряється |
|---|---|
| `SaveAndReloadTests` | Round-trip всі типи, порожній інвентар |
| `FullCycleServiceTests` | Багатосесійний save/restore, послідовні збереження |
| `FaultHandlingTests` | Відсутній файл, пошкоджений JSON, порожній файл, null JSON |
| `ExistsAndConcurrencyTests` | Exists до/після, CancellationToken, 5 послідовних записів |
| `StateRestorationBusinessTests` | Екіпіровка після відновлення, використання зілля |

### Fault / Negative Tests (мінімум 3 окремо)

1. `LoadAsync_CorruptedJson_ThrowsInvalidOperationException` — пошкоджений JSON
2. `LoadAsync_MissingFile_ThrowsFileNotFoundException` — відсутній файл
3. `LoadAsync_NullJson_ThrowsInvalidOperationException` — null замість об'єкта
4. `InventoryService_RestoreState_OnCorruptFile_ReturnsFail` — graceful Result.Fail
5. `RestoreState_RepositoryThrows_ReturnsFail` — виняток обгорнутий у Result

---

## NuGet пакети для тестів

```xml
<!-- tests/InventoryRPG.Tests/InventoryRPG.Tests.csproj — додати до існуючих -->
<PackageReference Include="Moq"              Version="4.20.*" />
<PackageReference Include="coverlet.msbuild" Version="6.*"   />
```

---

## Quality Gate (CI)

CI у `.github/workflows/dotnet.yml` виконує:
1. `dotnet build` — збірка (pipeline падає якщо не компілюється)
2. `dotnet test` — запуск всіх тестів (pipeline падає якщо тест провалився)
3. Coverage collection через `coverlet.msbuild`
4. Threshold check: мінімум **60% line coverage** по доменних класах
5. Upload артефактів: `TestResults/*.trx` та `coverage.opencover.xml`
