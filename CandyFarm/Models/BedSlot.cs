using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;

namespace CandyFarm.Models;

public class BedSlot : INotifyPropertyChanged
{
    public int Index { get; }

    private PlantInstance? _plant;
    public PlantInstance? Plant
    {
        get => _plant;
        set { _plant = value; OnChanged(); OnChanged(nameof(IsEmpty)); }
    }

    private WeedInstance? _weed;
    public WeedInstance? Weed
    {
        get => _weed;
        set { _weed = value; OnChanged(); OnChanged(nameof(HasWeed)); }
    }

    /// <summary>Грядка-спецбонус фестиваля (напр. "Грядка цветения") — сезон игнорируется для соответствующих растений.</summary>
    public FestivalType SpecialSeasonBed { get; set; } = FestivalType.None;

    private string? _pendingMessage;
    /// <summary>Сообщение вроде "Растение съедено Поглотителем" — блокирует посадку, пока игрок не нажмёт "Ок".</summary>
    public string? PendingMessage
    {
        get => _pendingMessage;
        set { _pendingMessage = value; OnChanged(); }
    }

    /// <summary>Действующие отравы: название -> сколько дней защиты осталось. У разных отрав своя защита.</summary>
    public Dictionary<string, int> PoisonDays { get; } = new();

    public bool IsEmpty => Plant == null;
    public bool HasWeed => Weed != null;

    /// <summary>Любая действующая отрава теперь защищает от всех сорняков — достаточно, чтобы хоть одна ещё действовала.</summary>
    public bool IsProtectedFrom(string weedName) => PoisonDays.Any(kv => kv.Value > 0);

    public bool IsProtected => PoisonDays.Any(kv => kv.Value > 0);

    public string PoisonSummary => string.Join(", ", PoisonDays.Where(kv => kv.Value > 0).Select(kv => $"{kv.Key} ({kv.Value} дн.)"));

    public void SetPoison(string name, int days)
    {
        PoisonDays[name] = days;
        OnChanged(nameof(PoisonDays));
    }

    /// <summary>Уменьшает срок всех отрав на 1 день (раз в игровой день).</summary>
    public void TickPoison()
    {
        if (PoisonDays.Count == 0) return;
        foreach (var key in PoisonDays.Keys.ToList())
        {
            PoisonDays[key]--;
            if (PoisonDays[key] <= 0) PoisonDays.Remove(key);
        }
        OnChanged(nameof(PoisonDays));
    }

    public BedSlot(int index) => Index = index;

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnChanged([CallerMemberName] string? n = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));
}
