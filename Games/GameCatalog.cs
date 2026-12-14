using LotterySimulator.Models;

namespace LotterySimulator.Games;

public sealed record GameDefinition(string Key, string DisplayName, Func<LotteryGame> Create);

/// <summary>Registry of the supported games, used by the global game selector.</summary>
public static class GameCatalog
{
    public static IReadOnlyList<GameDefinition> Games { get; } = new[]
    {
        new GameDefinition("TattsLotto", "TattsLotto", TattsLotto.Create),
        new GameDefinition("OzLotto", "Oz Lotto", OzLotto.Create),
        new GameDefinition("Powerball", "Powerball", Powerball.Create),
    };

    public static LotteryGame Create(string key) =>
        (Games.FirstOrDefault(game => game.Key == key) ?? Games[0]).Create();
}
