using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Media;
using System.Windows.Threading;
using LotterySimulator.Games;
using LotterySimulator.Models;
using LotterySimulator.Simulation;

namespace LotterySimulator.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private static readonly CultureInfo Au = CultureInfo.GetCultureInfo("en-AU");
    private static readonly Brush IdleBrush = BrushFrom("#94A3B8");
    private static readonly Brush RunningBrush = BrushFrom("#F5C451");
    private static readonly Brush WonBrush = BrushFrom("#34D399");
    private static readonly Brush LostBrush = BrushFrom("#F87171");
    private static readonly Brush SupplementaryBrush = BrushFrom("#3B82F6");
    private static readonly Brush PowerballBrush = BrushFrom("#E11D48");

    private readonly DispatcherTimer _timer;
    private readonly Dictionary<string, int> _division1Overrides = new();
    private LotteryGame _game;
    private string _gameKey = "TattsLotto";
    private SimulationEngine? _engine;

    private bool _isRunning;
    private string _ticketsText = "0";
    private string _progressDetailText = "0 tickets/s · 0.0s";
    private string _totalSpendText = "$0";
    private string _totalPayoutText = "$0";
    private string _netResultText = "$0";
    private Brush _netBrush = IdleBrush;
    private string _tierSummaryText = "No tickets played yet";
    private string _division1PrizeText = "Auto";
    private string _statusText = "Ready — press Simulate to draw the winning numbers.";
    private Brush _statusBrush = IdleBrush;

    public MainViewModel()
    {
        _game = GameCatalog.Create(_gameKey);
        Tiers = new ObservableCollection<TierRowViewModel>();
        TicketGenerators = new ObservableCollection<TicketGeneratorViewModel>(
            GameCatalog.Games.Select(game => new TicketGeneratorViewModel(game.Key, game.Create())));
        RebuildTiers();
        ResetBalls();
        ResetManualBalls();

        _timer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromMilliseconds(100),
        };
        _timer.Tick += OnTick;
    }

    public string WindowTitle => $"Australian Lottery Simulator — {_game.Name}";
    public string GameName => _game.Name;
    public string GameSubtitle => _game.Subtitle;
    public string BonusLabel => _game.BonusLabel;
    public Brush BonusBrush => _game.BonusKind == BonusKind.Separate ? PowerballBrush : SupplementaryBrush;

    public string DrawInfoText => _game.BonusKind switch
    {
        BonusKind.Supplementary =>
            $"{_game.NumbersDrawn} balls drawn · first {_game.NumbersPerTicket} winning · last {_game.BonusCount} supplementary",
        BonusKind.Separate =>
            $"{_game.NumbersPerTicket} numbers + 1 {_game.BonusLabel.ToLowerInvariant()} · separate draw",
        _ => $"{_game.NumbersPerTicket} numbers drawn",
    };

    public string FooterText =>
        $"Prize amounts are typical simulated values{(_division1Overrides.ContainsKey(_gameKey) ? " (except your Division 1 prize)" : "")}. " +
        $"Overall odds of winning any prize: 1 in {_game.OverallOddsOneIn.ToString("N0", Au)}. " +
        "The simulation stops automatically on a Division 1 win.";

    public ObservableCollection<TierRowViewModel> Tiers { get; }
    public ObservableCollection<TicketGeneratorViewModel> TicketGenerators { get; }

    /// <summary>Ticket generator for the game currently selected in the simulator.</summary>
    public TicketGeneratorViewModel SelectedTicketGenerator =>
        TicketGenerators.First(game => game.Key == _gameKey);

    public ObservableCollection<string> WinningBalls { get; } = new();
    public ObservableCollection<string> BonusBalls { get; } = new();

    /// <summary>Editable balls for manually entering the main winning numbers.</summary>
    public ObservableCollection<DrawBallInputViewModel> ManualWinningBalls { get; } = new();

    /// <summary>Editable balls for manually entering supplementary/Powerball numbers.</summary>
    public ObservableCollection<DrawBallInputViewModel> ManualBonusBalls { get; } = new();

    public bool IsRunning
    {
        get => _isRunning;
        private set
        {
            if (!SetProperty(ref _isRunning, value))
                return;

            OnPropertyChanged(nameof(ActionText));
        }
    }

    /// <summary>Label of the single action button: start when idle, stop when running.</summary>
    public string ActionText => IsRunning ? "■  Stop" : "▶  Simulate";

    public string TicketPriceText => _game.TicketPrice.ToString("C2", Au);

    /// <summary>
    /// User-entered Division 1 prize. "Auto" (or blank) uses the simulated random amount;
    /// any other value is the actual advertised jackpot for the selected game.
    /// </summary>
    public string Division1PrizeText
    {
        get => _division1PrizeText;
        set => SetProperty(ref _division1PrizeText, value);
    }

    public string ManualDrawHint =>
        $"Main: {_game.NumbersPerTicket} from 1–{_game.PoolSize}" +
        (_game.BonusKind switch
        {
            BonusKind.Supplementary => $" · {_game.BonusCount} supplementary from 1–{_game.PoolSize}",
            BonusKind.Separate => $" · {_game.BonusLabel.ToLowerInvariant()} 1–{_game.BonusPoolSize}",
            _ => string.Empty,
        }) +
        " · fill every ball, or leave them all blank to draw randomly.";

    public string BonusNumbersHint => _game.BonusKind switch
    {
        BonusKind.Supplementary =>
            $"Enter {_game.BonusCount} supplementary numbers (1–{_game.PoolSize}) that are not main numbers. Leave blank to draw randomly.",
        BonusKind.Separate =>
            $"Enter the {_game.BonusLabel.ToLowerInvariant()} (1–{_game.BonusPoolSize}). Leave blank to draw randomly.",
        _ => "This game has no bonus numbers.",
    };

    public string TicketsText { get => _ticketsText; private set => SetProperty(ref _ticketsText, value); }
    public string ProgressDetailText { get => _progressDetailText; private set => SetProperty(ref _progressDetailText, value); }
    public string TotalSpendText { get => _totalSpendText; private set => SetProperty(ref _totalSpendText, value); }
    public string TotalPayoutText { get => _totalPayoutText; private set => SetProperty(ref _totalPayoutText, value); }
    public string NetResultText { get => _netResultText; private set => SetProperty(ref _netResultText, value); }
    public Brush NetBrush { get => _netBrush; private set => SetProperty(ref _netBrush, value); }
    public string TierSummaryText { get => _tierSummaryText; private set => SetProperty(ref _tierSummaryText, value); }
    public string StatusText { get => _statusText; private set => SetProperty(ref _statusText, value); }
    public Brush StatusBrush { get => _statusBrush; private set => SetProperty(ref _statusBrush, value); }

    public void SelectGame(string key)
    {
        if (key == _gameKey)
            return;

        if (IsRunning)
        {
            _engine?.Stop();
            _timer.Stop();
            IsRunning = false;
        }

        _engine = null;
        _gameKey = key;
        _game = GameCatalog.Create(key);
        RebuildTiers();
        ResetBalls();
        ResetStats();

        // Number ranges and bonus counts differ between games, so start with a clean manual draw.
        ResetManualBalls();
        Division1PrizeText = _division1Overrides.TryGetValue(key, out int overridePrize)
            ? FormatMoney(overridePrize)
            : "Auto";
        SetStatus($"Ready — {_game.Name} selected. Press Simulate to draw the winning numbers.", IdleBrush);

        OnPropertyChanged(nameof(WindowTitle));
        OnPropertyChanged(nameof(GameName));
        OnPropertyChanged(nameof(GameSubtitle));
        OnPropertyChanged(nameof(TicketPriceText));
        OnPropertyChanged(nameof(BonusLabel));
        OnPropertyChanged(nameof(BonusBrush));
        OnPropertyChanged(nameof(DrawInfoText));
        OnPropertyChanged(nameof(ManualDrawHint));
        OnPropertyChanged(nameof(BonusNumbersHint));
        OnPropertyChanged(nameof(FooterText));
        OnPropertyChanged(nameof(SelectedTicketGenerator));
    }

    public void Start()
    {
        if (IsRunning)
            return;

        LotteryDraw? manualDraw = null;
        if (HasManualDrawInput)
        {
            if (!TryBuildManualDraw(out manualDraw, out string error))
            {
                SetStatus(error, LostBrush);
                return;
            }
        }

        _engine = new SimulationEngine(_game, manualDraw, GetDivision1Override());
        ApplyDraw(_engine.Draw);

        ResetStats();
        TierSummaryText = "0 winning tickets · $0 total payout";
        SetStatus(
            manualDraw is null
                ? "Simulating — generating random tickets…"
                : "Simulating — using your winning numbers…",
            RunningBrush);

        IsRunning = true;
        _timer.Start();
        _engine.Start(0);
    }

    public void Stop()
    {
        if (!IsRunning || _engine is null)
            return;

        SetStatus("Stopping…", IdleBrush);
        _engine.Stop();
    }

    /// <summary>Pins the Division 1 prize to the entered amount for the selected game.</summary>
    public void SetDivision1Prize()
    {
        string input = Division1PrizeText?.Trim() ?? string.Empty;

        if (input.Length == 0 || input.Equals("Auto", StringComparison.OrdinalIgnoreCase))
        {
            ResetDivision1Prize();
            return;
        }

        if (!TryParsePrize(input, out int prize))
        {
            SetStatus("Invalid prize — enter a dollar amount (e.g. 6000000 or $6,000,000).", LostBrush);
            return;
        }

        _division1Overrides[_gameKey] = prize;
        Division1PrizeText = FormatMoney(prize);

        if (Tiers.Count > 0)
            Tiers[0].PrizePerWinner = prize;

        RefreshResults();
        OnPropertyChanged(nameof(FooterText));
        SetStatus($"Division 1 prize set to {FormatMoney(prize)} for {_game.Name}.", WonBrush);
    }

    /// <summary>Returns Division 1 to a randomly simulated prize for the selected game.</summary>
    public void ResetDivision1Prize()
    {
        _division1Overrides.Remove(_gameKey);
        Division1PrizeText = "Auto";

        if (Tiers.Count > 0)
        {
            PrizeDivision division = _game.Divisions[0];
            Tiers[0].PrizePerWinner = Random.Shared.Next(division.MinPrize, division.MaxPrize + 1);
        }

        RefreshResults();
        OnPropertyChanged(nameof(FooterText));
        SetStatus($"Division 1 prize is back to a simulated random amount for {_game.Name}.", IdleBrush);
    }

    /// <summary>Fills the manual draw fields with a freshly generated random result.</summary>
    public void GenerateRandomDraw()
    {
        if (IsRunning)
        {
            SetStatus("Stop the simulation before changing the winning numbers.", LostBrush);
            return;
        }

        LotteryDraw draw = LotteryDraw.Create(_game, Random.Shared, GetDivision1Override());
        FillManualBalls(draw);

        SetStatus("Random winning numbers generated — press Simulate to use them, or Clear to draw automatically.", IdleBrush);
    }

    /// <summary>Clears the manual draw so the next simulation generates its own numbers.</summary>
    public void ClearManualDraw()
    {
        if (IsRunning)
        {
            SetStatus("Stop the simulation before changing the winning numbers.", LostBrush);
            return;
        }

        foreach (DrawBallInputViewModel ball in ManualWinningBalls)
            ball.Text = string.Empty;

        foreach (DrawBallInputViewModel ball in ManualBonusBalls)
            ball.Text = string.Empty;

        SetStatus("Winning numbers cleared — Simulate will draw them randomly.", IdleBrush);
    }

    public void Shutdown()
    {
        _timer.Stop();
        _engine?.Stop();
    }

    private void OnTick(object? sender, EventArgs e)
    {
        if (_engine is null)
            return;

        SimulationSnapshot snapshot = _engine.GetSnapshot();
        ApplySnapshot(snapshot);

        if (snapshot.StopReason == SimulationStopReason.Running)
            return;

        _timer.Stop();
        IsRunning = false;

        if (snapshot.StopReason == SimulationStopReason.JackpotWon)
        {
            SetStatus(
                $"Division 1 hit! Ticket #{snapshot.JackpotTicketNumber.ToString("N0", Au)} matched all required numbers.",
                WonBrush);
        }
        else
        {
            SetStatus($"Stopped after {snapshot.TicketsGenerated.ToString("N0", Au)} tickets.", IdleBrush);
        }
    }

    private void ApplySnapshot(SimulationSnapshot snapshot)
    {
        TicketsText = snapshot.TicketsGenerated.ToString("N0", Au);

        double seconds = snapshot.Elapsed.TotalSeconds;
        string rate = seconds > 0.05
            ? $"{(snapshot.TicketsGenerated / seconds).ToString("N0", Au)} tickets/s"
            : "0 tickets/s";
        ProgressDetailText = $"{rate} · {FormatElapsed(snapshot.Elapsed)}";

        long totalPayout = 0;
        long winningTickets = 0;

        for (int i = 0; i < Tiers.Count; i++)
        {
            long count = snapshot.DivisionCounts[i];
            Tiers[i].Count = count;
            totalPayout += count * Tiers[i].PrizePerWinner;
            winningTickets += count;
        }

        decimal totalSpend = snapshot.TicketsGenerated * _game.TicketPrice;
        decimal net = totalPayout - totalSpend;

        TotalSpendText = FormatMoney(totalSpend);
        TotalPayoutText = FormatMoney(totalPayout);
        NetResultText = net > 0 ? "+" + FormatMoney(net) : FormatMoney(net);
        NetBrush = net > 0 ? WonBrush : net < 0 ? LostBrush : IdleBrush;

        TierSummaryText =
            $"{winningTickets.ToString("N0", Au)} winning tickets · {FormatMoney(totalPayout)} total payout";
    }

    private void RebuildTiers()
    {
        Tiers.Clear();
        for (int i = 0; i < _game.Divisions.Count; i++)
            Tiers.Add(new TierRowViewModel(_game.Divisions[i], _game.OddsOneIn(i)));
    }

    private void ResetBalls()
    {
        WinningBalls.Clear();
        for (int i = 0; i < _game.NumbersPerTicket; i++)
            WinningBalls.Add("?");

        BonusBalls.Clear();
        for (int i = 0; i < _game.BonusCount; i++)
            BonusBalls.Add("?");
    }

    private void ResetManualBalls()
    {
        ManualWinningBalls.Clear();
        for (int i = 0; i < _game.NumbersPerTicket; i++)
            ManualWinningBalls.Add(new DrawBallInputViewModel());

        ManualBonusBalls.Clear();
        for (int i = 0; i < _game.BonusCount; i++)
            ManualBonusBalls.Add(new DrawBallInputViewModel());
    }

    private void FillManualBalls(LotteryDraw draw)
    {
        for (int i = 0; i < ManualWinningBalls.Count && i < draw.WinningNumbers.Count; i++)
            ManualWinningBalls[i].Text = draw.WinningNumbers[i].ToString(CultureInfo.InvariantCulture);

        for (int i = 0; i < ManualBonusBalls.Count && i < draw.BonusNumbers.Count; i++)
            ManualBonusBalls[i].Text = draw.BonusNumbers[i].ToString(CultureInfo.InvariantCulture);
    }

    private void ResetStats()
    {
        TicketsText = "0";
        ProgressDetailText = "0 tickets/s · 0.0s";
        TotalSpendText = "$0";
        TotalPayoutText = "$0";
        NetResultText = "$0";
        NetBrush = IdleBrush;
        TierSummaryText = "No tickets played yet";
    }

    private void ApplyDraw(LotteryDraw draw)
    {
        WinningBalls.Clear();
        foreach (int number in draw.WinningNumbers)
            WinningBalls.Add(number.ToString());

        BonusBalls.Clear();
        foreach (int number in draw.BonusNumbers)
            BonusBalls.Add(number.ToString());

        for (int i = 0; i < Tiers.Count; i++)
        {
            Tiers[i].PrizePerWinner = draw.PrizeAmounts[i];
            Tiers[i].HasDraw = true;
            Tiers[i].Count = 0;
        }
    }

    private void SetStatus(string text, Brush brush)
    {
        StatusText = text;
        StatusBrush = brush;
    }

    private int? GetDivision1Override() =>
        _division1Overrides.TryGetValue(_gameKey, out int prize) ? prize : null;

    private bool HasManualDrawInput =>
        ManualWinningBalls.Any(ball => !string.IsNullOrWhiteSpace(ball.Text)) ||
        ManualBonusBalls.Any(ball => !string.IsNullOrWhiteSpace(ball.Text));

    private bool TryBuildManualDraw(out LotteryDraw? draw, out string error)
    {
        draw = null;
        error = string.Empty;

        if (!TryReadBallNumbers(ManualWinningBalls, out int[] winning))
        {
            error = "Fill every main winning ball with a number, or clear them all to draw randomly.";
            return false;
        }

        if (!TryReadBallNumbers(ManualBonusBalls, out int[] bonus))
        {
            error = $"Fill every {_game.BonusLabel.ToLowerInvariant()} ball with a number, or clear them all to draw randomly.";
            return false;
        }

        try
        {
            draw = LotteryDraw.CreateManual(_game, Random.Shared, winning, bonus, GetDivision1Override());
            return true;
        }
        catch (ArgumentException ex)
        {
            error = ex.Message;
            return false;
        }
    }

    private static bool TryReadBallNumbers(IEnumerable<DrawBallInputViewModel> balls, out int[] numbers)
    {
        var parsed = new List<int>();

        foreach (DrawBallInputViewModel ball in balls)
        {
            string text = ball.Text?.Trim() ?? string.Empty;
            if (text.Length == 0 ||
                !int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value))
            {
                numbers = Array.Empty<int>();
                return false;
            }

            parsed.Add(value);
        }

        numbers = parsed.ToArray();
        return true;
    }

    private void RefreshResults()
    {
        if (_engine is not null)
            ApplySnapshot(_engine.GetSnapshot());
    }

    private static bool TryParsePrize(string text, out int prize)
    {
        prize = 0;
        string cleaned = text.Replace("$", "").Replace(",", "").Replace(" ", "");
        bool millions = cleaned.EndsWith("m", StringComparison.OrdinalIgnoreCase);
        if (millions)
            cleaned = cleaned[..^1];

        if (!decimal.TryParse(cleaned, NumberStyles.Number, Au, out decimal value) || value <= 0)
            return false;

        if (millions)
            value *= 1_000_000m;

        if (value > 1_000_000_000m || value != decimal.Truncate(value))
            return false;

        prize = (int)value;
        return true;
    }

    private static string FormatMoney(decimal amount) => amount.ToString("C0", Au);

    private static string FormatElapsed(TimeSpan elapsed) =>
        elapsed.TotalSeconds < 1
            ? $"{elapsed.TotalSeconds:0.0}s"
            : $"{(int)elapsed.TotalHours:00}:{elapsed.Minutes:00}:{elapsed.Seconds:00}";

    private static Brush BrushFrom(string hex)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        brush.Freeze();
        return brush;
    }
}
