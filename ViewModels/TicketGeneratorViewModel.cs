using System.Collections.ObjectModel;
using System.Globalization;
using LotterySimulator.Models;
using LotterySimulator.Services;

namespace LotterySimulator.ViewModels;

/// <summary>One ball on a generated ticket. Bonus balls (Powerball) are drawn in red.</summary>
public sealed record TicketBallViewModel(string Text, bool IsBonus = false);

/// <summary>
/// Generates a quick-pick ticket for one game. The ticket can be a standard ticket
/// (the game's normal number count) or a system ticket with extra numbers. Recent
/// winning numbers can be given a lower acceptance rate using The Lott's results.
/// </summary>
public sealed class TicketGeneratorViewModel : ObservableObject
{
    private static readonly CultureInfo Au = CultureInfo.GetCultureInfo("en-AU");

    private readonly LotteryGame _game;
    private string _numbersToPickText;
    private string _summaryText = "Press Generate to pick numbers.";
    private bool _useRecentWeighting;
    private double _latestAcceptRate = 0.5;
    private double _previousAcceptRate = 0.25;
    private RecentDraws? _recent;
    private bool _isLoadingRecent;
    private string _recentStatusText = "Recent results not loaded.";
    private string _latestNumbersText = string.Empty;
    private string _previousNumbersText = string.Empty;
    private string _recentNumbersInputText = string.Empty;

    public TicketGeneratorViewModel(string key, LotteryGame game)
    {
        Key = key;
        _game = game;
        _numbersToPickText = game.NumbersPerTicket.ToString(CultureInfo.InvariantCulture);
    }

    public string Key { get; }
    public string GameName => _game.Name;

    public string GameHint =>
        $"{_game.NumbersPerTicket} from {_game.PoolSize}" +
        (_game.BonusKind == BonusKind.Separate ? $" + {_game.BonusLabel.ToLowerInvariant()}" : string.Empty);

    public int MinNumbers => _game.NumbersPerTicket;
    public int MaxNumbers => _game.PoolSize;
    public string RangeHint => $"{MinNumbers}–{MaxNumbers} numbers";

    /// <summary>How many main numbers the generated ticket should contain.</summary>
    public string NumbersToPickText
    {
        get => _numbersToPickText;
        set => SetProperty(ref _numbersToPickText, value);
    }

    public ObservableCollection<TicketBallViewModel> TicketBalls { get; } = new();

    public string SummaryText
    {
        get => _summaryText;
        private set => SetProperty(ref _summaryText, value);
    }

    public bool UseRecentWeighting
    {
        get => _useRecentWeighting;
        private set => SetProperty(ref _useRecentWeighting, value);
    }

    public string WeightingToggleText => UseRecentWeighting ? "Recent weighting: On" : "Recent weighting: Off";

    public double LatestAcceptRate
    {
        get => _latestAcceptRate;
        private set => SetProperty(ref _latestAcceptRate, value);
    }

    public double PreviousAcceptRate
    {
        get => _previousAcceptRate;
        private set => SetProperty(ref _previousAcceptRate, value);
    }

    public string LatestRateText => LatestAcceptRate == 0 ? "Latest: ignore" : "Latest: 50%";
    public string PreviousRateText => PreviousAcceptRate == 0.5 ? "Previous: 50%" : "Previous: 25%";

    public bool HasRecent => _recent is not null;
    public bool CanToggleRates => UseRecentWeighting && HasRecent && !IsLoadingRecent;

    public bool IsLoadingRecent
    {
        get => _isLoadingRecent;
        private set
        {
            if (!SetProperty(ref _isLoadingRecent, value))
                return;

            OnPropertyChanged(nameof(CanToggleRates));
        }
    }

    public string RecentStatusText
    {
        get => _recentStatusText;
        private set => SetProperty(ref _recentStatusText, value);
    }

    public string LatestNumbersText
    {
        get => _latestNumbersText;
        private set => SetProperty(ref _latestNumbersText, value);
    }

    public string PreviousNumbersText
    {
        get => _previousNumbersText;
        private set => SetProperty(ref _previousNumbersText, value);
    }

    public string RecentDetailsText =>
        !UseRecentWeighting || _recent is null
            ? string.Empty
            : LatestNumbersText + Environment.NewLine + PreviousNumbersText;

