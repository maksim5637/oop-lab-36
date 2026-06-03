using InventoryRPG.Domain;
using InventoryRPG.Domain.Filters;
using InventoryRPG.Application;
using Moq;
using Xunit;

namespace InventoryRPG.Tests;

// ═══════════════════════════════════════════════════════════════════
// UNIT TESTS — Lab 36
// Покривають: інваріанти, граничні значення, Strategy, сервіси, fault
// ═══════════════════════════════════════════════════════════════════

// ── 1. Інваріанти конструктора Item ─────────────────────────────
public class ItemConstructorInvariantTests
{
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Weapon_EmptyOrWhitespaceName_Throws(string? name)
    {
        Assert.Throws<ArgumentException>(() =>
            new Weapon(name!, 1f, 10, 1f));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    [InlineData(-0.001f)]
    public void Weapon_NonPositiveWeight_Throws(float weight)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new Weapon("Меч", weight, 10, 1f));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Weapon_NonPositiveDamage_Throws(int damage)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new Weapon("Меч", 1f, damage, 1f));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    public void Weapon_NonPositiveRange_Throws(float range)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new Weapon("Меч", 1f, 10, range));
    }

    [Fact]
    public void Armor_WeaponSlot_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            new Armor("Броня", 3f, 20, EquipSlot.Weapon));
    }

    [Fact]
    public void Armor_NoneSlot_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            new Armor("Броня", 3f, 20, EquipSlot.None));
    }

    [Fact]
    public void Armor_NegativeDefense_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new Armor("Броня", 3f, -1, EquipSlot.Body));
    }

    [Fact]
    public void Resource_ZeroQuantity_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new Resource("Камінь", 0.5f, 0));
    }

    [Fact]
    public void Character_EmptyName_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            new Character("", 100));
    }

    [Fact]
    public void Character_ZeroMaxHp_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new Character("Герой", 0));
    }
}

// ── 2. Граничні значення HP ──────────────────────────────────────
public class CharacterHpBoundaryTests
{
    [Fact]
    public void TakeDamage_ExceedingHp_ClampedToZero()
    {
        var hero = new Character("Арес", 100);
        hero.TakeDamage(9999);
        Assert.Equal(0, hero.Hp);
        Assert.False(hero.IsAlive);
    }

    [Fact]
    public void Heal_ExceedingMaxHp_ClampedToMax()
    {
        var hero = new Character("Арес", 100);
        hero.TakeDamage(50);
        hero.Heal(9999);
        Assert.Equal(hero.MaxHp, hero.Hp);
    }

    [Fact]
    public void Heal_FromZeroHp_Works()
    {
        var hero = new Character("Арес", 100);
        hero.TakeDamage(100);
        hero.Heal(50);
        Assert.Equal(50, hero.Hp);
    }

    [Fact]
    public void HpPercent_DeadCharacter_ReturnsZero()
    {
        var hero = new Character("Арес", 100);
        hero.TakeDamage(100);
        Assert.Equal(0f, hero.HpPercent);
    }

    [Fact]
    public void HpPercent_FullHp_Returns100()
    {
        var hero = new Character("Арес", 100);
        Assert.Equal(100f, hero.HpPercent);
    }
}

// ── 3. Ваговий ліміт (BR-01) — граничні значення ────────────────
public class WeightLimitBoundaryTests
{
    [Theory]
    [InlineData(24.9f, true)]
    [InlineData(25.0f, true)]    // рівно на межі — дозволено
    [InlineData(25.01f, false)]  // мінімальне перевищення — відхилено
    [InlineData(30.0f, false)]
    public void AddSingleItem_WeightAtBoundary(float weight, bool expected)
    {
        var inv = new Inventory();
        var result = inv.AddItem(new Resource("X", weight, 1));
        Assert.Equal(expected, result.IsSuccess);
    }

