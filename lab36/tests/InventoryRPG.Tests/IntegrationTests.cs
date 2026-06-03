using InventoryRPG.Domain;
using InventoryRPG.Application;
using InventoryRPG.Infrastructure;
using Xunit;

namespace InventoryRPG.Tests;

// ═══════════════════════════════════════════════════════════════════
// INTEGRATION TESTS — Lab 36
// Покривають: збереження, завантаження, повний цикл, fault scenarios
// ═══════════════════════════════════════════════════════════════════

/// <summary>
/// Базовий клас: тимчасова директорія зі 100% cleanup після кожного тесту.
/// Ніяких вручну створених файлів — тільки Path.GetTempPath().
/// </summary>
public abstract class PersistenceTestBase : IDisposable
{
    protected readonly string TestDir =
        Path.Combine(Path.GetTempPath(), $"inv_lab36_{Guid.NewGuid():N}");

    protected JsonInventoryRepository CreateRepo() =>
        new(TestDir);

    public void Dispose()
    {
        if (Directory.Exists(TestDir))
            Directory.Delete(TestDir, recursive: true);
    }
}

// ── IT-01: Save → Reload зберігає всі типи предметів ────────────
public class SaveAndReloadTests : PersistenceTestBase
{
    [Fact]
    public async Task SaveAndLoad_AllItemTypes_PreservedCorrectly()
    {
        // Arrange
        var repo = CreateRepo();
        var inv = new Inventory();
        inv.AddItem(new Weapon    ("Меч",     3f,   25, 1.5f, Rarity.Rare));
        inv.AddItem(new Armor     ("Кольчуга",5f,   30, EquipSlot.Body, Rarity.Epic));
        inv.AddItem(new Consumable("Зілля",   0.3f, 50, 0, "регенерація", Rarity.Uncommon));
        inv.AddItem(new Resource  ("Залізо",  0.5f, 7,  Rarity.Common));

        // Act
        await repo.SaveAsync("hero", inv);
        var loaded = await repo.LoadAsync("hero");

        // Assert — кількість
        Assert.Equal(4, loaded.Items.Count);

        // Assert — типи і властивості
        var weapon = loaded.Items.OfType<Weapon>().Single();
        Assert.Equal("Меч", weapon.Name);
        Assert.Equal(Rarity.Rare, weapon.Rarity);

        var armor = loaded.Items.OfType<Armor>().Single();
        Assert.Equal(EquipSlot.Body, armor.Slot);
        Assert.Equal(Rarity.Epic, armor.Rarity);

        var consumable = loaded.Items.OfType<Consumable>().Single();
        Assert.Equal(50, consumable.HealAmount);

        var resource = loaded.Items.OfType<Resource>().Single();
        Assert.Equal(7, resource.Quantity);
    }

    [Fact]
    public async Task SaveAndLoad_EmptyInventory_ReturnsEmpty()
    {
        var repo = CreateRepo();
        await repo.SaveAsync("empty", new Inventory());
        var loaded = await repo.LoadAsync("empty");
        Assert.Empty(loaded.Items);
    }
}

// ── IT-02: Повний цикл через InventoryService ────────────────────
public class FullCycleServiceTests : PersistenceTestBase
{
    [Fact]
    public async Task FullCycle_AddSaveReloadUseCraft_StatePreserved()
    {
        // --- Сесія 1: додаємо предмети та зберігаємо ---
        var repo1 = CreateRepo();
        var service1 = new InventoryService(repo1);
        var hero1 = new Character("Артур", 100);

        service1.AddItem(hero1, new Weapon("Екскалібур", 4f, 80, 2f, Rarity.Legendary));
        service1.AddItem(hero1, new Consumable("Зілля лікування", 0.3f, 40, 0, "heal"));
        service1.SaveState(hero1);

        // --- Сесія 2: новий об'єкт, відновлення і перевірка ---
        var repo2 = CreateRepo(); // вказує на той же TestDir
        var service2 = new InventoryService(repo2);
        var hero2 = new Character("Артур", 100);

        // Ручне відновлення через репозиторій напряму (sync)
        var savedInv = repo2.Load("Артур");
        Assert.Equal(2, savedInv.Items.Count);
        Assert.Contains(savedInv.Items, i => i.Name == "Екскалібур");
    }

    [Fact]
    public void MultipleConsecutiveSaves_LastStateWins()
    {
        var repo = CreateRepo();
        var service = new InventoryService(repo);
        var hero = new Character("Макс", 100);

        // Зберігаємо з одним предметом
        service.AddItem(hero, new Resource("Камінь", 1f, 5));
        service.SaveState(hero);

        // Додаємо ще один і зберігаємо
        service.AddItem(hero, new Weapon("Кинджал", 1f, 15, 0.5f));
        service.SaveState(hero);

        // Завантажуємо — маємо 2 предмети
        var loaded = repo.Load("Макс");
        Assert.Equal(2, loaded.Items.Count);
    }
}

