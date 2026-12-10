using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using Microsoft.Win32;
using Ringtone6.Core;
using Ringtone6.Core.Game;
using Ringtone6.Core.Install;

namespace Ringtone6.App;

public partial class MainWindow : Window
{
    private readonly RingtoneInstaller installer = new(RingtoneWorkspace.Default, SupportedBuild.Current);
    private RingtoneMode mode;
    private string? launcherPath;
    private CancellationTokenSource? operation;
    private bool closeWhenIdle;

    public MainWindow()
    {
        InitializeComponent();
    }

    private async void WindowLoaded(object sender, RoutedEventArgs e)
    {
        mode = RingtoneState.Load(installer.Workspace.StatePath).Mode;
        SafeModeToggle.IsChecked = mode == RingtoneMode.Safe;
        await RefreshAsync();
    }

    private async void SafeModeClicked(object sender, RoutedEventArgs e)
    {
        mode = SafeModeToggle.IsChecked == true ? RingtoneMode.Safe : RingtoneMode.Normal;
        SaveState(state => state with { Mode = mode });
        await RefreshAsync();
    }

    private async void ChooseClicked(object sender, RoutedEventArgs e)
    {
        if (FindLarp(askUser: true) is not { } larp)
        {
            return;
        }

        var dialog = new OpenFileDialog
        {
            Title = "Choose a ringtone",
            Filter = "Audio files (*.wav;*.mp3)|*.wav;*.mp3",
            CheckFileExists = true,
        };
        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        var audioPath = dialog.FileName;
        await RunAsync(async (progress, cancellation) =>
        {
            var result = await Task.Run(() => installer.ApplyAsync(audioPath, larp, mode, progress, cancellation), cancellation);
            var length = result.Trimmed ? $" It plays the first {installer.Build.PlayableDuration.TotalSeconds:0.0} seconds." : "";
            return $"Ringtone set to {result.Name}.{length} Start the game with {result.LauncherPath}.";
        }, larp);
    }

    private async void RestoreClicked(object sender, RoutedEventArgs e)
    {
        if (FindLarp(askUser: true) is not { } larp)
        {
            return;
        }

        await RunAsync(async (progress, _) =>
        {
            await Task.Run(() => installer.RestoreAsync(larp, mode, progress));
            return mode == RingtoneMode.Safe
                ? $"Restored the stock ringtone in the safe game copy. Delete {installer.Workspace.Root} to remove it completely."
                : "Restored the stock ringtone in the installed game.";
        }, larp);
    }

