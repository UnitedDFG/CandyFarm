using System.Collections.Generic;
using System.Linq;

namespace CandyFarm.Models;

/// <summary>
/// Все "сырые" данные игры в одном месте, чтобы их было легко проверять/править,
/// не трогая логику. Разделены на базовые растения, фестивальные растения, сорняки,
/// улучшения и рецепты алхимии.
/// </summary>
public static class GameData
{
    public const int DaysPerSeason = 20;
    public const double FestivalChance = 0.20;

    /// <summary>Сколько нужно заработать, чтобы закрыть фастфудный завод (победа).</summary>
    public const decimal WinGoal = 100000;

    public static readonly List<PlantDefinition> BasePlants = new()
    {
        // ---------- Начальные ----------
        new() { Name="Карамельная вишня", GrowthDays=2, SpoilDays=2, BasePrice=1, SeedPrice=2, UnlockPrice=0, PincodeDigits=3, Seasons=new(){Season.Blossom}, Class=PlantClass.Fruit, ClassValue=1 },
        new() { Name="Вафельный редис", GrowthDays=3, SpoilDays=1, BasePrice=2, SeedPrice=5, UnlockPrice=12, PincodeDigits=3, Seasons=new(){Season.Blossom}, Class=PlantClass.Vegetable, ClassValue=1 },
        new() { Name="Попкорновый початок", GrowthDays=5, SpoilDays=4, BasePrice=4, SeedPrice=9, UnlockPrice=21, PincodeDigits=4, Seasons=new(){Season.Blossom, Season.Decay}, Class=PlantClass.Cereal, ClassValue=10 },
        new() { Name="Сахарный одуванчик", GrowthDays=1, SpoilDays=1, BasePrice=2, SeedPrice=3, UnlockPrice=24, PincodeDigits=4, Seasons=new(){Season.Blossom}, Class=PlantClass.Flower, ClassValue=1 },
        new() { Name="Панакапуста", GrowthDays=8, SpoilDays=3, BasePrice=8, SeedPrice=12, UnlockPrice=35, PincodeDigits=5, Seasons=new(){Season.Blossom}, Class=PlantClass.Vegetable, ClassValue=1 },

        new() { Name="Вафельно-сгущённая морковь", GrowthDays=3, SpoilDays=2, BasePrice=2, SeedPrice=4, UnlockPrice=10, PincodeDigits=3, Seasons=new(){Season.Heat}, Class=PlantClass.Vegetable, ClassValue=3 },
        new() { Name="Обычная Клубника", GrowthDays=5, SpoilDays=1, BasePrice=7, SeedPrice=15, UnlockPrice=40, PincodeDigits=5, Seasons=new(){Season.Heat}, Class=PlantClass.Fruit, ClassValue=2 },
        new() { Name="Ирисочный томат", GrowthDays=4, SpoilDays=2, BasePrice=3, SeedPrice=10, UnlockPrice=25, PincodeDigits=4, Seasons=new(){Season.Heat}, Class=PlantClass.Vegetable, ClassValue=10, RotBecomesAlchemyItem=true, RotItemName="Гнилой ирисочный томат" },
        new() { Name="Сахарно-ватный рогоз", GrowthDays=4, SpoilDays=8, BasePrice=3, SeedPrice=12, UnlockPrice=34, PincodeDigits=6, Seasons=new(){Season.Heat}, Class=PlantClass.Cereal, ClassValue=25, PriceBonusPerSpoilDays=1 },
        new() { Name="Злаки Nesquick", GrowthDays=10, SpoilDays=4, BasePrice=12, SeedPrice=25, UnlockPrice=65, PincodeDigits=6, Seasons=new(){Season.Heat}, Class=PlantClass.Cereal, ClassValue=8 },

        new() { Name="Пироженная свекла", GrowthDays=3, SpoilDays=3, BasePrice=3, SeedPrice=8, UnlockPrice=15, PincodeDigits=4, Seasons=new(){Season.Decay}, Class=PlantClass.Vegetable, ClassValue=4 },
        new() { Name="Сиропная яблоня", GrowthDays=10, SpoilDays=5, BasePrice=3, SeedPrice=20, UnlockPrice=45, PincodeDigits=8, Seasons=new(){Season.Decay}, Class=PlantClass.Tree, ClassValue=3, ProducedName="Сиропное яблоко" },
        new() { Name="Дерево мармеладных глаз", GrowthDays=8, SpoilDays=3, BasePrice=6, SeedPrice=35, UnlockPrice=70, PincodeDigits=10, Seasons=new(){Season.Decay}, Class=PlantClass.Tree, ClassValue=2, ProducedName="Мармеладный глаз" },
        new() { Name="Большая пирожная тыква", GrowthDays=5, SpoilDays=5, BasePrice=10, SeedPrice=30, UnlockPrice=63, PincodeDigits=6, Seasons=new(){Season.Decay}, Class=PlantClass.Vegetable, ClassValue=5 },
        new() { Name="Эклюрец", GrowthDays=7, SpoilDays=3, BasePrice=14, SeedPrice=40, UnlockPrice=96, PincodeDigits=10, Seasons=new(){Season.Decay}, Class=PlantClass.Vegetable, ClassValue=10 },
        new() { Name="Мастичная лилия", GrowthDays=4, SpoilDays=1, BasePrice=5, SeedPrice=12, UnlockPrice=25, PincodeDigits=4, Seasons=new(){Season.Decay}, Class=PlantClass.Flower, ClassValue=3 },

        new() { Name="Картофельное моти", GrowthDays=6, SpoilDays=2, BasePrice=4, SeedPrice=10, UnlockPrice=22, PincodeDigits=4, Seasons=new(){Season.Frost}, Class=PlantClass.Vegetable, ClassValue=15 },
        new() { Name="Ледяно-фруктовое дерево", GrowthDays=10, SpoilDays=4, BasePrice=8, SeedPrice=45, UnlockPrice=105, PincodeDigits=11, Seasons=new(){Season.Frost}, Class=PlantClass.Tree, ClassValue=2, ProducedName="Ледофрукт" },
        new() { Name="Леденцовая астра", GrowthDays=2, SpoilDays=2, BasePrice=5, SeedPrice=12, UnlockPrice=40, PincodeDigits=5, Seasons=new(){Season.Frost}, Class=PlantClass.Flower, ClassValue=2 },
        new() { Name="Обычный сливочный рожок", GrowthDays=5, SpoilDays=4, BasePrice=10, SeedPrice=30, UnlockPrice=64, PincodeDigits=6, Seasons=new(){Season.Frost}, Class=PlantClass.Vegetable, ClassValue=4 },
        new() { Name="Желейный томат", GrowthDays=6, SpoilDays=3, BasePrice=13, SeedPrice=34, UnlockPrice=80, PincodeDigits=9, Seasons=new(){Season.Frost}, Class=PlantClass.Vegetable, ClassValue=10, RotBecomesAlchemyItem=true, RotItemName="Гнилой желейный томат" },

        // ---------- Открываются только после улучшения "Продвинутый набор семян" ----------
        new() { Name="Шипучная смородина", GrowthDays=8, SpoilDays=3, BasePrice=19, SeedPrice=45, UnlockPrice=95, PincodeDigits=11, Seasons=new(){Season.Blossom}, Class=PlantClass.Fruit, ClassValue=4, RequiresAdvancedSeeds=true },
        new() { Name="Грушублик", GrowthDays=11, SpoilDays=4, BasePrice=26, SeedPrice=80, UnlockPrice=150, PincodeDigits=13, Seasons=new(){Season.Blossom}, Class=PlantClass.Fruit, ClassValue=5, RequiresAdvancedSeeds=true },
        new() { Name="Пирожный перец", GrowthDays=6, SpoilDays=6, BasePrice=14, SeedPrice=45, UnlockPrice=95, PincodeDigits=11, Seasons=new(){Season.Heat}, Class=PlantClass.Vegetable, ClassValue=20, RequiresAdvancedSeeds=true },
        new() { Name="Шоко Рис", GrowthDays=10, SpoilDays=6, BasePrice=21, SeedPrice=54, UnlockPrice=105, PincodeDigits=12, Seasons=new(){Season.Heat}, Class=PlantClass.Cereal, ClassValue=10, RequiresAdvancedSeeds=true },
        new() { Name="Маршмелловое дерево", GrowthDays=11, SpoilDays=4, BasePrice=22, SeedPrice=110, UnlockPrice=240, PincodeDigits=14, Seasons=new(){Season.Decay}, Class=PlantClass.Tree, ClassValue=3, ProducedName="Маршмеллоу", RequiresAdvancedSeeds=true },
        // Пинкод для следующих трёх в ТЗ не указан — значения ниже подобраны по аналогии с ценой, поправьте при необходимости.
        new() { Name="Какао-кокос", GrowthDays=6, SpoilDays=2, BasePrice=29, SeedPrice=73, UnlockPrice=170, PincodeDigits=12, Seasons=new(){Season.Decay}, Class=PlantClass.Fruit, ClassValue=3, RequiresAdvancedSeeds=true },
        new() { Name="Банан замороженного йогурта", GrowthDays=8, SpoilDays=2, BasePrice=33, SeedPrice=84, UnlockPrice=198, PincodeDigits=13, Seasons=new(){Season.Frost}, Class=PlantClass.Fruit, ClassValue=3, RequiresAdvancedSeeds=true },
        new() { Name="Горячий мафиновый баклажан", GrowthDays=10, SpoilDays=5, BasePrice=38, SeedPrice=95, UnlockPrice=246, PincodeDigits=14, Seasons=new(){Season.Frost}, Class=PlantClass.Vegetable, ClassValue=6, RequiresAdvancedSeeds=true },
    };

