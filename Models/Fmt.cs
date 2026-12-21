namespace CandyFarm.Models;

public static class Fmt
{
    /// <summary>Форматирует сумму денег: "500" вместо "500.0", но "12.5" остаётся как есть.</summary>
    public static string Money(decimal amount) => amount.ToString("0.##");
}