    /// <summary>
    /// Manual fallback when The Lott blocks the automatic fetch. Format:
    /// latest numbers, then '|', then previous week's numbers.
    /// </summary>
    public string RecentNumbersInputText
    {
        get => _recentNumbersInputText;
        set => SetProperty(ref _recentNumbersInputText, value);
    }

    public void Generate()
    {
        int count = ParseCount();
        double[] weights = BuildWeights();

        int[] numbers = PickWeighted(count, weights);

        TicketBalls.Clear();
        foreach (int number in numbers)
            TicketBalls.Add(new TicketBallViewModel(number.ToString(Au)));

        if (_game.BonusKind == BonusKind.Separate)
        {
            int powerball = Random.Shared.Next(1, _game.BonusPoolSize + 1);
            TicketBalls.Add(new TicketBallViewModel(powerball.ToString(Au), IsBonus: true));
        }

        long games = LotteryGame.Combinations(count, _game.NumbersPerTicket);
        decimal cost = games * _game.TicketPrice;
        string kind = count == _game.NumbersPerTicket ? "Standard" : $"System {count}";
        string gameLabel = games == 1 ? "game" : "games";
        string weighted = UseRecentWeighting && HasRecent ? " · weighted" : string.Empty;

        SummaryText = $"{kind} · {games.ToString("N0", Au)} {gameLabel} · {cost.ToString("C2", Au)}{weighted}";
    }

    public void Increase()
    {
        int count = Math.Min(MaxNumbers, ParseCount() + 1);
        NumbersToPickText = count.ToString(CultureInfo.InvariantCulture);
    }

    public void Decrease()
    {
        int count = Math.Max(MinNumbers, ParseCount() - 1);
        NumbersToPickText = count.ToString(CultureInfo.InvariantCulture);
    }

    public void ToggleWeighting()
    {
        UseRecentWeighting = !UseRecentWeighting;
        OnPropertyChanged(nameof(WeightingToggleText));
        OnPropertyChanged(nameof(CanToggleRates));
        OnPropertyChanged(nameof(RecentDetailsText));

        if (UseRecentWeighting && !HasRecent && !IsLoadingRecent)
            _ = RefreshRecentAsync();
    }

    public void ToggleLatestRate()
    {
        LatestAcceptRate = LatestAcceptRate == 0 ? 0.5 : 0;
        OnPropertyChanged(nameof(LatestRateText));
    }

    public void TogglePreviousRate()
    {
        PreviousAcceptRate = PreviousAcceptRate == 0.5 ? 0.25 : 0.5;
        OnPropertyChanged(nameof(PreviousRateText));
    }

    public async Task RefreshRecentAsync()
    {
        if (IsLoadingRecent)
            return;

        IsLoadingRecent = true;
        RecentStatusText = $"Fetching latest {GameName} results…";

        try
        {
            RecentDraws recent = await LottoResultsService.Instance.FetchRecentAsync(Key);
            _recent = recent;

            LatestNumbersText = FormatDraw("Latest", recent.LatestDrawNumber, recent.LatestDrawDate,
                recent.LatestPrimary, recent.LatestSecondary);
            PreviousNumbersText = recent.PreviousPrimary.Length == 0
                ? "Previous draw: not available"
                : FormatDraw("Previous", recent.PreviousDrawNumber, recent.PreviousDrawDate,
                    recent.PreviousPrimary, recent.PreviousSecondary);

            RecentStatusText = $"Loaded {GameName} draws {recent.PreviousDrawNumber} and {recent.LatestDrawNumber}.";
            OnPropertyChanged(nameof(HasRecent));
            OnPropertyChanged(nameof(RecentDetailsText));
        }
        catch (Exception ex)
        {
            RecentStatusText = $"The Lott blocked the fetch — enter the numbers below. ({ex.Message})";
        }
        finally
        {
            IsLoadingRecent = false;
        }
    }

