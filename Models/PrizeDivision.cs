namespace LotterySimulator.Models;

/// <summary>
/// Describes one prize division of a lottery game: which number matches qualify
/// and the typical prize range paid per winning game line.
/// </summary>
public sealed record PrizeDivision(
    int Number,
    string MatchDescription,
    int MainMatches,
    int MinBonusMatches,
    int MaxBonusMatches,
    int MinPrize,
    int MaxPrize);
