namespace CandyFarm.Models;

public enum Season
{
    Blossom,  // Цветение
    Heat,     // Жара
    Decay,    // Увядание
    Frost     // Холод
}

/// <summary>Класс растения: у каждого класса своя особенность, сила которой задаётся числом x у растения.</summary>
public enum PlantClass
{
    Fruit,      // Фруктовые: -x к росту, если оба соседа тоже фруктовые
    Tree,       // Деревья: исчезают после x-го сбора
    Flower,     // Цветы: +x к порче соседних фруктовых и овощных
    Vegetable,  // Овощные: x% шанс получить +1 растение при сборе
    Cereal      // Злаки: x% шанс не потратить семена при посадке
}

public enum PincodeCompare
{
    Always,
    LessOrEqual,
    GreaterOrEqual
}

public enum WeedEffectType
{
    SpeedSpoilSelf,       // ускоряет порчу этого растения
    SpeedSpoilAll,        // ускоряет порчу всех растений на грядках
    ReducePrice,          // уменьшает цену растения
    ExtendGrowth,         // продлевает срок роста
    BlockHarvest,         // блокирует сбор
    Destroy,              // уничтожает растение полностью
    SpoilOnMature,        // растение сразу портится, когда вырастает
    Spread,               // шанс распространиться на соседнюю грядку в конце дня
    AppearsOnRandomBeds   // дополнительно появляется на нескольких случайных грядках, даже пустых
}

public enum FestivalType
{
    None,
    Balloons,       // Воздушные шары (Цветение)
    Solstice,       // Солнцестояние (Жара)
    FoodBattle,     // Пищевое побоище (Увядание)
    YearBirth       // Рождение года (Холод)
}