    [Fact]
    public void AddItems_CumulativeWeightExceedsLimit_LastRejected()
    {
        var inv = new Inventory();
        inv.AddItem(new Resource("A", 10f, 1));
        inv.AddItem(new Resource("B", 10f, 1));
        inv.AddItem(new Resource("C", 5f, 1)); // = 25.0 — прийнято
        var result = inv.AddItem(new Resource("D", 0.1f, 1)); // = 25.1 — відхилено
        Assert.False(result.IsSuccess);
        Assert.Contains("вага", result.Error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void RemoveItem_ReducesWeight_AllowsNewItem()
    {
        var inv = new Inventory();
        var bigItem = new Resource("Велике", 24f, 1);
        inv.AddItem(bigItem);
        inv.RemoveItem(bigItem);
        var result = inv.AddItem(new Resource("Нове", 24f, 1));
        Assert.True(result.IsSuccess);
    }
}

// ── 4. Унікальність предметів (BR-03) ───────────────────────────
public class UniqueItemTests
{
    [Fact]
    public void AddSameItem_Twice_SecondFails()
    {
        var inv = new Inventory();
        var sword = new Weapon("Меч", 3f, 25, 1.5f);
        inv.AddItem(sword);
        var result = inv.AddItem(sword);
        Assert.False(result.IsSuccess);
        Assert.Contains("вже є", result.Error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void AddDifferentItemsSameName_BothAccepted()
    {
        // Різні об'єкти = різні екземпляри, попри однакову назву
        var inv = new Inventory();
        var sword1 = new Weapon("Меч", 2f, 20, 1f);
        var sword2 = new Weapon("Меч", 2f, 20, 1f);
        Assert.True(inv.AddItem(sword1).IsSuccess);
        Assert.True(inv.AddItem(sword2).IsSuccess);
    }

    [Fact]
    public void RemoveItem_ThenAddSameReference_Succeeds()
    {
        var inv = new Inventory();
        var sword = new Weapon("Меч", 3f, 25, 1.5f);
        inv.AddItem(sword);
        inv.RemoveItem(sword);
        var result = inv.AddItem(sword);
        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void RemoveItem_NotInInventory_ReturnsFail()
    {
        var inv = new Inventory();
        var sword = new Weapon("Меч", 3f, 25, 1.5f);
        var result = inv.RemoveItem(sword);
        Assert.False(result.IsSuccess);
        Assert.Contains("не знайдено", result.Error, StringComparison.OrdinalIgnoreCase);
    }
}

// ── 5. Strategy: RarityBonusStrategy ────────────────────────────
public class RarityBonusStrategyTests
{
    [Theory]
    [InlineData(Rarity.Common,    100, 100)]
    [InlineData(Rarity.Uncommon,  100, 110)]   // 100 * 1.1
    [InlineData(Rarity.Rare,      100, 125)]   // 100 * 1.25
    [InlineData(Rarity.Epic,      100, 150)]   // 100 * 1.5
    [InlineData(Rarity.Legendary, 100, 200)]   // 100 * 2.0
    public void MultiplicativeBonus_AllRarities(Rarity rarity, int base_, int expected)
    {
        var strategy = new MultiplicativeRarityBonus();
        Assert.Equal(expected, strategy.ApplyBonus(base_, rarity));
    }

    [Theory]
    [InlineData(Rarity.Common,    100, 5,  100)]  // 100 + 0*5
    [InlineData(Rarity.Uncommon,  100, 5,  105)]  // 100 + 1*5
    [InlineData(Rarity.Rare,      100, 5,  110)]  // 100 + 2*5
    [InlineData(Rarity.Epic,      100, 5,  115)]  // 100 + 3*5
    [InlineData(Rarity.Legendary, 100, 5,  120)]  // 100 + 4*5
    public void AdditiveBonus_AllRarities(Rarity rarity, int base_, int bonus, int expected)
    {
        var strategy = new AdditiveRarityBonus(bonus);
        Assert.Equal(expected, strategy.ApplyBonus(base_, rarity));
    }

    [Fact]
    public void Equipment_CanSwapStrategy_WithoutChangingEquipment()
    {
        var eq = new Equipment();
        var sword = new Weapon("Меч", 3f, 100, 1f, Rarity.Rare);
        eq.Equip(sword, EquipSlot.Weapon);

        eq.BonusStrategy = new MultiplicativeRarityBonus();
        var atk1 = eq.GetAttackBonus();

        eq.BonusStrategy = new AdditiveRarityBonus(0); // нульовий бонус
        var atk2 = eq.GetAttackBonus();

        // Множинний стратегія дає більше для Rare (×1.25 vs +0)
        Assert.True(atk1 >= atk2);
    }
}

// ── 6. Фільтри (Strategy Pattern) ───────────────────────────────
public class ItemFilterTests
{
    private static Inventory MakeInventory()
    {
        var inv = new Inventory();
        inv.AddItem(new Weapon   ("Меч",    3f,   25, 1.5f, Rarity.Rare));
        inv.AddItem(new Armor    ("Шолом",  2f,   15, EquipSlot.Head, Rarity.Common));
        inv.AddItem(new Consumable("Зілля", 0.3f, 30, 0, "ефект", Rarity.Uncommon));
        inv.AddItem(new Resource ("Камінь", 0.5f, 10));
        return inv;
    }

    [Fact]
    public void TypeFilter_ReturnsOnlyMatchingType()
    {
        var inv = MakeInventory();
        var filter = new TypeFilter(ItemType.Weapon);
        var results = inv.Items.ApplyFilter(filter).ToList();
        Assert.Single(results);
        Assert.All(results, i => Assert.Equal(ItemType.Weapon, i.Type));
    }

    [Fact]
    public void RarityFilter_MinRare_ExcludesCommon()
    {
        var inv = MakeInventory();
        var filter = new RarityFilter(Rarity.Rare);
        var results = inv.Items.ApplyFilter(filter).ToList();
        Assert.All(results, i => Assert.True(i.Rarity >= Rarity.Rare));
        Assert.DoesNotContain(results, i => i.Rarity == Rarity.Common);
    }

    [Fact]
    public void MaxWeightFilter_ExcludesHeavyItems()
    {
        var inv = MakeInventory();
        var filter = new MaxWeightFilter(1f);
        var results = inv.Items.ApplyFilter(filter).ToList();
        Assert.All(results, i => Assert.True(i.Weight <= 1f));
    }

    [Fact]
    public void NameFilter_CaseInsensitive_FindsMatch()
    {
        var inv = MakeInventory();
        var filter = new NameFilter("МЕЧ");
        var results = inv.Items.ApplyFilter(filter).ToList();
        Assert.Single(results);
        Assert.Equal("Меч", results[0].Name);
    }

    [Fact]
    public void CompositeFilter_AND_BothConditionsRequired()
    {
        var inv = MakeInventory();
        // Зброя І вага ≤ 3 кг
        var filter = new TypeFilter(ItemType.Weapon).And(new MaxWeightFilter(3f));
        var results = inv.Items.ApplyFilter(filter).ToList();
        Assert.Single(results);
        Assert.Equal("Меч", results[0].Name);
    }

    [Fact]
    public void CompositeFilter_NoMatch_ReturnsEmpty()
    {
        var inv = MakeInventory();
        var filter = new TypeFilter(ItemType.Weapon).And(new RarityFilter(Rarity.Legendary));
        var results = inv.Items.ApplyFilter(filter).ToList();
        Assert.Empty(results);
    }

    [Fact]
    public void Filter_EmptyInventory_ReturnsEmpty()
    {
        var inv = new Inventory();
        var results = inv.Items.ApplyFilter(new TypeFilter(ItemType.Weapon)).ToList();
        Assert.Empty(results);
    }
}

// ── 7. InventoryService з Mock-репозиторієм ──────────────────────
public class InventoryServiceMockTests
{
    [Fact]
    public void AddItem_Success_CallsSaveOnce()
    {
        var mockRepo = new Mock<IInventoryRepository>();
        var service = new InventoryService(mockRepo.Object);
        var hero = new Character("Герой", 100);
        var sword = new Weapon("Меч", 3f, 25, 1.5f);

        var result = service.AddItem(hero, sword);

        Assert.True(result.IsSuccess);
        mockRepo.Verify(r => r.Save(hero.Name, hero.Inventory), Times.Once);
    }

    [Fact]
    public void AddItem_Failure_DoesNotCallSave()
    {
        var mockRepo = new Mock<IInventoryRepository>();
        var service = new InventoryService(mockRepo.Object);
        var hero = new Character("Герой", 100);
        // Заповнюємо до ліміту
        hero.PickUp(new Resource("Важке", 25f, 1));
        var extra = new Resource("Зайве", 1f, 1);

        var result = service.AddItem(hero, extra);

        Assert.False(result.IsSuccess);
        mockRepo.Verify(r => r.Save(It.IsAny<string>(), It.IsAny<Inventory>()), Times.Never);
    }

    [Fact]
    public void RestoreState_RepositoryNotExists_ReturnsFail()
    {
        var mockRepo = new Mock<IInventoryRepository>();
        mockRepo.Setup(r => r.Exists("Герой")).Returns(false);
        var service = new InventoryService(mockRepo.Object);
        var hero = new Character("Герой", 100);

        var result = service.RestoreState(hero);

        Assert.False(result.IsSuccess);
        Assert.Contains("не знайдено", result.Error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void RestoreState_RepositoryThrows_ReturnsFail()
    {
        var mockRepo = new Mock<IInventoryRepository>();
        mockRepo.Setup(r => r.Exists("Герой")).Returns(true);
        mockRepo.Setup(r => r.Load("Герой"))
                .Throws(new InvalidOperationException("Пошкоджений файл"));
        var service = new InventoryService(mockRepo.Object);
        var hero = new Character("Герой", 100);

        var result = service.RestoreState(hero);

        Assert.False(result.IsSuccess);
        Assert.Contains("помилка", result.Error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void UseItem_ConsumableRemoved_AfterUse()
    {
        var mockRepo = new Mock<IInventoryRepository>();
        var service = new InventoryService(mockRepo.Object);
        var hero = new Character("Герой", 100);
        var potion = new Consumable("Зілля", 0.3f, 30, 0, "ефект");
        hero.PickUp(potion);
        hero.TakeDamage(50);

        service.UseItem(hero, potion);

        Assert.DoesNotContain(potion, hero.Inventory.Items);
    }
}

// ── 8. Result<T> — очікувані помилки ────────────────────────────
public class ResultTests
{
    [Fact]
    public void Result_Ok_IsSuccessTrue()
    {
        var r = Result<int>.Ok(42);
        Assert.True(r.IsSuccess);
        Assert.Equal(42, r.Value);
        Assert.Equal(string.Empty, r.Error);
    }

    [Fact]
    public void Result_Fail_IsSuccessFalse()
    {
        var r = Result<int>.Fail("Помилка");
        Assert.False(r.IsSuccess);
        Assert.Equal("Помилка", r.Error);
        Assert.Equal(default, r.Value);
    }

    [Fact]
    public void Result_ToString_ShowsCorrectFormat()
    {
        Assert.Contains("Ok", Result<string>.Ok("x").ToString());
        Assert.Contains("Fail", Result<string>.Fail("err").ToString());
    }
}

// ── 9. Крафтинг — сервіс ────────────────────────────────────────
public class CraftingServiceTests
{
    private static (CraftingService service, Character hero) Setup()
    {
        var service = new CraftingService();
        var hero = new Character("Коваль", 100);

        var recipe = new CraftingRecipe(
            Name: "Меч кузня",
            Ingredients: new Dictionary<string, int> { ["Залізо"] = 2, ["Дерево"] = 1 },
            Result: new Weapon("Залізний Меч", 4f, 40, 2f),
            RequiredLevel: 1
        );
        service.RegisterRecipe(recipe);

        hero.PickUp(new Resource("Залізо", 1f, 3));
        hero.PickUp(new Resource("Дерево", 0.5f, 2));
        return (service, hero);
    }

    [Fact]
    public void Craft_WithSufficientIngredients_ReturnsOk()
    {
        var (service, hero) = Setup();
        var result = service.Craft(hero, "Меч кузня");
        Assert.True(result.IsSuccess);
        Assert.Equal("Залізний Меч", result.Value!.Name);
    }

    [Fact]
    public void Craft_ConsumesIngredients()
    {
        var (service, hero) = Setup();
        service.Craft(hero, "Меч кузня");
        var iron = hero.Inventory.Items.OfType<Resource>()
                       .FirstOrDefault(r => r.Name == "Залізо");
        // Залишок 3-2=1
        Assert.NotNull(iron);
        Assert.Equal(1, iron!.Quantity);
    }

    [Fact]
    public void Craft_RecipeNotFound_ReturnsFail()
    {
        var (service, hero) = Setup();
        var result = service.Craft(hero, "Неіснуючий рецепт");
        Assert.False(result.IsSuccess);
        Assert.Contains("не знайдено", result.Error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Craft_InsufficientIngredients_ReturnsFail()
    {
        var service = new CraftingService();
        var hero = new Character("Коваль", 100);
        var recipe = new CraftingRecipe(
            "Щит",
            new Dictionary<string, int> { ["Залізо"] = 10 },
            new Armor("Щит", 5f, 30, EquipSlot.Body)
        );
        service.RegisterRecipe(recipe);
        hero.PickUp(new Resource("Залізо", 1f, 1)); // тільки 1, потрібно 10

        var result = service.Craft(hero, "Щит");
        Assert.False(result.IsSuccess);
        Assert.Contains("інгредієнт", result.Error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Craft_LevelTooLow_ReturnsFail()
    {
        var service = new CraftingService();
        var hero = new Character("Новачок", 100, level: 1);
        var recipe = new CraftingRecipe(
            "Легендарний Меч",
            new Dictionary<string, int> { ["Залізо"] = 1 },
            new Weapon("Легенда", 5f, 100, 5f, Rarity.Legendary),
            RequiredLevel: 10
        );
        service.RegisterRecipe(recipe);
        hero.PickUp(new Resource("Залізо", 1f, 5));

        var result = service.Craft(hero, "Легендарний Меч");
        Assert.False(result.IsSuccess);
        Assert.Contains("рівень", result.Error, StringComparison.OrdinalIgnoreCase);
    }
}

// ── 10. Порожні колекції та відсутні об'єкти ────────────────────
public class EmptyCollectionEdgeCaseTests
{
    [Fact]
    public void GetStats_EmptyInventory_ReturnsZeroStats()
    {
        var stats = new Inventory().GetStats();
        Assert.Equal(0, stats.TotalItems);
        Assert.Equal(0f, stats.TotalWeight);
        Assert.Null(stats.HeaviestItem);
        Assert.Null(stats.RarestItem);
    }

    [Fact]
    public void GetByType_EmptyInventory_ReturnsEmpty()
    {
        Assert.Empty(new Inventory().GetByType(ItemType.Weapon));
    }

    [Fact]
    public void Equipment_NoItemsEquipped_BonusesAreZero()
    {
        var eq = new Equipment();
        Assert.Equal(0, eq.GetAttackBonus());
        Assert.Equal(0, eq.GetDefenseBonus());
    }

    [Fact]
    public void Equipment_Unequip_EmptySlot_ReturnsNull()
    {
        var eq = new Equipment();
        Assert.Null(eq.Unequip(EquipSlot.Weapon));
    }

    [Fact]
    public void Character_UseItem_NotInInventory_ReturnsFail()
    {
        var hero = new Character("Герой", 100);
        var potion = new Consumable("Зілля", 0.3f, 30, 0, "ефект");
        // не додаємо в інвентар
        var result = hero.UseItem(potion);
        Assert.False(result.IsSuccess);
    }

    [Fact]
    public void CraftingService_NoRecipes_RegisteredIsEmpty()
    {
        var service = new CraftingService();
        Assert.Empty(service.Recipes);
    }
}
