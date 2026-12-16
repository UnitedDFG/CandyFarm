namespace CandyFarm.Models;

// Заказ на доске: принести столько-то растений и получить награду
public class Order
{
    public string PlantName { get; set; } = "";
    public int Quantity { get; set; }
    public int Reward { get; set; }

    public string Description
    {
        get { return Quantity + " x " + PlantName + " → " + Reward + " монет"; }
    }
}
