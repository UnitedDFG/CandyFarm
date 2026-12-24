using CandyFarm.Models;
using CandyFarm.ViewModels;
using Xunit;
using System.IO;


namespace CandyFarm.Tests;

// Проверка слоя ViewModel так, как его использует интерфейс: через команды и свойства
public class MvvmTests
{
    private static MainViewModel NewGame(FakeDialogService dialog)
    {
        var game = new MainViewModel(dialog);
        SaveRepository.ResultsDbPath = Path.Combine(Path.GetTempPath(), "candyfarm_mvvm_results.db");

        // отрава на грядке, чтобы случайные сорняки не мешали тестам
        foreach (var slot in game.Beds) slot.SetPoison("Базовая отрава", 25);
        return game;
    }

    [Fact]
    public void BedViewModel_PlantWithRightPincode_PlantsPlant()
    {
        var game = NewGame(new FakeDialogService());
        var bed = game.BedViewModels[0];

        bed.SelectedPlant = bed.PlantOptions[0];
        bed.PlantCommand.Execute(null);
        Assert.True(bed.IsPincodeOpen);

        bed.EnteredCode = bed.GeneratedCode;
        bed.ConfirmPincodeCommand.Execute(null);

        Assert.False(bed.IsPincodeOpen);
        Assert.True(bed.HasPlant);
        Assert.Equal("Карамельная вишня", bed.PlantName);
    }

    [Fact]
    public void BedViewModel_WrongPincode_ShowsError()
    {
        var game = NewGame(new FakeDialogService());
        var bed = game.BedViewModels[0];
        bed.SelectedPlant = bed.PlantOptions[0];
        bed.PlantCommand.Execute(null);

        bed.EnteredCode = bed.GeneratedCode == "000" ? "111" : "000";
        bed.ConfirmPincodeCommand.Execute(null);

        Assert.True(bed.HasPincodeError);
        Assert.False(bed.HasPlant);
    }

    [Fact]
    public void BedViewModel_PincodeAcceptsOnlyDigits()
    {
        var game = NewGame(new FakeDialogService());
        var bed = game.BedViewModels[0];

        bed.EnteredCode = "1a2b3";

        Assert.Equal("123", bed.EnteredCode);
    }

    [Fact]
    public void BedViewModel_PlantWithoutSelection_ShowsInfo()
    {
        var dialog = new FakeDialogService();
        var game = NewGame(dialog);

        game.BedViewModels[0].PlantCommand.Execute(null);

        Assert.Contains("Посадка", dialog.Infos);
    }

    [Fact]
    public void BedViewModel_HarvestAfterGrowth_FillsStorage()
    {
        var game = NewGame(new FakeDialogService());
        var bed = game.BedViewModels[0];
        bed.SelectedPlant = bed.PlantOptions[0];
        bed.PlantCommand.Execute(null);
        bed.EnteredCode = bed.GeneratedCode;
        bed.ConfirmPincodeCommand.Execute(null);

        for (int i = 0; i < 2; i++) game.SleepCommand.Execute(null);
        Assert.True(bed.CanHarvest);
        bed.HarvestCommand.Execute(null);

        Assert.Single(game.Storage);
        Assert.False(bed.HasPlant);
    }

    [Fact]
    public void NewBed_AppearsAsBedViewModel()
    {
        var game = NewGame(new FakeDialogService());
        game.DebugAddMoney(1000);

        game.Shop.BuyUpgradeCommand.Execute(null);   // первое улучшение — +1 грядка

        Assert.Equal(2, game.BedViewModels.Count);
    }

    [Fact]
    public void NewGameCommand_AsksAndRestarts()
    {
        var dialog = new FakeDialogService { Answer = true };
        var game = NewGame(dialog);
        game.SleepCommand.Execute(null);

        game.NewGameCommand.Execute(null);

        Assert.Contains("Новая игра", dialog.Questions);
        Assert.Equal(1, game.TotalDay);
    }

    [Fact]
    public void NewGameCommand_Declined_KeepsGame()
    {
        var game = NewGame(new FakeDialogService { Answer = false });
        game.SleepCommand.Execute(null);

        game.NewGameCommand.Execute(null);

        Assert.Equal(2, game.TotalDay);
    }

    [Fact]
    public void Bankruptcy_WithSeeds_ShowsInfoAndKeepsGame()
    {
        var dialog = new FakeDialogService();
        var game = NewGame(dialog);
        game.SleepCommand.Execute(null);

        game.RequestBankruptcyCommand.Execute(null);

        Assert.Contains("Банкротство", dialog.Infos);
        Assert.Equal(2, game.TotalDay);
    }

    [Fact]
    public void StorageOverflow_AsksPlayer()
    {
        var dialog = new FakeDialogService { Answer = true };
        var game = NewGame(dialog);
        for (int i = 0; i < game.StorageCapacity; i++)
            game.Storage.Add(new HarvestedItem { PlantName = "Карамельная вишня", Price = 1 });
        var bed = game.BedViewModels[0];
        bed.SelectedPlant = bed.PlantOptions[0];
        bed.PlantCommand.Execute(null);
        bed.EnteredCode = bed.GeneratedCode;
        bed.ConfirmPincodeCommand.Execute(null);
        game.SleepCommand.Execute(null);
        game.SleepCommand.Execute(null);

        bed.HarvestCommand.Execute(null);

        Assert.Contains("Склад переполнен", dialog.Questions);
    }

    [Fact]
    public void ReferenceCommands_OpenReferences()
    {
        var dialog = new FakeDialogService();
        var game = NewGame(dialog);

        game.ShowPlantsCommand.Execute(null);
        game.ShowWeedsCommand.Execute(null);

        Assert.Contains("Справочник растений", dialog.Infos);
        Assert.Contains("Справочник сорняков", dialog.Infos);
    }

    [Fact]
    public void DebugSeasonCommand_ChangesSeason()
    {
        var game = NewGame(new FakeDialogService());

        game.DebugSeasonCommand.Execute(Season.Frost);

        Assert.Equal(Season.Frost, game.CurrentSeason);
    }

    [Fact]
    public void SaveAndLoadCommands_UseChosenFile()
    {
        var path = Path.Combine(Path.GetTempPath(), "candyfarm_mvvm_save.db");
        if (File.Exists(path)) File.Delete(path);
        var dialog = new FakeDialogService { SavePath = path, OpenPath = path };
        var game = NewGame(dialog);
        game.SleepCommand.Execute(null);
        game.SleepCommand.Execute(null);

        game.SaveGameCommand.Execute(null);
        game.SleepCommand.Execute(null);
        game.LoadGameCommand.Execute(null);

        Assert.Equal(3, game.TotalDay);
        Assert.Contains("Сохранение", dialog.Infos);
        Assert.Contains("Загрузка", dialog.Infos);

        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        File.Delete(path);
    }
}
