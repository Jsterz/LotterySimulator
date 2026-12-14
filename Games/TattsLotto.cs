using LotterySimulator.Models;

namespace LotterySimulator.Games;

/// <summary>
/// TattsLotto (Saturday Lotto): 6 winning numbers + 2 supplementary numbers from 1-45.
/// Prize ranges reflect typical Saturday Lotto dividends.
/// </summary>
public static class TattsLotto
{
    public static LotteryGame Create() => new(
        name: "TattsLotto",
        subtitle: "Saturday Lotto · 6 winning numbers + 2 supplementary from 45",
        ticketPrice: 0.85m,
        poolSize: 45,
        numbersPerTicket: 6,
        bonusKind: BonusKind.Supplementary,
        bonusCount: 2,
        bonusPoolSize: 0,
        bonusLabel: "SUPPLEMENTARY",
        divisions: new PrizeDivision[]
        {
            new(1, "6 winning numbers", 6, 0, 0, 1_000_000, 4_000_000),
            new(2, "5 winning + 1 supplementary", 5, 1, 1, 8_000, 15_000),
            new(3, "5 winning numbers", 5, 0, 0, 600, 1_100),
            new(4, "4 winning numbers", 4, 0, 2, 20, 32),
            new(5, "3 winning + 1 or 2 supplementary", 3, 1, 2, 14, 19),
            new(6, "3 winning numbers", 3, 0, 0, 8, 11),
        });
}