    public static readonly List<PlantDefinition> FestivalPlants = new()
    {
        new() { Name="Большой пузырь жвачки", GrowthDays=3, SpoilDays=2, BasePrice=10, SeedPrice=25, PincodeDigits=8, Seasons=new(){Season.Blossom}, Class=PlantClass.Flower, ClassValue=1, IsFestivalExclusive=true, FestivalSource=FestivalType.Balloons },
        new() { Name="Бутон сахарного песка", GrowthDays=7, SpoilDays=11, BasePrice=22, SeedPrice=90, PincodeDigits=13, Seasons=new(){Season.Blossom}, Class=PlantClass.Flower, ClassValue=5, IsFestivalExclusive=true, FestivalSource=FestivalType.Balloons },

        new() { Name="Казиначный Подсолнух", GrowthDays=6, SpoilDays=5, BasePrice=15, SeedPrice=37, PincodeDigits=6, Seasons=new(){Season.Heat}, Class=PlantClass.Flower, ClassValue=2, IsFestivalExclusive=true, FestivalSource=FestivalType.Solstice },
        new() { Name="Макарунанас", GrowthDays=7, SpoilDays=3, BasePrice=29, SeedPrice=90, PincodeDigits=15, Seasons=new(){Season.Heat}, Class=PlantClass.Fruit, ClassValue=3, IsFestivalExclusive=true, FestivalSource=FestivalType.Solstice },

        new() { Name="Тортатиссон", GrowthDays=12, SpoilDays=7, BasePrice=54, SeedPrice=136, PincodeDigits=16, Seasons=new(){Season.Decay}, Class=PlantClass.Vegetable, ClassValue=8, IsFestivalExclusive=true, FestivalSource=FestivalType.FoodBattle },
        // В ТЗ сезон Медового Физалиса указан как "Жара", но продаётся он во время Пищевого побоища (Увядание) — вероятно, опечатка.
        new() { Name="Медовый Физалис", GrowthDays=3, SpoilDays=3, BasePrice=22, SeedPrice=55, PincodeDigits=15, Seasons=new(){Season.Decay}, Class=PlantClass.Fruit, ClassValue=1, IsFestivalExclusive=true, FestivalSource=FestivalType.FoodBattle },

        new() { Name="Дерево охлаждённый мандаринов", GrowthDays=15, SpoilDays=10, BasePrice=30, SeedPrice=200, PincodeDigits=20, Seasons=new(){Season.Frost}, Class=PlantClass.Tree, ClassValue=4, ProducedName="Охлаждённый мандарин", IsFestivalExclusive=true, FestivalSource=FestivalType.YearBirth },
        new() { Name="Кабачок Чизкейковый", GrowthDays=7, SpoilDays=5, BasePrice=29, SeedPrice=73, PincodeDigits=10, Seasons=new(){Season.Frost}, Class=PlantClass.Vegetable, ClassValue=5, IsFestivalExclusive=true, FestivalSource=FestivalType.YearBirth },
    };

