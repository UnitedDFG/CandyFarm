using System.IO;
using CandyFarm.Models;
using CandyFarm.ViewModels;
using Xunit;

namespace CandyFarm.Tests;

// Тесты нажимают кнопки игры так же, как игрок: через команды ViewModel
public class GameTests
{
    // Результаты тестовых игр пишем во временный файл, а не в настоящую базу игрока
    static GameTests()
    {
        SaveRepository.ResultsDbPath = Path.Combine(Path.GetTempPath(), "candyfarm_results_test.db");
    }

    private static PlantDefinition Cherry => GameData.FindPlant("Карамельная вишня")!;

    // Посадка как в игре: сгенерировать пинкод и ввести его
    private static bool Plant(MainViewModel game, BedSlot bed, PlantDefinition plant)
    {
        int digits = game.EffectivePincodeDigits(plant);
        string code = game.GeneratePincode(digits);
        return game.TryPlant(bed, plant, code, code);
    }

    // Защита отравой, чтобы случайный сорняк не испортил тест
    private static MainViewModel NewGameWithProtectedBed()
    {
        var game = new MainViewModel();
        game.Beds[0].SetPoison("Базовая отрава", 30);
        return game;
    }

    [Fact]
    public void NewGame_StartsWithOneBedAndFiveCherrySeeds()
    {
        var game = new MainViewModel();

        Assert.Equal(1, game.TotalDay);
        Assert.Equal(0, game.Currency);
        Assert.Single(game.Beds);
        Assert.Equal(5, game.SeedStocks.First(s => s.Definition == Cherry).Count);
    }

    [Fact]
    public void SleepButton_ChangesDay()
    {
        var game = new MainViewModel();

        game.SleepCommand.Execute(null);

        Assert.Equal(2, game.TotalDay);
        Assert.Equal(2, game.DayInSeason);
    }

    [Fact]
    public void Season_ChangesAfter20Days()
    {
        var game = new MainViewModel();

        for (int i = 0; i < GameData.DaysPerSeason; i++)
            game.SleepCommand.Execute(null);

        Assert.Equal(Season.Heat, game.CurrentSeason);
        Assert.Equal(1, game.DayInSeason);
    }

    [Fact]
    public void Planting_WithRightPincode_UsesSeed()
    {
        var game = new MainViewModel();
        var bed = game.Beds[0];

        bool planted = Plant(game, bed, Cherry);

        Assert.True(planted);
        Assert.NotNull(bed.Plant);
        Assert.Equal(4, game.SeedStocks.First(s => s.Definition == Cherry).Count);
    }

    [Fact]
    public void Planting_WithWrongPincode_DoesNothing()
    {
        var game = new MainViewModel();
        var bed = game.Beds[0];

        bool planted = game.TryPlant(bed, Cherry, "123", "321");

        Assert.False(planted);
        Assert.Null(bed.Plant);
        Assert.Equal(5, game.SeedStocks.First(s => s.Definition == Cherry).Count);
    }

    [Fact]
    public void Planting_OnBusyBed_IsNotAllowed()
    {
        var game = new MainViewModel();
        var bed = game.Beds[0];
        Plant(game, bed, Cherry);

        bool second = Plant(game, bed, Cherry);

        Assert.False(second);
        Assert.Equal(4, game.SeedStocks.First(s => s.Definition == Cherry).Count);
    }

    [Fact]
    public void Planting_WithoutSeeds_IsNotAllowed()
    {
        var game = new MainViewModel();
        game.SeedStocks.First(s => s.Definition == Cherry).Count = 0;

        bool planted = Plant(game, game.Beds[0], Cherry);

        Assert.False(planted);
    }

    [Fact]
    public void HarvestButton_IsLockedUntilPlantIsRipe()
    {
        var game = NewGameWithProtectedBed();
        var bed = game.Beds[0];
        Plant(game, bed, Cherry);

        Assert.False(game.HarvestCommand.CanExecute(bed));

        for (int i = 0; i < Cherry.GrowthDays; i++)
            game.SleepCommand.Execute(null);

        Assert.True(game.HarvestCommand.CanExecute(bed));
    }

