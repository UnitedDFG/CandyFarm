using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace CandyFarm.Models;

public class WeedInstance : INotifyPropertyChanged
{
    public WeedDefinition Definition { get; }

    private int _handDaysDone;
    public int HandDaysDone
    {
        get => _handDaysDone;
        set { _handDaysDone = value; OnChanged(); OnChanged(nameof(IsCleared)); }
    }

    public bool IsCleared => HandDaysDone >= Definition.HandClearDays;

    /// <summary>Игровой день (TotalDay), в который в последний раз засчитана ручная чистка.
    /// 0 значит "ещё ни разу". Не даёт кликать по несколько раз за один день.</summary>
    public int LastHandClearDay { get; set; }

    public WeedInstance(WeedDefinition def) => Definition = def;

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnChanged([CallerMemberName] string? n = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));
}
