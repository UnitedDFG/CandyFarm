namespace CandyFarm.Services;

public interface IDialogService
{
    // Показывает вопрос с кнопками "Да" и "Нет". Возвращает true, если нажали "Да"
    bool Ask(string title, string text);
}
