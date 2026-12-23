using CandyFarm.ViewModels;

namespace CandyFarm.Services;

// Заглушка без окон: используется в тестах и пока настоящий сервис не передан
public class NullDialogService : IDialogService
{
    public bool AskYesNo(string title, string message, string yesText = "Да", string noText = "Нет") => false;
    public void ShowInfo(string title, string message) { }
    public void ShowInfoLater(string title, string message) { }
    public string? AskSavePath() => null;
    public string? AskOpenPath() => null;
    public void ShowResults(ResultsViewModel results) { }
    public void ShowReference(ReferenceViewModel reference) { }
}
