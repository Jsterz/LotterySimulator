using System.Threading;
using System.Windows;
using LotterySimulator.Services;

namespace LotterySimulator;

/// <summary>
/// Interaction logic for App.xaml. Only one instance runs at a time:
/// a launch that finds the primary instance signalled it to the foreground
/// and exits without showing a window, even if it is a copy of the
/// executable under a different name or in a different folder.
/// </summary>
public partial class App : Application
{
    private readonly SingleInstanceService _singleInstance = new();
    private CancellationTokenSource? _activationListener;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        if (!_singleInstance.TryAcquirePrimaryInstance())
        {
            // Another instance already owns the fixed mutex. Signal it
            // (retrying briefly while it may still be starting up, and
            // re-checking whether it has since exited) instead of
            // opening a second window.
            for (int attempt = 0; attempt < 10 && !_singleInstance.IsPrimaryInstance; attempt++)
            {
                if (_singleInstance.TrySignalExistingInstance())
                    break;

                Thread.Sleep(100);

                if (_singleInstance.TryAcquirePrimaryInstance())
                    break;
            }

            if (!_singleInstance.IsPrimaryInstance)
            {
                Shutdown();
                return;
            }
        }

        var window = new MainWindow();
        MainWindow = window;
        window.Show();

        _activationListener = new CancellationTokenSource();
        _ = _singleInstance.ListenForActivationAsync(window, _activationListener.Token);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _activationListener?.Cancel();
        _activationListener?.Dispose();
        _singleInstance.Dispose();

        base.OnExit(e);
    }
}