    public static readonly List<WeedDefinition> Weeds = new()
    {
        new() { Name="Вьюн", Effects=new(){WeedEffectType.SpeedSpoilSelf, WeedEffectType.BlockHarvest}, Season=Season.Blossom, ChancePercent=5, HandClearDays=2, Magnitude=2 },
        new() { Name="Пыльник", Effects=new(){WeedEffectType.SpeedSpoilAll, WeedEffectType.BlockHarvest}, Season=Season.Blossom, ChancePercent=5, HandClearDays=2, Magnitude=1 },
        new() { Name="Колюч", Effects=new(){WeedEffectType.ReducePrice}, Season=Season.Heat, ChancePercent=10, HandClearDays=3, Magnitude=2 },
        new() { Name="Драконья крапива", Effects=new(){WeedEffectType.ExtendGrowth}, Season=Season.Heat, ChancePercent=5, HandClearDays=3, Magnitude=5 },
        new() { Name="Призрачная цепь", Effects=new(){WeedEffectType.BlockHarvest}, Season=Season.Decay, ChancePercent=5, HandClearDays=5 },
        new() { Name="Поглотитель", Effects=new(){WeedEffectType.Destroy}, Season=Season.Decay, ChancePercent=4, HandClearDays=1, InstrumentalName="Поглотителем" },
        new() { Name="Оледенитель", Effects=new(){WeedEffectType.BlockHarvest}, Season=Season.Frost, ChancePercent=7, HandClearDays=5 },
        new() { Name="Морозный истязатель", Effects=new(){WeedEffectType.SpeedSpoilSelf, WeedEffectType.ReducePrice}, Season=Season.Frost, ChancePercent=15, HandClearDays=2, Magnitude=1 },

        // Начинают появляться после начала 3 года
        new() { Name="Овиватель", Effects=new(){WeedEffectType.BlockHarvest, WeedEffectType.AppearsOnRandomBeds}, Season=Season.Blossom, ChancePercent=5, HandClearDays=3, MinYear=3, ExtraBeds=2 },
        new() { Name="Пылающая травка", Effects=new(){WeedEffectType.ReducePrice, WeedEffectType.Spread}, Season=Season.Heat, ChancePercent=3, HandClearDays=4, MinYear=3, Magnitude=6, SpreadChancePercent=8 },
        new() { Name="Вытягиватель влаги", Effects=new(){WeedEffectType.SpoilOnMature}, Season=Season.Decay, ChancePercent=10, HandClearDays=4, MinYear=3 },
        new() { Name="Утепляющий мох", Effects=new(){WeedEffectType.ExtendGrowth}, Season=Season.Frost, ChancePercent=5, HandClearDays=2, MinYear=3, Magnitude=7 },
    };

