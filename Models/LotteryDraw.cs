namespace LotterySimulator.Models;

/// <summary>
/// A single simulated draw: winning numbers, bonus balls (supplementaries or the
/// separate Powerball) and the prize paid per winner for each division.
/// </summary>
public sealed class LotteryDraw
{
    private LotteryDraw(
        IReadOnlyList<int> winningNumbers,
        IReadOnlyList<int> bonusNumbers,
        int separateBonusNumber,
        IReadOnlyList<int> prizeAmounts)
    {
        WinningNumbers = winningNumbers;
        BonusNumbers = bonusNumbers;
        SeparateBonusNumber = separateBonusNumber;
        PrizeAmounts = prizeAmounts;

        ulong winningMask = 0;
        foreach (int number in winningNumbers)
            winningMask |= 1UL << number;

        ulong bonusMask = 0;
        foreach (int number in bonusNumbers)
            bonusMask |= 1UL << number;

        WinningMask = winningMask;
        BonusMask = bonusMask;
    }

    public IReadOnlyList<int> WinningNumbers { get; }

    /// <summary>Supplementary numbers, or the single Powerball number.</summary>
    public IReadOnlyList<int> BonusNumbers { get; }

    /// <summary>The winning Powerball (0 when the game uses supplementaries).</summary>
    public int SeparateBonusNumber { get; }

    /// <summary>Prize paid per winning ticket, indexed by division number - 1.</summary>
    public IReadOnlyList<int> PrizeAmounts { get; }

    public ulong WinningMask { get; }
    public ulong BonusMask { get; }

    /// <summary>
    /// Creates a simulated draw. When <paramref name="division1Prize"/> is supplied it replaces
    /// the randomised Division 1 amount (e.g. the actual advertised jackpot entered by the user).
    /// </summary>
    public static LotteryDraw Create(LotteryGame game, Random random, int? division1Prize = null)
    {
        var balls = new int[game.PoolSize];
        for (int i = 0; i < balls.Length; i++)
            balls[i] = i + 1;

        // Draw the winning numbers first, then any supplementaries, like a real barrel.
        for (int i = 0; i < game.NumbersDrawn; i++)
        {
            int j = random.Next(i, balls.Length);
            (balls[i], balls[j]) = (balls[j], balls[i]);
        }

        var winning = balls[..game.NumbersPerTicket].Order().ToArray();
        var bonus = new List<int>();
        int separateBonus = 0;

        if (game.BonusKind == BonusKind.Supplementary)
        {
            bonus.AddRange(balls[game.NumbersPerTicket..game.NumbersDrawn].Order());
        }
        else if (game.BonusKind == BonusKind.Separate)
        {
            separateBonus = random.Next(1, game.BonusPoolSize + 1);
            bonus.Add(separateBonus);
        }

        return new LotteryDraw(winning, bonus, separateBonus, CreatePrizeAmounts(game, random, division1Prize));
    }

    /// <summary>
    /// Creates a draw from winning numbers entered by the user. Prize amounts are still
    /// simulated (or pinned to <paramref name="division1Prize"/>), so only the result is manual.
    /// </summary>
    public static LotteryDraw CreateManual(
        LotteryGame game,
        Random random,
        IReadOnlyList<int> winningNumbers,
        IReadOnlyList<int> bonusNumbers,
        int? division1Prize = null)
    {
        ValidateManual(game, winningNumbers, bonusNumbers);

        int[] winning = winningNumbers.Order().ToArray();
        int[] bonus = bonusNumbers.Order().ToArray();
        int separateBonus = game.BonusKind == BonusKind.Separate ? bonus[0] : 0;

        return new LotteryDraw(winning, bonus, separateBonus, CreatePrizeAmounts(game, random, division1Prize));
    }

    private static int[] CreatePrizeAmounts(LotteryGame game, Random random, int? division1Prize) =>
        game.Divisions
            .Select((division, index) => index == 0 && division1Prize.HasValue
                ? division1Prize.Value
                : random.Next(division.MinPrize, division.MaxPrize + 1))
            .ToArray();

    private static void ValidateManual(
        LotteryGame game,
        IReadOnlyList<int> winningNumbers,
        IReadOnlyList<int> bonusNumbers)
    {
        if (winningNumbers.Count != game.NumbersPerTicket)
            throw new ArgumentException($"Enter exactly {game.NumbersPerTicket} main winning numbers.");

        ValidateNumbers(winningNumbers, 1, game.PoolSize, "main");

        if (bonusNumbers.Count != game.BonusCount)
        {
            throw new ArgumentException(game.BonusKind == BonusKind.None
                ? $"{game.Name} has no bonus numbers."
                : $"Enter exactly {game.BonusCount} {game.BonusLabel.ToLowerInvariant()} number{(game.BonusCount == 1 ? string.Empty : "s")}.");
        }

        if (game.BonusKind == BonusKind.Supplementary)
        {
            ValidateNumbers(bonusNumbers, 1, game.PoolSize, "supplementary");

            var winning = new HashSet<int>(winningNumbers);
            int duplicate = bonusNumbers.FirstOrDefault(winning.Contains);
            if (duplicate != 0)
                throw new ArgumentException($"Supplementary number {duplicate} is already a main winning number.");
        }
        else if (game.BonusKind == BonusKind.Separate)
        {
            ValidateNumbers(bonusNumbers, 1, game.BonusPoolSize, game.BonusLabel.ToLowerInvariant());
        }
    }

    private static void ValidateNumbers(IReadOnlyList<int> numbers, int min, int max, string label)
    {
        var seen = new HashSet<int>();

        foreach (int number in numbers)
        {
            if (number < min || number > max)
                throw new ArgumentException($"Each {label} number must be between {min} and {max}.");

            if (!seen.Add(number))
                throw new ArgumentException($"Duplicate {label} number: {number}.");
        }
    }
}
