using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Pampam.Models;
using Pampam.Services;
using Color = System.Windows.Media.Color;
using Brush = System.Windows.Media.Brush;
using Clipboard = System.Windows.Clipboard;
using RadioButton = System.Windows.Controls.RadioButton;

namespace Pampam
{
    public partial class MainWindow : Window
    {
        public ServiceItem NginxItem { get; set; }
        public ServiceItem PhpItem { get; set; }
        public ServiceItem MysqlItem { get; set; }

        public ObservableCollection<LogEntry> AllLogs { get; } = new();
        public ObservableCollection<LogEntry> FilteredLogs { get; } = new();

        private readonly ProcessManager _processManager;
        private AppSettings _settings;
        private readonly DispatcherTimer _monitoringTimer;
        private System.Windows.Forms.NotifyIcon? _notifyIcon;
        private string _currentFilter = "ALL";
        private bool _isExplicitExit = false;

        public MainWindow()
        {
            InitializeComponent();
            DataContext = this;

            _settings = SettingsManager.Load();
            _processManager = new ProcessManager();
            _processManager.OnLog += ProcessManager_OnLog;

            // Initialize Services
            NginxItem = new ServiceItem
            {
                Id = "nginx",
                Name = "Nginx",
                Subtitle = "Web Server",
                Port = _settings.NginxPort,
                ConfigFile = Path.Combine(_processManager.GetNginxDir(), "conf", "nginx.conf"),
                LogFolder = Path.Combine(_processManager.GetNginxDir(), "logs"),
                RootFolder = _processManager.GetNginxDir(),
                AdminUrl = $"http://localhost:{_settings.NginxPort}"
            };

            PhpItem = new ServiceItem
            {
                Id = "php",
                Name = "PHP",
                Subtitle = "FastCGI Server",
                Port = _settings.PhpPort,
                ConfigFile = Path.Combine(_processManager.GetPhpDir(), "php.ini"),
                LogFolder = _processManager.GetPhpDir(),
                RootFolder = _processManager.GetPhpDir(),
                AdminUrl = $"http://localhost:{_settings.NginxPort}/phpinfo.php"
            };

            MysqlItem = new ServiceItem
            {
                Id = "mysql",
                Name = "MySQL",
                Subtitle = "Database Engine",
                Port = _settings.MysqlPort,
                ConfigFile = Path.Combine(_processManager.GetMysqlDir(), "my.ini"),
                LogFolder = Path.Combine(_processManager.GetMysqlDir(), "data"),
                RootFolder = _processManager.GetMysqlDir(),
                AdminUrl = $"http://localhost:{_settings.NginxPort}/adminer.php"
            };

            TxtServerPath.Text = AppDomain.CurrentDomain.BaseDirectory;

            // Initialize System Tray Icon
            InitNotifyIcon();

            // Setup 1-second monitoring timer
            _monitoringTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(1)
            };
            _monitoringTimer.Tick += async (s, e) => await MonitoringTickAsync();

            Loaded += MainWindow_Loaded;
            Closing += MainWindow_Closing;
        }

        private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            Log("SYSTEM", "INFO", "Pampam Control Center v1.0 initialized.");
            Log("SYSTEM", "INFO", $"Base directory: {AppDomain.CurrentDomain.BaseDirectory}");

            // Initial status detection
            await MonitoringTickAsync();

            _monitoringTimer.Start();

