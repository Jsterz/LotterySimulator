using System.Globalization;
using LotterySimulator.Models;

namespace LotterySimulator.ViewModels;

/// <summary>One row in the prize division table.</summary>
public sealed class TierRowViewModel : ObservableObject
{
    private static readonly CultureInfo Au = CultureInfo.GetCultureInfo("en-AU");

    private long _count;
    private int _prizePerWinner;
    private bool _hasDraw;

    public TierRowViewModel(PrizeDivision division, long oddsOneIn)
    {
        Division = division.Number;
        MatchText = division.MatchDescription;
        OddsText = $"1 in {oddsOneIn.ToString("N0", Au)}";
    }

    public int Division { get; }
    public string DivisionText => $"Division {Division}";
    public string MatchText { get; }
    public string OddsText { get; }

    public long Count
    {
        get => _count;
        set
        {
            if (!SetProperty(ref _count, value))
                return;

            OnPropertyChanged(nameof(CountText));
            OnPropertyChanged(nameof(PayoutText));
            OnPropertyChanged(nameof(IsJackpotWinner));
        }
    }

    public int PrizePerWinner
    {
        get => _prizePerWinner;
        set
        {
            if (SetProperty(ref _prizePerWinner, value))
                OnPropertyChanged(nameof(PrizeText));
        }
    }

    public bool HasDraw
    {
        get => _hasDraw;
        set
        {
            if (!SetProperty(ref _hasDraw, value))
                return;

            OnPropertyChanged(nameof(PrizeText));
            OnPropertyChanged(nameof(PayoutText));
        }
    }

    public string CountText => Count.ToString("N0", Au);
    public string PrizeText => HasDraw ? PrizePerWinner.ToString("C0", Au) : "-";
    public string PayoutText => HasDraw ? (Count * PrizePerWinner).ToString("C0", Au) : "-";
    public long TotalPayout => Count * PrizePerWinner;
    public bool IsJackpotWinner => Division == 1 && Count > 0;
}