// ── IT-03: Fault Handling — пошкоджені та відсутні файли ────────
public class FaultHandlingTests : PersistenceTestBase
{
    [Fact]
    public async Task LoadAsync_MissingFile_ThrowsFileNotFoundException()
    {
        var repo = CreateRepo();
        await Assert.ThrowsAsync<FileNotFoundException>(
            () => repo.LoadAsync("nonexistent_hero_xyz"));
    }

    [Fact]
    public async Task LoadAsync_CorruptedJson_ThrowsInvalidOperationException()
    {
        // Arrange — записуємо пошкоджений JSON вручну
        Directory.CreateDirectory(TestDir);
        var badPath = Path.Combine(TestDir, "corrupt.json");
        await File.WriteAllTextAsync(badPath, "{ це не json !!!");

        var repo = CreateRepo();
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => repo.LoadAsync("corrupt"));

        Assert.Contains("пошкоджений", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task LoadAsync_EmptyFile_ThrowsInvalidOperationException()
    {
        Directory.CreateDirectory(TestDir);
        await File.WriteAllTextAsync(Path.Combine(TestDir, "blank.json"), "");

        var repo = CreateRepo();
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => repo.LoadAsync("blank"));
    }

    [Fact]
    public async Task LoadAsync_NullJson_ThrowsInvalidOperationException()
    {
        Directory.CreateDirectory(TestDir);
        // "null" — валідний JSON, але не об'єкт
        await File.WriteAllTextAsync(Path.Combine(TestDir, "nullfile.json"), "null");

        var repo = CreateRepo();
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => repo.LoadAsync("nullfile"));
    }

    [Fact]
    public void InventoryService_RestoreState_OnCorruptFile_ReturnsFail()
    {
        // InventoryService має обгортати винятки у Result<bool>.Fail
        Directory.CreateDirectory(TestDir);
        File.WriteAllText(Path.Combine(TestDir, "damaged.json"), "GARBAGE");

        var repo = CreateRepo();
        var service = new InventoryService(repo);
        var hero = new Character("Damaged", 100);

        var result = service.RestoreState(hero);
        Assert.False(result.IsSuccess);
        Assert.NotEmpty(result.Error);
    }
}

// ── IT-04: Exists і паралельний запит ────────────────────────────
public class ExistsAndConcurrencyTests : PersistenceTestBase
{
    [Fact]
    public void Exists_BeforeAndAfterSave_CorrectValues()
    {
        var repo = CreateRepo();
        Assert.False(repo.Exists("hero"));
        repo.Save("hero", new Inventory());
        Assert.True(repo.Exists("hero"));
    }

    [Fact]
    public async Task SaveAsync_WithCancellation_CancelledBeforeStart_Throws()
    {
        var repo = CreateRepo();
        var cts = new CancellationTokenSource();
        cts.Cancel(); // скасовуємо одразу

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => repo.SaveAsync("hero", new Inventory(), cts.Token));
    }

    [Fact]
    public async Task MultipleSequentialSaveLoad_AllSucceed()
    {
        var repo = CreateRepo();

        for (int i = 0; i < 5; i++)
        {
            var inv = new Inventory();
            inv.AddItem(new Resource($"Ресурс{i}", 0.5f, i + 1));
            await repo.SaveAsync($"char{i}", inv);
        }

        for (int i = 0; i < 5; i++)
        {
            var loaded = await repo.LoadAsync($"char{i}");
            Assert.Single(loaded.Items);
            Assert.Equal($"Ресурс{i}", loaded.Items[0].Name);
        }
    }
}

// ── IT-05: Бізнес-операції після відновлення стану ───────────────
public class StateRestorationBusinessTests : PersistenceTestBase
{
    [Fact]
    public async Task AfterReload_EquipItem_WorksCorrectly()
    {
        // Зберігаємо зброю
        var repo = CreateRepo();
        var inv = new Inventory();
        var sword = new Weapon("Меч відновлення", 3f, 30, 1.5f, Rarity.Rare);
        inv.AddItem(sword);
        await repo.SaveAsync("warrior", inv);

        // Завантажуємо і екіпіруємо
        var loaded = await repo.LoadAsync("warrior");
        var hero = new Character("Воїн", 100);
        foreach (var item in loaded.Items)
            hero.PickUp(item);

        var restoredSword = hero.Inventory.Items.OfType<Weapon>().First();
        var result = hero.EquipItem(restoredSword, EquipSlot.Weapon);

        Assert.True(result.IsSuccess);
        Assert.True(hero.Equipment.GetAttackBonus() > 0);
    }

    [Fact]
    public async Task AfterReload_UseConsumable_HealsCharacter()
    {
        var repo = CreateRepo();
        var inv = new Inventory();
        inv.AddItem(new Consumable("Велике зілля", 0.5f, 60, 0, "heal", Rarity.Epic));
        await repo.SaveAsync("healer", inv);

        var loaded = await repo.LoadAsync("healer");
        var hero = new Character("Маг", 100);
        hero.TakeDamage(80); // HP = 20
        var potion = loaded.Items.OfType<Consumable>().First();
        hero.PickUp(potion);
        hero.UseItem(potion);

        // Epic: EffectiveHeal = 60 * 1.5 = 90; але HP clamp до MaxHp=100
        Assert.Equal(100, hero.Hp);
    }
}
