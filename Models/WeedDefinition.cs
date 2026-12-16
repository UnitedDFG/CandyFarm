namespace CandyFarm.Models;

public class WeedDefinition
{
    public string Name { get; set; } = "";
    public int ChancePercent { get; set; }

    // Сколько раз нужно прополоть вручную (не чаще раза в день)
    public int ClearDays { get; set; }

    // Растение на этой грядке портится на столько дней быстрее
    public int SelfSpoilPenalty { get; set; }

    // Все растения на всех грядках портятся на столько дней быстрее
    public int AllSpoilPenalty { get; set; }

    public bool BlocksHarvest { get; set; }
}
