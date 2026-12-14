using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using LotterySimulator.ViewModels;

namespace LotterySimulator;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel = new();

    public MainWindow()
    {
        InitializeComponent();
        DataContext = _viewModel;
    }

    private void PrimaryAction_Click(object sender, RoutedEventArgs e)
    {
        if (_viewModel.IsRunning)
            _viewModel.Stop();
        else
            _viewModel.Start();
    }

    private void RandomDraw_Click(object sender, RoutedEventArgs e) =>
        _viewModel.GenerateRandomDraw();

    private void ClearDraw_Click(object sender, RoutedEventArgs e) =>
        _viewModel.ClearManualDraw();

    private void BallInput_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (sender is TextBox textBox)
            textBox.SelectAll();
    }

    private void Game_Checked(object sender, RoutedEventArgs e)
    {
        if (sender is RadioButton { Tag: string key })
            _viewModel.SelectGame(key);
    }

    private void GenerateTicket_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: TicketGeneratorViewModel generator })
            generator.Generate();
    }

    private void IncreaseTicketNumbers_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: TicketGeneratorViewModel generator })
            generator.Increase();
    }

    private void DecreaseTicketNumbers_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: TicketGeneratorViewModel generator })
            generator.Decrease();
    }

    private void ToggleTicketWeighting_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: TicketGeneratorViewModel generator })
            generator.ToggleWeighting();
    }

    private void ToggleLatestRate_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: TicketGeneratorViewModel generator })
            generator.ToggleLatestRate();
    }

    private void TogglePreviousRate_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: TicketGeneratorViewModel generator })
            generator.TogglePreviousRate();
    }

    private async void RefreshRecentNumbers_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: TicketGeneratorViewModel generator })
            await generator.RefreshRecentAsync();
    }

    private void ApplyManualRecent_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: TicketGeneratorViewModel generator })
            generator.ApplyManualRecent();
    }

    private void SetDivision1Prize_Click(object sender, RoutedEventArgs e) =>
        _viewModel.SetDivision1Prize();

    private void AutoDivision1Prize_Click(object sender, RoutedEventArgs e) =>
        _viewModel.ResetDivision1Prize();

    private void OpenLottSite_Click(object sender, RoutedEventArgs e) =>
        Process.Start(new ProcessStartInfo("https://www.thelott.com/tattslotto/play")
        {
            UseShellExecute = true,
        });

    protected override void OnClosing(CancelEventArgs e)
    {
        _viewModel.Shutdown();
        base.OnClosing(e);
    }
}