    /// <summary>Сколько дней действует каждая отрава. Теперь все виды отравы защищают от ЛЮБОГО сорняка —
    /// разница только в сроке действия (и, соответственно, в цене/ингредиентах рецепта).</summary>
    public static readonly Dictionary<string, int> PoisonDuration = new()
    {
        ["Базовая отрава"] = 5,
        ["Продвинутая отрава"] = 15,
        ["Лучшая отрава"] = 25,
    };

    // Улучшения покупаются строго по порядку (индекс = порядок открытия).
    public static readonly List<UpgradeDefinition> Upgrades = new()
    {
        new() { Description="+1 грядка", Cost=10, Effect=UpgradeEffect.AddBed },
        new() { Description="У всех растений есть шанс 50% получить +1 к цене после выращивания", Cost=15, Effect=UpgradeEffect.PriceChanceBonus, DoubleParam=0.50, IntParam=1 },
        new() { Description="Алхимическая лавка", Cost=30, Effect=UpgradeEffect.UnlockAlchemyShop },
        new() { Description="+1 грядка", Cost=35, Effect=UpgradeEffect.AddBed },
        new() { Description="Уменьшить пинкод всех растений на 1, если их пинкод равен 5 или меньше", Cost=45, Effect=UpgradeEffect.ChangePincode, Delta=-1, Compare=PincodeCompare.LessOrEqual, Threshold=5 },
        new() { Description="+1 объявление на доске объявлений", Cost=60, Effect=UpgradeEffect.AddMarketOrderSlot },
        new() { Description="+3 места на складе", Cost=70, Effect=UpgradeEffect.AddStorageSlots, IntParam=3 },
        new() { Description="+1 грядка", Cost=80, Effect=UpgradeEffect.AddBed },
        new() { Description="Уменьшить пинкод всех растений на 1", Cost=100, Effect=UpgradeEffect.ChangePincode, Delta=-1 },
        new() { Description="Магазинчик Фестиваля", Cost=125, Effect=UpgradeEffect.UnlockFestivalShop },
        new() { Description="У всех растений есть шанс 35% получить +3 к цене после выращивания", Cost=150, Effect=UpgradeEffect.PriceChanceBonus, DoubleParam=0.35, IntParam=3 },
        new() { Description="+3 места на складе", Cost=160, Effect=UpgradeEffect.AddStorageSlots, IntParam=3 },
        new() { Description="Уменьшить пинкод всех растений на 2, если их пинкод 9 или больше", Cost=175, Effect=UpgradeEffect.ChangePincode, Delta=-2, Compare=PincodeCompare.GreaterOrEqual, Threshold=9 },
        new() { Description="Открыть Пруд", Cost=195, Effect=UpgradeEffect.UnlockPond },
        new() { Description="+1 грядка", Cost=210, Effect=UpgradeEffect.AddBed },
        new() { Description="+5 мест на складе", Cost=220, Effect=UpgradeEffect.AddStorageSlots, IntParam=5 },
        new() { Description="+1 к стоимости всех растений", Cost=235, Effect=UpgradeEffect.FlatPriceBonus, IntParam=1 },
        new() { Description="+1 объявление на доске объявлений", Cost=265, Effect=UpgradeEffect.AddMarketOrderSlot },
        new() { Description="Увеличить пинкод всех растений на 1 и увеличить стоимость всех растений на 1", Cost=290, Effect=UpgradeEffect.ChangePincode, Delta=1, IntParam=1 },
        new() { Description="+1 грядка", Cost=325, Effect=UpgradeEffect.AddBed },
        new() { Description="У всех растений есть шанс 10% получить +5 к цене после выращивания", Cost=365, Effect=UpgradeEffect.PriceChanceBonus, DoubleParam=0.10, IntParam=5 },
        new() { Description="+5 мест на складе", Cost=405, Effect=UpgradeEffect.AddStorageSlots, IntParam=5 },
        new() { Description="Сборник рецептов алхимии 2", Cost=450, Effect=UpgradeEffect.UnlockAlchemyBook, IntParam=2 },
        // В ТЗ не указано, на сколько уменьшается пинкод — принято 1.
        new() { Description="Уменьшить пинкод всех растений с пинкодом 7 и больше на 1", Cost=475, Effect=UpgradeEffect.ChangePincode, Delta=-1, Compare=PincodeCompare.GreaterOrEqual, Threshold=7 },
        new() { Description="+1 грядка", Cost=520, Effect=UpgradeEffect.AddBed },
        new() { Description="У всех растений есть шанс 80% получить +2 к цене после выращивания", Cost=540, Effect=UpgradeEffect.PriceChanceBonus, DoubleParam=0.80, IntParam=2 },
        new() { Description="+5 мест на складе", Cost=565, Effect=UpgradeEffect.AddStorageSlots, IntParam=5 },
        new() { Description="Все растения получают +2 к цене", Cost=600, Effect=UpgradeEffect.FlatPriceBonus, IntParam=2 },
        new() { Description="Продвинутый набор семян", Cost=670, Effect=UpgradeEffect.UnlockAdvancedSeeds },
        new() { Description="Уменьшить пинкод всех растений на 1", Cost=715, Effect=UpgradeEffect.ChangePincode, Delta=-1 },
        new() { Description="У всех растений есть шанс 60% получить +4 к цене после выращивания", Cost=745, Effect=UpgradeEffect.PriceChanceBonus, DoubleParam=0.60, IntParam=4 },
        new() { Description="+5 мест на складе", Cost=780, Effect=UpgradeEffect.AddStorageSlots, IntParam=5 },
        new() { Description="Сборник рецептов алхимии 3", Cost=825, Effect=UpgradeEffect.UnlockAlchemyBook, IntParam=3 },
        new() { Description="+1 грядка", Cost=860, Effect=UpgradeEffect.AddBed },
        // В ТЗ у последнего улучшения цена не указана — принято 900.
        new() { Description="+5 мест на складе", Cost=900, Effect=UpgradeEffect.AddStorageSlots, IntParam=5 },
    };

