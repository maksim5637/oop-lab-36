using InventoryRPG.Domain;

namespace InventoryRPG.Tests;

// ═══════════════════════════════════════════════════════════════════
// TEST FIXTURES & BUILDERS — Lab 36
// Централізоване створення тестових даних (уникаємо дублювання)
// ═══════════════════════════════════════════════════════════════════

/// <summary>
/// Builder для Character — дозволяє будувати персонажів у тестах через fluent API.
/// </summary>
public sealed class CharacterBuilder
{
    private string _name    = "TestHero";
    private int    _maxHp   = 100;
    private int    _level   = 1;
    private readonly List<Item> _items = new();

    public CharacterBuilder WithName(string name)      { _name  = name;  return this; }
    public CharacterBuilder WithMaxHp(int hp)          { _maxHp = hp;    return this; }
    public CharacterBuilder WithLevel(int lvl)         { _level = lvl;   return this; }
    public CharacterBuilder WithItem(Item item)        { _items.Add(item); return this; }

    public Character Build()
    {
        var character = new Character(_name, _maxHp, _level);
        foreach (var item in _items)
            character.PickUp(item);
        return character;
    }

    // --- Фабричні методи для типових героїв ---

    /// <summary>Герой-воїн з базовим спорядженням.</summary>
    public static Character Warrior() => new CharacterBuilder()
        .WithName("Воїн")
        .WithMaxHp(150)
        .WithItem(new Weapon("Меч воїна", 3f, 30, 1.5f, Rarity.Uncommon))
        .WithItem(new Armor ("Кольчуга",  5f, 25, EquipSlot.Body, Rarity.Common))
        .Build();

    /// <summary>Маг з зіллями та посохом.</summary>
    public static Character Mage() => new CharacterBuilder()
        .WithName("Маг")
        .WithMaxHp(80)
        .WithItem(new Weapon    ("Посох",      1.5f, 15, 5f, Rarity.Rare))
        .WithItem(new Consumable("Мана-зілля", 0.2f, 50,  0, "відновлення мани"))
        .WithItem(new Consumable("HP-зілля",   0.2f, 40,  0, "зцілення"))
        .Build();

    /// <summary>Персонаж з порожнім інвентарем для негативних тестів.</summary>
    public static Character Empty() => new CharacterBuilder()
        .WithName("Порожній")
        .Build();
}

/// <summary>
/// Фабрика тестових предметів — готові об'єкти з відомими параметрами.
/// </summary>
public static class TestItems
{
    // Зброя
    public static Weapon CommonSword()     => new("Звичайний меч",    3f,  20, 1.5f, Rarity.Common);
    public static Weapon LegendarySword()  => new("Легендарний меч",  4f,  50, 2.0f, Rarity.Legendary);
    public static Weapon LightDagger()     => new("Кинджал",          1f,  10, 0.5f, Rarity.Common);

    // Броня
    public static Armor  BodyArmor()       => new("Нагрудник",        6f,  30, EquipSlot.Body,   Rarity.Rare);
    public static Armor  Helmet()          => new("Шолом",            3f,  15, EquipSlot.Head,   Rarity.Common);
    public static Armor  LegGuards()       => new("Поножі",           4f,  20, EquipSlot.Legs,   Rarity.Uncommon);

    // Зілля
    public static Consumable SmallPotion() => new("Мале зілля",       0.2f, 20, 0, "heal",       Rarity.Common);
    public static Consumable LargePotion() => new("Велике зілля",     0.4f, 60, 0, "heal",       Rarity.Epic);

    // Ресурси
    public static Resource Iron(int qty = 5)   => new("Залізо",  0.5f, qty, Rarity.Common);
    public static Resource Wood(int qty = 5)   => new("Дерево",  0.3f, qty, Rarity.Common);
    public static Resource Stone(int qty = 10) => new("Камінь",  0.4f, qty, Rarity.Common);

    /// <summary>Набір предметів що займає рівно 25.0 кг (максимум ваги).</summary>
    public static IReadOnlyList<Item> MaxWeightSet() =>
        new List<Item>
        {
            new Resource("Важке А", 10f, 1),
            new Resource("Важке Б", 10f, 1),
            new Resource("Важке В",  5f, 1),
        };
}

/// <summary>
/// Фікстура інвентарю — типові набори для тестів.
/// </summary>
public static class InventoryFixtures
{
    /// <summary>Інвентар з одним предметом кожного типу.</summary>
    public static Inventory AllTypes()
    {
        var inv = new Inventory();
        inv.AddItem(TestItems.CommonSword());
        inv.AddItem(TestItems.BodyArmor());
        inv.AddItem(TestItems.SmallPotion());
        inv.AddItem(TestItems.Iron());
        return inv;
    }

    /// <summary>Інвентар наповнений до 90% ваги.</summary>
    public static Inventory NearlyFull()
    {
        var inv = new Inventory();
        inv.AddItem(new Resource("Заповнювач", 22f, 1));
        return inv;
    }

    /// <summary>Інвентар з предметами різної рідкісності.</summary>
    public static Inventory AllRarities()
    {
        var inv = new Inventory();
        foreach (Rarity r in Enum.GetValues<Rarity>())
            inv.AddItem(new Resource($"Ресурс_{r}", 0.5f, 1, r));
        return inv;
    }
}
