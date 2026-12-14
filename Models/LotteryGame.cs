namespace LotterySimulator.Models;

public enum BonusKind
{
    None,

    /// <summary>Supplementary numbers drawn from the main barrel (TattsLotto, Oz Lotto).</summary>
    Supplementary,

    /// <summary>A separate bonus ball with its own pool and ticket pick (Powerball).</summary>
    Separate,
}

/// <summary>
/// A lottery game definition (number pools, ticket size, bonus balls and prize divisions).
/// Odds are derived from the division rules so new games only need a data definition.
/// </summary>
public sealed class LotteryGame
{
    public LotteryGame(
        string name,
        string subtitle,
        decimal ticketPrice,
        int poolSize,
        int numbersPerTicket,
        BonusKind bonusKind,
        int bonusCount,
        int bonusPoolSize,
        string bonusLabel,
        IReadOnlyList<PrizeDivision> divisions)
    {
        if (poolSize is < 1 or > 62)
            throw new ArgumentOutOfRangeException(nameof(poolSize), "Pool size must be between 1 and 62.");

        if (ticketPrice <= 0)
            throw new ArgumentOutOfRangeException(nameof(ticketPrice), "Ticket price must be greater than zero.");

        if (numbersPerTicket < 1 || numbersPerTicket > poolSize)
            throw new ArgumentOutOfRangeException(nameof(numbersPerTicket));

        if (bonusKind == BonusKind.None)
        {
            if (bonusCount != 0 || bonusPoolSize != 0)
                throw new ArgumentException("A game without a bonus ball cannot define bonus counts.", nameof(bonusKind));
        }
        else if (bonusKind == BonusKind.Supplementary)
        {
            if (bonusCount < 1 || bonusPoolSize != 0)
                throw new ArgumentException("Supplementary numbers are drawn from the main pool.", nameof(bonusKind));

            if (numbersPerTicket + bonusCount > poolSize)
                throw new ArgumentOutOfRangeException(nameof(bonusCount));
        }
        else
        {
            if (bonusCount != 1 || bonusPoolSize < 2)
                throw new ArgumentException("A separate bonus game needs one bonus pick from a pool of at least two.", nameof(bonusKind));
        }

        if (divisions.Count == 0)
            throw new ArgumentException("A game needs at least one prize division.", nameof(divisions));

        var ordered = divisions.Select(d => d.Number).OrderBy(n => n).ToArray();
        for (int i = 0; i < ordered.Length; i++)
        {
            if (ordered[i] != i + 1)
                throw new ArgumentException("Division numbers must be consecutive starting at 1.", nameof(divisions));
        }

        Name = name;
        Subtitle = subtitle;
        TicketPrice = ticketPrice;
        PoolSize = poolSize;
        NumbersPerTicket = numbersPerTicket;
        BonusKind = bonusKind;
        BonusCount = bonusCount;
        BonusPoolSize = bonusPoolSize;
        BonusLabel = bonusLabel;
        Divisions = divisions;

        DivisionWays = CalculateDivisionWays();
        if (DivisionWays.Any(ways => ways == 0))
            throw new ArgumentException("Every prize division must be reachable with the given rules.", nameof(divisions));

        OverallWays = DivisionWays.Sum();
    }

    public string Name { get; }
    public string Subtitle { get; }

    /// <summary>Cost of one standard game line in Australian dollars.</summary>
    public decimal TicketPrice { get; }

    public int PoolSize { get; }
    public int NumbersPerTicket { get; }
    public BonusKind BonusKind { get; }
    public int BonusCount { get; }
    public int BonusPoolSize { get; }
    public string BonusLabel { get; }
    public IReadOnlyList<PrizeDivision> Divisions { get; }

    /// <summary>Number of balls drawn from the main barrel (winning numbers + supplementaries).</summary>
    public int NumbersDrawn => NumbersPerTicket + (BonusKind == BonusKind.Supplementary ? BonusCount : 0);

    public int MaxBonusMatches => BonusKind switch
    {
        BonusKind.Supplementary => BonusCount,
        BonusKind.Separate => 1,
        _ => 0,
    };

    /// <summary>Number of ticket combinations that land in each division.</summary>
    public IReadOnlyList<long> DivisionWays { get; }

    /// <summary>Number of ticket combinations that win any prize.</summary>
    public long OverallWays { get; }

    public long TotalCombinations =>
        Combinations(PoolSize, NumbersPerTicket) * (BonusKind == BonusKind.Separate ? BonusPoolSize : 1);

    public long OverallOddsOneIn => (long)Math.Ceiling((double)TotalCombinations / OverallWays);

    public long OddsOneIn(int divisionIndex) =>
        (long)Math.Ceiling((double)TotalCombinations / DivisionWays[divisionIndex]);

    private long[] CalculateDivisionWays()
    {
        var ways = new long[Divisions.Count];

        for (int main = 0; main <= NumbersPerTicket; main++)
        {
            for (int bonus = 0; bonus <= MaxBonusMatches; bonus++)
            {
                long count = BonusKind switch
                {
                    BonusKind.Supplementary => SupplementaryWays(main, bonus),
                    BonusKind.Separate => SeparateBonusWays(main, bonus),
                    _ => MainOnlyWays(main),
                };

                if (count == 0)
                    continue;

                var division = Divisions.FirstOrDefault(d =>
                    d.MainMatches == main &&
                    bonus >= d.MinBonusMatches &&
                    bonus <= d.MaxBonusMatches);

                if (division is not null)
                    ways[division.Number - 1] += count;
            }
        }

        return ways;
    }

    private long SupplementaryWays(int mainMatches, int bonusMatches)
    {
        int others = NumbersPerTicket - mainMatches - bonusMatches;
        if (others < 0)
            return 0;

        return Combinations(NumbersPerTicket, mainMatches)
             * Combinations(BonusCount, bonusMatches)
             * Combinations(PoolSize - NumbersPerTicket - BonusCount, others);
    }

    private long SeparateBonusWays(int mainMatches, int bonusMatches)
    {
        int others = NumbersPerTicket - mainMatches;
        if (others < 0)
            return 0;

        long mainWays = Combinations(NumbersPerTicket, mainMatches)
                      * Combinations(PoolSize - NumbersPerTicket, others);
        long bonusWays = bonusMatches == 1 ? 1 : BonusPoolSize - 1;

        return mainWays * bonusWays;
    }

    private long MainOnlyWays(int mainMatches) =>
        Combinations(NumbersPerTicket, mainMatches)
        * Combinations(PoolSize - NumbersPerTicket, NumbersPerTicket - mainMatches);

    public static long Combinations(int n, int k)
    {
        if (k < 0 || n < 0 || k > n)
            return 0;
        if (k == 0 || k == n)
            return 1;

        k = Math.Min(k, n - k);
        long result = 1;
        for (int i = 1; i <= k; i++)
            result = result * (n - k + i) / i;

        return result;
    }
}
