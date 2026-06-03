# docs/test-matrix.md — Матриця відповідності Use Cases і Тестів

## Use Cases → Тести

| Use Case | Тип | Тест-клас | Тест-метод | Статус |
|---|---|---|---|---|
| UC-1: Підібрати предмет | Unit | `WeightLimitBoundaryTests` | `AddSingleItem_WeightAtBoundary` | ✅ |
| UC-1: Підібрати предмет | Unit | `UniqueItemTests` | `AddSameItem_Twice_SecondFails` | ✅ |
| UC-1: Підібрати предмет | Unit | `InventoryServiceMockTests` | `AddItem_Success_CallsSaveOnce` | ✅ |
| UC-1: Підібрати предмет | Unit | `InventoryServiceMockTests` | `AddItem_Failure_DoesNotCallSave` | ✅ |
| UC-2: Екіпірувати предмет | Unit | `RarityBonusStrategyTests` | `Equipment_CanSwapStrategy_*` | ✅ |
| UC-2: Екіпірувати предмет | Integration | `StateRestorationBusinessTests` | `AfterReload_EquipItem_WorksCorrectly` | ✅ |
| UC-3: Використати Consumable | Unit | `EmptyCollectionEdgeCaseTests` | `Character_UseItem_NotInInventory_ReturnsFail` | ✅ |
| UC-3: Використати Consumable | Unit | `InventoryServiceMockTests` | `UseItem_ConsumableRemoved_AfterUse` | ✅ |
| UC-3: Використати Consumable | Integration | `StateRestorationBusinessTests` | `AfterReload_UseConsumable_HealsCharacter` | ✅ |
| UC-4: Зберегти стан | Integration | `SaveAndReloadTests` | `SaveAndLoad_AllItemTypes_PreservedCorrectly` | ✅ |
| UC-4: Зберегти стан | Integration | `FullCycleServiceTests` | `MultipleConsecutiveSaves_LastStateWins` | ✅ |
| UC-5: Відновити стан | Integration | `FaultHandlingTests` | `LoadAsync_MissingFile_ThrowsFileNotFoundException` | ✅ |
| UC-5: Відновити стан | Integration | `FaultHandlingTests` | `LoadAsync_CorruptedJson_ThrowsInvalidOperationException` | ✅ |
| UC-5: Відновити стан | Unit | `InventoryServiceMockTests` | `RestoreState_RepositoryNotExists_ReturnsFail` | ✅ |
| UC-5: Відновити стан | Unit | `InventoryServiceMockTests` | `RestoreState_RepositoryThrows_ReturnsFail` | ✅ |
| UC-6: Пошук і фільтрація | Unit | `ItemFilterTests` | `TypeFilter_ReturnsOnlyMatchingType` | ✅ |
| UC-6: Пошук і фільтрація | Unit | `ItemFilterTests` | `CompositeFilter_AND_BothConditionsRequired` | ✅ |
| UC-6: Пошук і фільтрація | Unit | `ItemFilterTests` | `CompositeFilter_NoMatch_ReturnsEmpty` | ✅ |

---

## Бізнес-правила → Тести

| Бізнес-правило | Тест-клас | Покриття |
|---|---|---|
| BR-01: Ліміт ваги 25 кг | `WeightLimitBoundaryTests` | ✅ 4 варіанти |
| BR-02: Ліміт сітки | `InventoryTests.GridTests` (Lab35) | ✅ |
| BR-03: Унікальність предметів | `UniqueItemTests` | ✅ 4 варіанти |
| BR-04: Бонус рідкісності × Strategy | `RarityBonusStrategyTests` | ✅ 2 стратегії × 5 рівнів |
| BR-05: Аналітика / GetStats | `EmptyCollectionEdgeCaseTests` | ✅ порожній стан |

---

## Негативні сценарії → Тести

| Негативний сценарій | Тест | Очікуваний результат |
|---|---|---|
| Порожня назва предмета | `ItemConstructorInvariantTests.Weapon_EmptyOrWhitespaceName_Throws` | `ArgumentException` |
| Нульова вага | `ItemConstructorInvariantTests.Weapon_NonPositiveWeight_Throws` | `ArgumentOutOfRangeException` |
| Броня у слот зброї | `ItemConstructorInvariantTests.Armor_WeaponSlot_Throws` | `ArgumentException` |
| Перевищення ваги | `WeightLimitBoundaryTests.AddItems_CumulativeWeightExceedsLimit_LastRejected` | `Result.Fail` |
| Дублікат предмета | `UniqueItemTests.AddSameItem_Twice_SecondFails` | `Result.Fail` |
| Відсутній файл | `FaultHandlingTests.LoadAsync_MissingFile_Throws` | `FileNotFoundException` |
| Пошкоджений JSON | `FaultHandlingTests.LoadAsync_CorruptedJson_Throws` | `InvalidOperationException` |
| Порожній файл | `FaultHandlingTests.LoadAsync_EmptyFile_Throws` | `InvalidOperationException` |
| Repo кидає виняток | `InventoryServiceMockTests.RestoreState_RepositoryThrows_ReturnsFail` | `Result.Fail` |
| Крафт без рецепту | `CraftingServiceTests.Craft_RecipeNotFound_ReturnsFail` | `Result.Fail` |
| Крафт: низький рівень | `CraftingServiceTests.Craft_LevelTooLow_ReturnsFail` | `Result.Fail` |
| Крафт: мало ресурсів | `CraftingServiceTests.Craft_InsufficientIngredients_ReturnsFail` | `Result.Fail` |

---

## Загальна статистика

| Категорія | Кількість |
|---|---|
| Unit тести (Lab 36 нові) | 35+ |
| Integration тести (Lab 36 нові) | 14+ |
| Тести з Lab 35 (збережено) | ~20 |
| **Всього** | **~70** |
| Fault/Negative тести | 12 |
| Theory (параметризовані) | 8 наборів |
