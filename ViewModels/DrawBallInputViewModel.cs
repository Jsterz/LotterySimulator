namespace LotterySimulator.ViewModels;

/// <summary>One editable ball in the manual winning-numbers entry.</summary>
public sealed class DrawBallInputViewModel : ObservableObject
{
    private string _text = string.Empty;

    public string Text
    {
        get => _text;
        set => SetProperty(ref _text, value);
    }
}
