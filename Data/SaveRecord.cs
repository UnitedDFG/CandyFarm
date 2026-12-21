using System;

namespace CandyFarm.Data;

// Строка таблицы Saves: состояние игры в виде JSON
public class SaveRecord
{
    public int Id { get; set; }
    public string Payload { get; set; } = "";
    public DateTime SavedAtUtc { get; set; }
}
