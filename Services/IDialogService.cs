using CandyFarm.ViewModels;

namespace CandyFarm.Services;

// Всё, что ViewModel хочет показать пользователю, идёт через этот интерфейс,
// поэтому ViewModel ничего не знает про окна WPF
public interface IDialogService
{
    bool AskYesNo(string title, string message, string yesText = "Да", string noText = "Нет");
    void ShowInfo(string title, string message);
    void ShowInfoLater(string title, string message);
    string? AskSavePath();
    string? AskOpenPath();
    void ShowResults(ResultsViewModel results);
    void ShowReference(ReferenceViewModel reference);
}
