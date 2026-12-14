using System.Diagnostics;
using System.Numerics;
using LotterySimulator.Models;

namespace LotterySimulator.Simulation;

/// <summary>
/// Draws the winning numbers, then continuously generates random tickets on a
/// background thread, tallying winners per division. Stops when a Division 1
/// ticket is generated or when the caller asks it to stop.
/// </summary>
public sealed class SimulationEngine
{
    private readonly LotteryGame _game;
    private readonly int[,] _divisionLookup;
    private readonly object _gate = new();
    private readonly long[] _divisionCounts;
    private readonly Stopwatch _stopwatch = new();

    private CancellationTokenSource? _cts;
    private Task? _worker;
    private long _ticketsGenerated;
    private long _jackpotTicketNumber;
    private bool _jackpotHit;
    private TimeSpan _finalElapsed;

    /// <summary>
    /// Creates an engine for one simulation. When <paramref name="draw"/> is supplied it is
    /// used as the winning result (manual entry); otherwise a random draw is generated.
    /// </summary>
    public SimulationEngine(LotteryGame game, LotteryDraw? draw = null, int? division1Prize = null)
    {
        _game = game;
        _divisionCounts = new long[game.Divisions.Count];
        _divisionLookup = BuildDivisionLookup(game);
        Draw = draw ?? LotteryDraw.Create(game, Random.Shared, division1Prize);
    }

    public LotteryDraw Draw { get; }

    /// <summary>Starts the simulation. A rate of 0 (or infinity) means run flat out.</summary>
    public void Start(double ticketsPerSecond)
    {
        lock (_gate)
        {
            if (_worker is { IsCompleted: false })
                return;

            _cts?.Dispose();
            _cts = new CancellationTokenSource();
            _ticketsGenerated = 0;
            _jackpotTicketNumber = 0;
            _jackpotHit = false;
            _finalElapsed = TimeSpan.Zero;
            Array.Clear(_divisionCounts);
            _stopwatch.Restart();

            var token = _cts.Token;
            _worker = Task.Factory.StartNew(
                () => Run(token, ticketsPerSecond),
                token,
                TaskCreationOptions.LongRunning,
                TaskScheduler.Default);
        }
    }

    public void Stop()
    {
        CancellationTokenSource? cts;
        lock (_gate)
        {
            if (_worker is null or { IsCompleted: true })
                return;
            cts = _cts;
        }

        cts?.Cancel();
    }

    public SimulationSnapshot GetSnapshot()
    {
        lock (_gate)
        {
            bool running = _worker is { IsCompleted: false };

            SimulationStopReason reason = running
                ? SimulationStopReason.Running
                : _jackpotHit
                    ? SimulationStopReason.JackpotWon
                    : _worker is null
                        ? SimulationStopReason.Idle
                        : SimulationStopReason.UserStopped;

            return new SimulationSnapshot(
                _ticketsGenerated,
                running ? _stopwatch.Elapsed : _finalElapsed,
                (long[])_divisionCounts.Clone(),
                reason,
                _jackpotTicketNumber);
        }
    }

    private void Run(CancellationToken token, double ticketsPerSecond)
    {
        var random = new Random();
        ulong winningMask = Draw.WinningMask;
        ulong bonusMask = Draw.BonusMask;
        int separateBonus = Draw.SeparateBonusNumber;
        BonusKind bonusKind = _game.BonusKind;
        int bonusPoolSize = _game.BonusPoolSize;
        int poolSize = _game.PoolSize;
        int numbersPerTicket = _game.NumbersPerTicket;
        int divisionCount = _game.Divisions.Count;

        var pool = new int[poolSize];
        var batchCounts = new long[divisionCount];

        bool throttled = double.IsFinite(ticketsPerSecond) && ticketsPerSecond > 0;
        int batchSize = throttled
            ? Math.Clamp((int)(ticketsPerSecond / 50), 1, 50_000)
            : 50_000;

        var throttleClock = Stopwatch.StartNew();
        long total = 0;
        bool jackpot = false;
        long jackpotNumber = 0;

        try
        {
            while (!token.IsCancellationRequested)
            {
                Array.Clear(batchCounts);
                int produced = 0;

                for (int i = 0; i < batchSize; i++)
                {
                    for (int k = 0; k < poolSize; k++)
                        pool[k] = k + 1;

                    ulong ticketMask = 0;
                    for (int k = 0; k < numbersPerTicket; k++)
                    {
                        int j = random.Next(k, poolSize);
                        (pool[k], pool[j]) = (pool[j], pool[k]);
                        ticketMask |= 1UL << pool[k];
                    }

                    int mainMatches = BitOperations.PopCount(ticketMask & winningMask);
                    int bonusMatches = bonusKind switch
                    {
                        BonusKind.Supplementary => BitOperations.PopCount(ticketMask & bonusMask),
                        BonusKind.Separate => random.Next(1, bonusPoolSize + 1) == separateBonus ? 1 : 0,
                        _ => 0,
                    };

                    int division = _divisionLookup[mainMatches, bonusMatches];

                    produced++;
                    if (division <= 0)
                        continue;

                    batchCounts[division - 1]++;
                    if (division == 1)
                    {
                        jackpot = true;
                        jackpotNumber = total + produced;
                        break;
                    }
                }

                total += produced;

                lock (_gate)
                {
                    _ticketsGenerated = total;
                    for (int d = 0; d < divisionCount; d++)
                        _divisionCounts[d] += batchCounts[d];

                    if (jackpot)
                    {
                        _jackpotHit = true;
                        _jackpotTicketNumber = jackpotNumber;
                    }
                }

                if (jackpot)
                    break;

                if (throttled)
                {
                    double expectedSeconds = total / ticketsPerSecond;
                    double aheadSeconds = expectedSeconds - throttleClock.Elapsed.TotalSeconds;
                    if (aheadSeconds > 0.002)
                        Thread.Sleep((int)Math.Min(aheadSeconds * 1000, 200));
                }
            }
        }
        finally
        {
            lock (_gate)
            {
                _stopwatch.Stop();
                _finalElapsed = _stopwatch.Elapsed;
            }
        }
    }

    private static int[,] BuildDivisionLookup(LotteryGame game)
    {
        var lookup = new int[game.NumbersPerTicket + 1, game.MaxBonusMatches + 1];

        for (int main = 0; main <= game.NumbersPerTicket; main++)
        {
            for (int bonus = 0; bonus <= game.MaxBonusMatches; bonus++)
            {
                var division = game.Divisions.FirstOrDefault(d =>
                    d.MainMatches == main &&
                    bonus >= d.MinBonusMatches &&
                    bonus <= d.MaxBonusMatches);

                if (division is not null)
                    lookup[main, bonus] = division.Number;
            }
        }

        return lookup;
    }
}
