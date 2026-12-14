using LotterySimulator.Models;

namespace LotterySimulator.Games;

/// <summary>
/// Oz Lotto: 7 winning numbers + 3 supplementary numbers from 1-47.
/// Prize ranges reflect typical Oz Lotto dividends.
/// </summary>
public static class OzLotto
{
    public static LotteryGame Create() => new(
        name: "Oz Lotto",
        subtitle: "Tuesday draw · 7 winning numbers + 3 supplementary from 47",
        ticketPrice: 1.30m,
        poolSize: 47,
        numbersPerTicket: 7,
        bonusKind: BonusKind.Supplementary,
        bonusCount: 3,
        bonusPoolSize: 0,
        bonusLabel: "SUPPLEMENTARY",
        divisions: new PrizeDivision[]
        {
            new(1, "7 winning numbers", 7, 0, 0, 4_000_000, 20_000_000),
            new(2, "6 winning + 1 supplementary", 6, 1, 1, 25_000, 70_000),
            new(3, "6 winning numbers", 6, 0, 0, 4_000, 7_000),
            new(4, "5 winning + 1 or 2 supplementary", 5, 1, 2, 300, 550),
            new(5, "5 winning numbers", 5, 0, 0, 45, 65),
            new(6, "4 winning numbers", 4, 0, 3, 22, 32),
            new(7, "3 winning + 1, 2 or 3 supplementary", 3, 1, 3, 14, 21),
        });
}
