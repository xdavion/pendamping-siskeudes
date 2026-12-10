using System.Diagnostics;
using System.Windows;
using PendampingSiskiu.Services;

namespace PendampingSiskiu.Windows;

public partial class UpdateWindow : Window
{
    private readonly AppUpdaterService _updater;
    private readonly ReleaseUpdateInfo _info;
    private CancellationTokenSource? _cts;

    public UpdateWindow(AppUpdaterService updater, ReleaseUpdateInfo info)
    {
        InitializeComponent();
        _updater = updater;
        _info = info;

        TxtVersionBadge.Text = $"v{AppUpdaterService.GetCurrentVersion()} → v{info.VersionName}";
        TxtChangelog.Text = info.Changelog;
    }

    private async void BtnDownload_Click(object sender, RoutedEventArgs e)
    {
        BtnDownload.IsEnabled = false;
        BtnLater.IsEnabled = false;
        TxtError.Visibility = Visibility.Collapsed;
        PanelProgress.Visibility = Visibility.Visible;
        ProgressBarDownload.Value = 0;
        TxtProgressStatus.Text = "Menghubungkan ke server rilis...";

        _cts = new CancellationTokenSource();
        try
        {
            var progress = new Progress<(long Downloaded, long Total)>(p =>
            {
                if (p.Total > 0)
                {
                    var pct = (double)p.Downloaded * 100.0 / p.Total;
                    ProgressBarDownload.IsIndeterminate = false;
                    ProgressBarDownload.Value = Math.Min(100, pct);
                    TxtProgressStatus.Text = $"Mengunduh {pct:0}% ({p.Downloaded / 1048576.0:0.00} MB / {p.Total / 1048576.0:0.00} MB)";
                }
                else
                {
                    ProgressBarDownload.IsIndeterminate = true;
                    TxtProgressStatus.Text = $"Mengunduh ({p.Downloaded / 1048576.0:0.00} MB)...";
                }
            });

            var downloadedPath = await _updater.DownloadUpdateAsync(_info, progress, _cts.Token);
            TxtProgressStatus.Text = "Memasang pembaruan & memulai ulang aplikasi...";
            _updater.ApplyUpdateAndRestart(downloadedPath, isInstaller: false);
            Application.Current.Shutdown();
        }
        catch (Exception ex)
        {
            PanelProgress.Visibility = Visibility.Collapsed;
            TxtError.Text = $"Gagal mengunduh/memasang pembaruan: {ex.Message}. Anda dapat mencoba tombol 'Buka di Browser'.";
            TxtError.Visibility = Visibility.Visible;
            BtnDownload.IsEnabled = true;
            BtnLater.IsEnabled = true;
        }
    }

    private void BtnBrowser_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo { FileName = _info.ReleasePageUrl, UseShellExecute = true });
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Tidak dapat membuka browser: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void BtnLater_Click(object sender, RoutedEventArgs e)
    {
        _cts?.Cancel();
        Close();
    }
}