    /// <summary>Uses numbers entered manually when the site cannot be fetched.</summary>
    public void ApplyManualRecent()
    {
        string[] parts = RecentNumbersInputText.Split('|');
        int[] latest = ParseNumbers(parts.Length > 0 ? parts[0] : string.Empty);
        int[] previous = parts.Length > 1 ? ParseNumbers(parts[1]) : Array.Empty<int>();

        if (latest.Length < _game.NumbersPerTicket)
        {
            RecentStatusText = "Enter at least the latest draw's winning numbers before '|'.";
            return;
        }

        int split = Math.Min(_game.NumbersPerTicket, latest.Length);
        int[] latestPrimary = latest[..split];
        int[] latestBonus = latest[split..];
        int[] previousPrimary = previous.Length <= _game.NumbersPerTicket
            ? previous
            : previous[.._game.NumbersPerTicket];
        int[] previousBonus = previous.Length > _game.NumbersPerTicket
            ? previous[_game.NumbersPerTicket..]
            : Array.Empty<int>();

        _recent = new RecentDraws(latestPrimary, latestBonus, previousPrimary, previousBonus, 0, 0, default, default);

        LatestNumbersText = $"Latest: {string.Join(" ", latestPrimary)}" +
                            (latestBonus.Length > 0 ? " + " + string.Join(" ", latestBonus) : string.Empty);
        PreviousNumbersText = previous.Length == 0
            ? "Previous: not entered"
            : $"Previous: {string.Join(" ", previousPrimary)}" +
              (previousBonus.Length > 0 ? " + " + string.Join(" ", previousBonus) : string.Empty);

        if (!UseRecentWeighting)
            ToggleWeighting();

        RecentStatusText = "Using manually entered recent numbers.";
        OnPropertyChanged(nameof(HasRecent));
        OnPropertyChanged(nameof(RecentDetailsText));
    }

    private static int[] ParseNumbers(string text) =>
        text.Split(new[] { ' ', ',', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(part => int.TryParse(part, out int value) ? value : 0)
            .Where(value => value > 0)
            .Order()
            .ToArray();

    private static string FormatDraw(string label, int drawNumber, DateTime date, int[] primary, int[] secondary)
    {
        string main = string.Join(" ", primary);
        string bonus = secondary.Length > 0 ? " + " + string.Join(" ", secondary) : string.Empty;
        return $"{label} #{drawNumber} ({date:dd MMM}): {main}{bonus}";
    }

    private double[] BuildWeights()
    {
        var weights = new double[_game.PoolSize];
        Array.Fill(weights, 1.0);

        if (!UseRecentWeighting || _recent is null)
            return weights;

        foreach (int number in _recent.Latest)
            if (number >= 1 && number <= weights.Length)
                weights[number - 1] = LatestAcceptRate;

        foreach (int number in _recent.Previous)
            if (number >= 1 && number <= weights.Length)
                weights[number - 1] = Math.Min(weights[number - 1], PreviousAcceptRate);

        return weights;
    }

    private int[] PickWeighted(int count, double[] weights)
    {
        var candidates = new List<(int Number, double Weight)>();
        for (int i = 0; i < weights.Length; i++)
            if (weights[i] > 0)
                candidates.Add((i + 1, weights[i]));

        // If a very large system ticket needs the low/zero-weight numbers too, give
        // them a tiny chance so the ticket can still be filled.
        if (candidates.Count < count)
            for (int i = 0; i < weights.Length; i++)
                if (weights[i] == 0)
                    candidates.Add((i + 1, 0.001));

        var picked = new List<int>(count);
        for (int k = 0; k < count; k++)
        {
            double total = candidates.Sum(candidate => candidate.Weight);
            double roll = Random.Shared.NextDouble() * total;
            double cumulative = 0;
            int index = candidates.Count - 1;

            for (int i = 0; i < candidates.Count; i++)
            {
                cumulative += candidates[i].Weight;
                if (roll < cumulative)
                {
                    index = i;
                    break;
                }
            }

            picked.Add(candidates[index].Number);
            candidates.RemoveAt(index);
        }

        return picked.Order().ToArray();
    }

    private int ParseCount()
    {
        if (!int.TryParse(NumbersToPickText, NumberStyles.Integer, CultureInfo.InvariantCulture, out int count))
            count = MinNumbers;

        count = Math.Clamp(count, MinNumbers, MaxNumbers);
        NumbersToPickText = count.ToString(CultureInfo.InvariantCulture);
        return count;
    }
}