    public static readonly List<AlchemyRecipe> AlchemyRecipes = new()
    {
        // ---------- Открываются вместе с алхимической лавкой ----------
        new() { Book=1, Name="Удобрение", Description="Сокращает рост растения на 1", Ingredients=new(){{"Гниль",1}} },
        new() { Book=1, Name="Вафельный набор", Description="Товар: может требоваться в объявлениях", Ingredients=new(){{"Вафельный редис",1},{"Вафельно-сгущённая морковь",1}} },
        new() { Book=1, Name="Базовая отрава", Description="Защищает 1 грядку на 5 дней от появления на ней всех сорняков", Ingredients=new(){{"Гнилой ирисочный томат",1}} },
        new() { Book=1, Name="Хорошее удобрение", Description="Сокращает рост растения на 3", Ingredients=new(){{"Гниль",1},{"Попкорновый початок",1},{"Вафельный редис",1}} },

        // ---------- Сборник рецептов алхимии 2 ----------
        new() { Book=2, Name="Продвинутая отрава", Description="Защищает 1 грядку на 15 дней от появления на ней всех сорняков", Ingredients=new(){{"Гнилой желейный томат",1}} },
        new() { Book=2, Name="Большое зелье дезинфекции", Description="Навсегда снижает шанс появления всех сорняков на 1% (1 раз за всю игру). Действует сразу", Ingredients=new(){{"Гниль",3},{"Гнилой ирисочный томат",3},{"Гнилой желейный томат",1}} },
        new() { Book=2, Name="Вишнёвый кекс", Description="Товар: может требоваться в объявлениях", Ingredients=new(){{"Карамельная вишня",2},{"Бутылка воды",1},{"Злаки Nesquick",1}} },
        new() { Book=2, Name="Набор на Хелоуин", Description="Товар: может требоваться в объявлениях", Ingredients=new(){{"Мармеладный глаз",2},{"Сиропное яблоко",1},{"Вафельно-сгущённая морковь",3}} },

        // ---------- Сборник рецептов алхимии 3 ----------
        new() { Book=3, Name="Лучшая отрава", Description="Защищает 1 грядку на 25 дней от всех сорняков", Ingredients=new(){{"Гниль",3},{"Гнилой ирисочный томат",1},{"Гнилой желейный томат",1}} },
        new() { Book=3, Name="Зелье фестиваля", Description="В следующий сезон 100% будет фестиваль. Недоступно до начала следующего сезона", Ingredients=new(){{"Шипучная смородина",3},{"Бутылка воды",3},{"Банан замороженного йогурта",1}} },
        new() { Book=3, Name="Огромное зелье дезинфекции", Description="Следующие 10 дней сорняки не будут появляться. Действует сразу", Ingredients=new(){{"Гниль",5},{"Гнилой ирисочный томат",5},{"Бутылка воды",3}} },
    };

