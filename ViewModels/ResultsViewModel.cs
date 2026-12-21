using System;
using System.Collections.Generic;
using System.Linq;
using CandyFarm.Models;

namespace CandyFarm.ViewModels;

public class ResultRow
{
    public string Date { get; set; } = "";
    public string Outcome { get; set; } = "";
    public string Money { get; set; } = "";
    public string Days { get; set; } = "";
    public string PlayTime { get; set; } = "";
}

public class ResultsViewModel
{
    public List<ResultRow> Rows { get; }

    public bool IsEmpty => Rows.Count == 0;

    public ResultsViewModel(IEnumerable<GameResult> results)
    {
        Rows = results.Select(r =>
        {
            var time = TimeSpan.FromSeconds(r.PlaySeconds);
            return new ResultRow
            {
                Date = r.FinishedAt.ToLocalTime().ToString("dd.MM.yyyy HH:mm"),
                Outcome = r.Outcome,
                Money = Fmt.Money(r.Currency),
                Days = $"{r.TotalDay} (год {r.Year + 1})",
                PlayTime = $"{(int)time.TotalHours:D2}:{time.Minutes:D2}:{time.Seconds:D2}"
            };
        }).ToList();
    }
}
