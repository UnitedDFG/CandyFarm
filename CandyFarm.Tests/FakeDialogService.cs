using CandyFarm.Services;
using CandyFarm.ViewModels;

namespace CandyFarm.Tests;

// Диалоги для тестов: запоминает, что у него спросили, и отвечает заданным ответом
public class FakeDialogService : IDialogService
{
    public bool Answer { get; set; } = true;
    public string? SavePath { get; set; }
    public string? OpenPath { get; set; }

    public List<string> Questions { get; } = new();
    public List<string> Infos { get; } = new();

    public bool AskYesNo(string title, string message, string yesText = "Да", string noText = "Нет")
    {
        Questions.Add(title);
        return Answer;
    }

    public void ShowInfo(string title, string message) => Infos.Add(title);
    public void ShowInfoLater(string title, string message) => Infos.Add(title);
    public string? AskSavePath() => SavePath;
    public string? AskOpenPath() => OpenPath;
    public void ShowResults(ResultsViewModel results) => Infos.Add("results");
    public void ShowReference(ReferenceViewModel reference) => Infos.Add(reference.Title);
}
