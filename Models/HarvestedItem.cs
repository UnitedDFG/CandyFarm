namespace CandyFarm.Models;

// Собранный урожай, лежит на складе
public class HarvestedItem
{
    public string PlantName { get; set; } = "";
    public int Price { get; set; }
    public bool IsRot { get; set; }

    public string DisplayName
    {
        get { return IsRot ? "Гниль" : PlantName; }
    }

    public string PriceText
    {
        get { return Price + " мон."; }
    }
}