    /// <summary>Изготовленные товары, которые лежат на складе и продаются напрямую. Цены в ТЗ не указаны — подобраны.</summary>
    public static readonly Dictionary<string, decimal> CraftedGoodPrices = new()
    {
        { "Вафельный набор", 15 },
        { "Вишнёвый кекс", 25 },
        { "Набор на Хелоуин", 40 },
    };

    public static readonly Dictionary<Season, string> SeasonNames = new()
    {
        { Season.Blossom, "Цветение" },
        { Season.Heat, "Жара" },
        { Season.Decay, "Увядание" },
        { Season.Frost, "Холод" },
    };

    public static readonly Dictionary<PlantClass, string> PlantClassNames = new()
    {
        { PlantClass.Fruit, "Фруктовые" },
        { PlantClass.Tree, "Деревья" },
        { PlantClass.Flower, "Цветы" },
        { PlantClass.Vegetable, "Овощные" },
        { PlantClass.Cereal, "Злаки" },
    };

    public static string DescribeClass(PlantDefinition p) => p.Class switch
    {
        PlantClass.Fruit => $"рост −{p.ClassValue}, если оба соседа тоже фруктовые",
        PlantClass.Tree => $"исчезает после {p.ClassValue}-го сбора",
        PlantClass.Flower => $"порча соседних фруктовых и овощных +{p.ClassValue}",
        PlantClass.Vegetable => $"{p.ClassValue}% шанс получить +1 растение при сборе",
        PlantClass.Cereal => $"{p.ClassValue}% шанс не потратить семена при посадке",
        _ => ""
    };

