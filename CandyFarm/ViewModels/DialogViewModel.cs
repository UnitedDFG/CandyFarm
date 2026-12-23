namespace CandyFarm.ViewModels;

// Тексты для окна-вопроса GameDialog
public class DialogViewModel
{
    public string Title { get; }
    public string Message { get; }
    public string YesText { get; }
    public string? NoText { get; }
    public bool HasNoButton => NoText != null;

    public DialogViewModel(string title, string message, string yesText, string? noText)
    {
        Title = title;
        Message = message;
        YesText = yesText;
        NoText = noText;
    }
}
