using LotterySimulator.Models;

namespace LotterySimulator.Games;

/// <summary>
/// Powerball: 7 winning numbers from 1-35 plus 1 Powerball from a separate 1-20 barrel.
/// Prize ranges reflect typical Powerball dividends.
/// </summary>
public static class Powerball
{
    public static LotteryGame Create() => new(
        name: "Powerball",
        subtitle: "Thursday draw · 7 winning numbers from 35 + 1 Powerball from 20",
        ticketPrice: 1.21m,
        poolSize: 35,
        numbersPerTicket: 7,
        bonusKind: BonusKind.Separate,
        bonusCount: 1,
        bonusPoolSize: 20,
        bonusLabel: "POWERBALL",
        divisions: new PrizeDivision[]
        {
            new(1, "7 numbers + Powerball", 7, 1, 1, 5_000_000, 30_000_000),
            new(2, "7 numbers", 7, 0, 0, 80_000, 300_000),
            new(3, "6 numbers + Powerball", 6, 1, 1, 5_000, 12_000),
            new(4, "6 numbers", 6, 0, 0, 300, 700),
            new(5, "5 numbers + Powerball", 5, 1, 1, 120, 250),
            new(6, "4 numbers + Powerball", 4, 1, 1, 55, 100),
            new(7, "5 numbers", 5, 0, 0, 35, 65),
            new(8, "3 numbers + Powerball", 3, 1, 1, 15, 28),
            new(9, "2 numbers + Powerball", 2, 1, 1, 9, 16),
        });
}