    public static PlantDefinition? FindPlant(string name) =>
        BasePlants.Concat(FestivalPlants).FirstOrDefault(p => p.Name == name);

    public static WeedDefinition? FindWeed(string name) =>
        Weeds.FirstOrDefault(w => w.Name == name);

    /// <summary>Пара цветов темы под сезон: (фон, акцент кнопок), в HEX.</summary>
    public static readonly Dictionary<Season, (string Bg, string Accent)> SeasonTheme = new()
    {
        { Season.Blossom, ("#FDE6EE", "#F48FB1") }, // пастельно розовый
        { Season.Heat,    ("#FFFBE0", "#FFD54F") }, // пастельно жёлтый
        { Season.Decay,   ("#FFE0B2", "#FB8C00") }, // тёплый оранжевый
        { Season.Frost,   ("#E1F5FE", "#4FC3F7") }, // бледно голубой
    };

    /// <summary>Более насыщенные, читаемые на белом фоне варианты тех же цветов — для текста (напр. в магазине семян).</summary>
    public static readonly Dictionary<Season, string> SeasonTextColor = new()
    {
        { Season.Blossom, "#D81B60" },
        { Season.Heat,    "#F57F17" },
        { Season.Decay,   "#E65100" },
        { Season.Frost,   "#0277BD" },
    };
}