    [Fact]
    public void Harvest_PutsPlantToStorage_AndSellGivesMoney()
    {
        var game = NewGameWithProtectedBed();
        var bed = game.Beds[0];
        Plant(game, bed, Cherry);
        for (int i = 0; i < Cherry.GrowthDays; i++)
            game.SleepCommand.Execute(null);

        game.HarvestCommand.Execute(bed);

        Assert.Null(bed.Plant);
        Assert.Single(game.Storage);
        Assert.Equal("Карамельная вишня", game.Storage[0].PlantName);

        game.SellDirect(game.Storage[0]);

        Assert.Empty(game.Storage);
        Assert.Equal(Cherry.BasePrice, game.Currency);
    }

    [Fact]
    public void SpoiledPlant_GivesRot()
    {
        var game = NewGameWithProtectedBed();
        var bed = game.Beds[0];
        Plant(game, bed, Cherry);

        for (int i = 0; i < Cherry.GrowthDays + Cherry.SpoilDays; i++)
            game.SleepCommand.Execute(null);

        game.HarvestCommand.Execute(bed);

        Assert.Single(game.Storage);
        Assert.True(game.Storage[0].IsRot);
        Assert.Equal(0, game.Storage[0].Price);
    }

    [Fact]
    public void BuySeedsButton_TakesMoneyAndAddsSeeds()
    {
        var game = new MainViewModel();
        game.DebugAddMoney(100);
        var radish = GameData.FindPlant("Вафельный редис")!;
        game.UnlockPlantCommand.Execute(radish);
        decimal before = game.Currency;

        game.BuySeedsCommand.Execute(radish);

        Assert.Equal(before - radish.SeedPrice, game.Currency);
        Assert.Equal(5, game.SeedStocks.First(s => s.Definition == radish).Count);
    }

    [Fact]
    public void FirstUpgrade_AddsBed()
    {
        var game = new MainViewModel();
        game.DebugAddMoney(100);

        game.BuyUpgradeCommand.Execute(null);

        Assert.Equal(2, game.Beds.Count);
    }

    [Fact]
    public void Bankruptcy_IsLockedWhileSeedsExist()
    {
        var game = new MainViewModel();

        Assert.False(game.DeclareBankruptcyCommand.CanExecute(null));
    }

    [Fact]
    public void Bankruptcy_RestartsGame_WhenNoSeedsAndNoPlants()
    {
        var game = new MainViewModel();
        game.SleepCommand.Execute(null);
        foreach (var stock in game.SeedStocks)
            stock.Count = 0;

        Assert.True(game.DeclareBankruptcyCommand.CanExecute(null));
        game.DeclareBankruptcyCommand.Execute(null);

        Assert.Equal(1, game.TotalDay);
        Assert.Equal(5, game.SeedStocks.First(s => s.Definition == Cherry).Count);
    }

    [Fact]
    public void SaveAndLoad_KeepsPlantAndDay()
    {
        var game = NewGameWithProtectedBed();
        Plant(game, game.Beds[0], Cherry);
        game.SleepCommand.Execute(null);

        string path = Path.Combine(Path.GetTempPath(), "candyfarm_test_" + Guid.NewGuid() + ".db");
        try
        {
            game.SaveToFile(path);

            var loaded = new MainViewModel();
            loaded.LoadFromFile(path);

            Assert.Equal(2, loaded.TotalDay);
            Assert.NotNull(loaded.Beds[0].Plant);
            Assert.Equal("Карамельная вишня", loaded.Beds[0].Plant!.Definition.Name);
            Assert.Equal(1, loaded.Beds[0].Plant!.DaysGrown);
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            File.Delete(path);
        }
    }

    [Fact]
    public void Bankruptcy_WritesResultToDatabase()
    {
        if (File.Exists(SaveRepository.ResultsDbPath))
            File.Delete(SaveRepository.ResultsDbPath);

        var game = new MainViewModel();
        foreach (var stock in game.SeedStocks)
            stock.Count = 0;
        game.DeclareBankruptcyCommand.Execute(null);

        var results = SaveRepository.GetResults();
        Assert.Single(results);
        Assert.Equal("Банкротство", results[0].Outcome);
    }

    [Fact]
    public void Victory_WritesResultToDatabase()
    {
        if (File.Exists(SaveRepository.ResultsDbPath))
            File.Delete(SaveRepository.ResultsDbPath);

        var game = new MainViewModel();
        game.DebugAddMoney(GameData.WinGoal);

        var results = SaveRepository.GetResults();
        Assert.Single(results);
        Assert.Equal("Победа", results[0].Outcome);
    }
}