            // Auto-start services if enabled
            if (_settings.AutoStartServices)
            {
                Log("SYSTEM", "INFO", "Auto-starting services as configured...");
                await StartAllServicesAsync();
            }
        }

        #region System Tray Integration

        private void InitNotifyIcon()
        {
            try
            {
                _notifyIcon = new System.Windows.Forms.NotifyIcon();
                var iconPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "pampam.ico");
                if (File.Exists(iconPath))
                {
                    _notifyIcon.Icon = new System.Drawing.Icon(iconPath);
                }
                else
                {
                    _notifyIcon.Icon = System.Drawing.SystemIcons.Application;
                }

                _notifyIcon.Text = "Pampam Web Server Control Center";
                _notifyIcon.Visible = true;

                var contextMenu = new System.Windows.Forms.ContextMenuStrip();
                contextMenu.Items.Add("Open Pampam", null, (s, e) => RestoreFromTray());
                contextMenu.Items.Add(new System.Windows.Forms.ToolStripSeparator());
                contextMenu.Items.Add("Start All Services", null, async (s, e) => await StartAllServicesAsync());
                contextMenu.Items.Add("Stop All Services", null, async (s, e) => await StopAllServicesAsync());
                contextMenu.Items.Add("Open Localhost", null, (s, e) => OpenUrl($"http://localhost:{NginxItem.Port}"));
                contextMenu.Items.Add(new System.Windows.Forms.ToolStripSeparator());
                contextMenu.Items.Add("Exit Pampam", null, (s, e) =>
                {
                    _isExplicitExit = true;
                    Close();
                });

                _notifyIcon.ContextMenuStrip = contextMenu;
                _notifyIcon.DoubleClick += (s, e) => RestoreFromTray();
            }
            catch (Exception ex)
            {
                Log("SYSTEM", "WARN", $"Could not initialize system tray: {ex.Message}");
            }
        }

        private void RestoreFromTray()
        {
            Show();
            WindowState = WindowState.Normal;
            Activate();
        }

        private void MainWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
        {
            if (!_isExplicitExit && _settings.MinimizeToTray)
            {
                e.Cancel = true;
                Hide();
                _notifyIcon?.ShowBalloonTip(2000, "Pampam", "Pampam is still running in the background.", System.Windows.Forms.ToolTipIcon.Info);
                return;
            }

            _monitoringTimer.Stop();

            if (_settings.StopServicesOnExit)
            {
                // Synchronously or gracefully terminate remaining background processes
                _processManager.StopNginxAsync(NginxItem).Wait(2000);
                _processManager.StopPhpAsync(PhpItem).Wait(1500);
                _processManager.StopMysqlAsync(MysqlItem).Wait(3000);
            }

            if (_notifyIcon != null)
            {
                _notifyIcon.Visible = false;
                _notifyIcon.Dispose();
            }
        }

        #endregion

        #region Logging

        private void ProcessManager_OnLog(string source, string level, string message)
        {
            Dispatcher.Invoke(() => Log(source, level, message));
        }

        public void Log(string source, string level, string message)
        {
            var entry = new LogEntry
            {
                Source = source,
                Level = level,
                Message = message
            };

            AllLogs.Add(entry);
            TxtLogCount.Text = $"{AllLogs.Count} events";

            if (_currentFilter == "ALL" || _currentFilter.Equals(source, StringComparison.OrdinalIgnoreCase))
            {
                FilteredLogs.Add(entry);
                if (ChkAutoScroll.IsChecked == true)
                {
                    ConsoleScrollViewer.ScrollToEnd();
                }
            }
        }

        private void FilterRadio_Checked(object sender, RoutedEventArgs e)
        {
            if (sender is RadioButton rb && rb.Tag is string tag)
            {
                _currentFilter = tag;
                FilteredLogs.Clear();
                foreach (var log in AllLogs)
                {
                    if (_currentFilter == "ALL" || _currentFilter.Equals(log.Source, StringComparison.OrdinalIgnoreCase))
                    {
                        FilteredLogs.Add(log);
                    }
                }
                if (ChkAutoScroll.IsChecked == true)
                {
                    ConsoleScrollViewer.ScrollToEnd();
                }
            }
        }

        private void BtnClearLogs_Click(object sender, RoutedEventArgs e)
        {
            AllLogs.Clear();
            FilteredLogs.Clear();
            TxtLogCount.Text = "0 events";
        }

        private void BtnCopyLogs_Click(object sender, RoutedEventArgs e)
        {
            var text = string.Join(Environment.NewLine, FilteredLogs.Select(l => $"[{l.TimeString}] [{l.Source}] [{l.Level}] {l.Message}"));
            if (!string.IsNullOrWhiteSpace(text))
            {
                Clipboard.SetText(text);
                Log("SYSTEM", "SUCCESS", "Logs copied to clipboard.");
            }
        }

        #endregion

        #region Real-Time Monitoring Loop

        private async Task MonitoringTickAsync()
        {
            try
            {
                await _processManager.UpdateServiceMetricsAsync(NginxItem);
                await _processManager.UpdateServiceMetricsAsync(PhpItem);
                await _processManager.UpdateServiceMetricsAsync(MysqlItem);

                // Overall Stack Calculation
                int runningCount = 0;
                if (NginxItem.IsRunning) runningCount++;
                if (PhpItem.IsRunning) runningCount++;
                if (MysqlItem.IsRunning) runningCount++;

                double totalRam = NginxItem.MemoryMb + PhpItem.MemoryMb + MysqlItem.MemoryMb;
                double totalCpu = NginxItem.CpuPercent + PhpItem.CpuPercent + MysqlItem.CpuPercent;

                TxtTotalRam.Text = $"{totalRam:F1} MB";
                TxtTotalCpu.Text = $"{totalCpu:F1}%";

                if (runningCount == 3)
                {
                    TxtOverallStatus.Text = "3 OF 3 ACTIVE";
                    TxtOverallStatus.Foreground = new SolidColorBrush(Color.FromRgb(52, 211, 153));
                    DotOverallStatus.Fill = new SolidColorBrush(Color.FromRgb(16, 185, 129));
                    PillOverallStatus.BorderBrush = new SolidColorBrush(Color.FromArgb(100, 16, 185, 129));
                }
                else if (runningCount > 0)
                {
                    TxtOverallStatus.Text = $"{runningCount} OF 3 ACTIVE";
                    TxtOverallStatus.Foreground = new SolidColorBrush(Color.FromRgb(251, 191, 36));
                    DotOverallStatus.Fill = new SolidColorBrush(Color.FromRgb(245, 158, 11));
                    PillOverallStatus.BorderBrush = new SolidColorBrush(Color.FromArgb(100, 245, 158, 11));
                }
                else
                {
                    TxtOverallStatus.Text = "SERVICES STOPPED";
                    TxtOverallStatus.Foreground = new SolidColorBrush(Color.FromRgb(148, 163, 184));
                    DotOverallStatus.Fill = new SolidColorBrush(Color.FromRgb(100, 116, 139));
                    PillOverallStatus.BorderBrush = new SolidColorBrush(Color.FromArgb(60, 255, 255, 255));
                }

                if (_notifyIcon != null)
                {
                    _notifyIcon.Text = $"Pampam - {runningCount}/3 Services Running";
                }
            }
            catch
            {
                // Ignore transient sampling exceptions
            }
        }

        #endregion

        #region Master Controls (Start All, Stop All, Restart All)

        private async void BtnStartAll_Click(object sender, RoutedEventArgs e)
        {
            await StartAllServicesAsync();
        }

        private async Task StartAllServicesAsync()
        {
            Log("SYSTEM", "INFO", "Master Command: Starting all services...");
            
            // 1. Start MySQL
            if (!MysqlItem.IsRunning) await _processManager.StartMysqlAsync(MysqlItem);
            
            // 2. Start PHP-CGI
            if (!PhpItem.IsRunning) await _processManager.StartPhpAsync(PhpItem);
            
            // 3. Start Nginx
            if (!NginxItem.IsRunning) await _processManager.StartNginxAsync(NginxItem);

            await MonitoringTickAsync();
        }

        private async void BtnStopAll_Click(object sender, RoutedEventArgs e)
        {
            await StopAllServicesAsync();
        }

        private async Task StopAllServicesAsync()
        {
            Log("SYSTEM", "INFO", "Master Command: Stopping all services...");
            
            // Stop Nginx first, then PHP, then MySQL
            if (NginxItem.IsRunning) await _processManager.StopNginxAsync(NginxItem);
            if (PhpItem.IsRunning) await _processManager.StopPhpAsync(PhpItem);
            if (MysqlItem.IsRunning) await _processManager.StopMysqlAsync(MysqlItem);

            await MonitoringTickAsync();
        }

        private async void BtnRestartAll_Click(object sender, RoutedEventArgs e)
        {
            Log("SYSTEM", "INFO", "Master Command: Restarting all services...");
            await StopAllServicesAsync();
            await Task.Delay(1000);
            await StartAllServicesAsync();
        }

        #endregion

        #region Service Action Buttons

        // Nginx
        private async void BtnToggleNginx_Click(object sender, RoutedEventArgs e)
        {
            if (NginxItem.IsRunning)
                await _processManager.StopNginxAsync(NginxItem);
            else
                await _processManager.StartNginxAsync(NginxItem);

            await MonitoringTickAsync();
        }

        private async void BtnRestartNginx_Click(object sender, RoutedEventArgs e)
        {
            await _processManager.StopNginxAsync(NginxItem);
            await Task.Delay(500);
            await _processManager.StartNginxAsync(NginxItem);
            await MonitoringTickAsync();
        }

        private void BtnConfigNginx_Click(object sender, RoutedEventArgs e)
        {
            OpenFile(NginxItem.ConfigFile);
        }

        private void BtnExploreNginx_Click(object sender, RoutedEventArgs e)
        {
            OpenFolder(NginxItem.RootFolder);
        }

        // PHP
        private async void BtnTogglePhp_Click(object sender, RoutedEventArgs e)
        {
            if (PhpItem.IsRunning)
                await _processManager.StopPhpAsync(PhpItem);
            else
                await _processManager.StartPhpAsync(PhpItem);

            await MonitoringTickAsync();
        }

        private async void BtnRestartPhp_Click(object sender, RoutedEventArgs e)
        {
            await _processManager.StopPhpAsync(PhpItem);
            await Task.Delay(500);
            await _processManager.StartPhpAsync(PhpItem);
            await MonitoringTickAsync();
        }

        private void BtnConfigPhp_Click(object sender, RoutedEventArgs e)
        {
            OpenFile(PhpItem.ConfigFile);
        }

        private void BtnExplorePhp_Click(object sender, RoutedEventArgs e)
        {
            OpenFolder(PhpItem.RootFolder);
        }

        // MySQL
        private async void BtnToggleMysql_Click(object sender, RoutedEventArgs e)
        {
            if (MysqlItem.IsRunning)
                await _processManager.StopMysqlAsync(MysqlItem);
            else
                await _processManager.StartMysqlAsync(MysqlItem);

            await MonitoringTickAsync();
        }

        private async void BtnRestartMysql_Click(object sender, RoutedEventArgs e)
        {
            await _processManager.StopMysqlAsync(MysqlItem);
            await Task.Delay(1000);
            await _processManager.StartMysqlAsync(MysqlItem);
            await MonitoringTickAsync();
        }

        private void BtnConfigMysql_Click(object sender, RoutedEventArgs e)
        {
            OpenFile(MysqlItem.ConfigFile);
        }

        private void BtnExploreMysql_Click(object sender, RoutedEventArgs e)
        {
            OpenFolder(MysqlItem.RootFolder);
        }

        #endregion

        #region Quick Access Links

        private void BtnOpenWebRoot_Click(object sender, RoutedEventArgs e)
        {
            OpenUrl($"http://localhost:{NginxItem.Port}");
        }

        private void BtnOpenAdminer_Click(object sender, RoutedEventArgs e)
        {
            OpenUrl($"http://localhost:{NginxItem.Port}/adminer.php");
        }

        private void OpenUrl(string url)
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = url,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                Log("SYSTEM", "ERROR", $"Failed to open browser: {ex.Message}");
            }
        }

        private void OpenFile(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = "notepad.exe",
                        Arguments = $"\"{path}\"",
                        UseShellExecute = true
                    });
                }
                else
                {
                    Log("SYSTEM", "WARN", $"Configuration file not found: {path}");
                }
            }
            catch (Exception ex)
            {
                Log("SYSTEM", "ERROR", $"Failed to open file: {ex.Message}");
            }
        }

        private void OpenFolder(string path)
        {
            try
            {
                if (Directory.Exists(path))
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = "explorer.exe",
                        Arguments = $"\"{path}\"",
                        UseShellExecute = true
                    });
                }
            }
            catch (Exception ex)
            {
                Log("SYSTEM", "ERROR", $"Failed to open folder: {ex.Message}");
            }
        }

        #endregion

        #region Settings Modal

        private void BtnOpenSettings_Click(object sender, RoutedEventArgs e)
        {
            TxtNginxPort.Text = _settings.NginxPort.ToString();
            TxtPhpPort.Text = _settings.PhpPort.ToString();
            TxtMysqlPort.Text = _settings.MysqlPort.ToString();
            ChkAutoStartServices.IsChecked = _settings.AutoStartServices;
            ChkMinimizeToTray.IsChecked = _settings.MinimizeToTray;
            ChkStopOnExit.IsChecked = _settings.StopServicesOnExit;

            SettingsModal.Visibility = Visibility.Visible;
        }

        private void BtnCancelSettings_Click(object sender, RoutedEventArgs e)
        {
            SettingsModal.Visibility = Visibility.Collapsed;
        }

        private void BtnSaveSettings_Click(object sender, RoutedEventArgs e)
        {
            if (int.TryParse(TxtNginxPort.Text, out var np)) _settings.NginxPort = np;
            if (int.TryParse(TxtPhpPort.Text, out var pp)) _settings.PhpPort = pp;
            if (int.TryParse(TxtMysqlPort.Text, out var mp)) _settings.MysqlPort = mp;

            _settings.AutoStartServices = ChkAutoStartServices.IsChecked == true;
            _settings.MinimizeToTray = ChkMinimizeToTray.IsChecked == true;
            _settings.StopServicesOnExit = ChkStopOnExit.IsChecked == true;

            SettingsManager.Save(_settings);

            NginxItem.Port = _settings.NginxPort;
            PhpItem.Port = _settings.PhpPort;
            MysqlItem.Port = _settings.MysqlPort;

            SettingsModal.Visibility = Visibility.Collapsed;
            Log("SYSTEM", "SUCCESS", "Configuration settings saved.");
        }

        #endregion

        #region Window Controls

        private void BtnMinimize_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void BtnMaximize_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void BtnMinimizeToTray_Click(object sender, RoutedEventArgs e)
        {
            Hide();
            _notifyIcon?.ShowBalloonTip(2000, "Pampam", "Pampam minimized to system tray.", System.Windows.Forms.ToolTipIcon.Info);
        }

        #endregion
    }
}