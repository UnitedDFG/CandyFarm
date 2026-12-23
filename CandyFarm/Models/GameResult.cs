using System;

namespace CandyFarm.Models;

public class GameResult
{
    public int Id { get; set; }
    public DateTime FinishedAt { get; set; }
    public string Outcome { get; set; } = "";
    public decimal Currency { get; set; }
    public int TotalDay { get; set; }
    public int Year { get; set; }
    public double PlaySeconds { get; set; }
}