    private void LauncherClicked(object sender, RoutedEventArgs e)
    {
        if (launcherPath is not null && File.Exists(launcherPath))
        {
            Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{launcherPath}\"") { UseShellExecute = true });
        }
    }

    private void WindowClosing(object? sender, CancelEventArgs e)
    {
        if (operation is null)
        {
            return;
        }

        e.Cancel = true;
        closeWhenIdle = true;
        operation.Cancel();
        StatusText.Text = "Stopping…";
    }

    private async Task RunAsync(Func<IProgress<RingtoneProgress>, CancellationToken, Task<string>> action, LarpSetup larp)
    {
        operation = new CancellationTokenSource();
        SetBusy(true);
        var progress = new Progress<RingtoneProgress>(update =>
        {
            ShowStatus(update.Message);
            WorkProgress.IsIndeterminate = update.Fraction is null;
            WorkProgress.Value = update.Fraction ?? 0;
        });
        string message;
        var failed = false;
        try
        {
            message = await action(progress, operation.Token);
        }
        catch (RingtoneException error)
        {
            message = error.Message;
            failed = true;
        }
        catch (OperationCanceledException)
        {
            message = "Stopped. Your current ringtone is unchanged.";
            failed = true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            message = $"Something went wrong: {error.Message}";
            failed = true;
        }
        finally
        {
            operation.Dispose();
            operation = null;
            SetBusy(false);
        }

        if (closeWhenIdle)
        {
            Close();
            return;
        }

        await RefreshAsync(larp, message, failed);
    }

    private async Task RefreshAsync()
    {
        LarpSetup? larp;
        try
        {
            larp = FindLarp(askUser: false);
        }
        catch (RingtoneException error)
        {
            ShowDescription(null, null, error.Message, failed: true);
            return;
        }

        if (larp is null)
        {
            ShowDescription(null, null, "Choose a file and Ringtone6 will ask for your LarpCity folder.", failed: false);
            return;
        }

        await RefreshAsync(larp, null, false);
    }

    private async Task RefreshAsync(LarpSetup larp, string? message, bool failed)
    {
        var currentMode = mode;
        var description = await Task.Run(() => installer.Describe(larp, currentMode));
        if (currentMode == mode)
        {
            ShowDescription(larp, description, message, failed);
        }
    }

    private void ShowDescription(LarpSetup? larp, RingtoneDescription? description, string? message, bool failed)
    {
        ModeText.Text = mode == RingtoneMode.Safe
            ? $"Safe mode · separate game copy in {installer.Workspace.GameDirectory}"
            : larp is null ? "Installed game" : $"Installed game · {larp.GameDirectory}";
        RingtoneText.Text = description?.Status switch
        {
            RingtoneStatus.Custom => description.Name ?? "Custom ringtone",
            RingtoneStatus.Stock or RingtoneStatus.NotPrepared => "Stock ringtone",
            RingtoneStatus.Unknown => "Unrecognized ringtone",
            _ => "LarpCity not found",
        };
        launcherPath = description?.Status is RingtoneStatus.Custom or RingtoneStatus.Stock ? description.LauncherPath : null;
        RestoreButton.IsEnabled = description?.Status == RingtoneStatus.Custom;
        LauncherButton.IsEnabled = launcherPath is not null && File.Exists(launcherPath);
        var detail = description?.Status switch
        {
            RingtoneStatus.Custom => $"Start the game with {description.LauncherPath}.",
            RingtoneStatus.Stock => "Choose a WAV or MP3 file to replace the default ringtone.",
            RingtoneStatus.NotPrepared => $"Safe mode copies the game's {installer.Build.ArchiveLength / (1024.0 * 1024 * 1024):0.0} GB audio archive on first use and leaves the installed game untouched.",
            RingtoneStatus.Unknown => $"The game's sound bank does not match GTA VI build {installer.Build.Version}.",
            _ => null,
        };
        ShowStatus(message ?? detail ?? "", failed);
    }

    private void ShowStatus(string message, bool failed = false)
    {
        StatusText.Text = message;
        StatusText.Foreground = (System.Windows.Media.Brush)FindResource(failed ? "ErrorText" : "MutedBrush");
    }

    private void SetBusy(bool busy)
    {
        ChooseButton.IsEnabled = !busy;
        SafeModeToggle.IsEnabled = !busy;
        RestoreButton.IsEnabled = false;
        LauncherButton.IsEnabled = !busy && launcherPath is not null;
        WorkProgress.Visibility = busy ? Visibility.Visible : Visibility.Hidden;
        WorkProgress.IsIndeterminate = busy;
    }

    private LarpSetup? FindLarp(bool askUser)
    {
        var saved = RingtoneState.Load(installer.Workspace.StatePath).LarpDirectory;
        try
        {
            foreach (var candidate in new[] { saved, LarpSetup.DefaultDirectory })
            {
                if (LarpSetup.LooksLikeLarp(candidate))
                {
                    return LarpSetup.Open(candidate!);
                }
            }

            if (!askUser)
            {
                return null;
            }

            var dialog = new OpenFolderDialog { Title = "Select your LarpCity folder" };
            if (dialog.ShowDialog(this) != true)
            {
                ShowStatus("Ringtone6 needs your LarpCity folder to find the game.", failed: true);
                return null;
            }

            var larp = LarpSetup.Open(dialog.FolderName);
            SaveState(state => state with { LarpDirectory = larp.Directory });
            return larp;
        }
        catch (RingtoneException error)
        {
            if (askUser)
            {
                ShowStatus(error.Message, failed: true);
                return null;
            }

            throw;
        }
    }

    private void SaveState(Func<RingtoneState, RingtoneState> change)
    {
        try
        {
            change(RingtoneState.Load(installer.Workspace.StatePath)).Save(installer.Workspace.StatePath);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            ShowStatus($"Ringtone6 could not save its settings: {error.Message}", failed: true);
        }
    }
}
