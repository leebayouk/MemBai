using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using WinRT.Interop;

namespace MemBai
{
    public sealed partial class MainWindow : Window
    {
        private DispatcherTimer sampleTimer;
        private DispatcherTimer gaugeTimer;
        private TrayIcon tray;
        private bool trayExiting = false;
        private bool loadingSettings = true;
        private bool cleaning = false;

        // The gauge animates from the shown % to the new % over
        // about 0.8 seconds instead of jumping, so a clean looks
        // smooth instead of a hard cut.
        private double gaugeShown = 0;
        private double gaugeFrom = 0;
        private double gaugeTo = 0;
        private int gaugeStep = 0;
        private const int GaugeSteps = 16;

        // Last 60 RAM % samples, one per second, for the live graph.
        private List<double> history = new List<double>();
        private MemoryCleaner.MemoryStats lastStats = null;
        private DateTime lastAutoClean = DateTime.MinValue;

        public MainWindow()
        {
            InitializeComponent();
            Title = "MemBai";
            // Real GPU window: Mica is drawn by the compositor
            // (DirectX), not by the app. Set in code, not XAML, so
            // a XAML problem cannot break it.
            try
            {
                SystemBackdrop = new Microsoft.UI.Xaml.Media.MicaBackdrop()
                {
                    Kind = Microsoft.UI.Composition.SystemBackdrops.MicaKind.BaseAlt
                };
            }
            catch { }
            ExtendsContentIntoTitleBar = true;
            SetTitleBar(TopBarGrid);

            // Window size and position: restore the saved size and
            // place, or 880x640 centred. If it was maximised,
            // restore it maximised.
            int w = Settings.WinW, h = Settings.WinH;
            try { AppWindow.Resize(new Windows.Graphics.SizeInt32(w, h)); } catch { }
            int winX = Settings.WinX, winY = Settings.WinY;
            if (winX >= 0 && winY >= 0)
            {
                try
                {
                    bool onScreen = false;
                    foreach (var area in DisplayArea.FindAll())
                    {
                        var wa = area.WorkArea;
                        if (winX >= wa.X - 100 && winX < wa.X + wa.Width &&
                            winY >= wa.Y - 100 && winY < wa.Y + wa.Height)
                        {
                            onScreen = true;
                            break;
                        }
                    }
                    if (onScreen) AppWindow.Move(new Windows.Graphics.PointInt32(winX, winY));
                }
                catch { }
            }
            if (Settings.WinMax)
            {
                try
                {
                    if (AppWindow.Presenter is OverlappedPresenter op) op.Maximize();
                }
                catch { }
            }
            // Window icon (taskbar): use the real install folder,
            // not a relative path.
            try
            {
                string baseDir = System.AppContext.BaseDirectory;
                string assetIcon = System.IO.Path.Combine(baseDir, "Assets", "MemBai.ico");
                if (System.IO.File.Exists(assetIcon))
                    AppWindow.SetIcon(assetIcon);
                else
                    AppWindow.SetIcon(System.IO.Path.Combine(baseDir, "MemBai.exe"));
            }
            catch { }
            // Minimizing sends the window to the tray (when the
            // "Minimize to tray" toggle is on). Closing quits.
            AppWindow.Changed += (s, e) =>
            {
                try
                {
                    if (AppWindow.Presenter is OverlappedPresenter op &&
                        op.State == OverlappedPresenterState.Minimized && !trayExiting)
                    {
                        if (Settings.MinimizeToTray) HideToTray();
                    }
                }
                catch { }
            };

            // Settings into the controls (guarded, so setting them
            // here does not fire the handlers and write back).
            loadingSettings = true;
            AutoCleanToggle.IsOn = Settings.AutoClean;
            ThresholdCombo.SelectedIndex = Settings.Threshold == 70 ? 0 : Settings.Threshold == 90 ? 2 : 1;
            TrayToggle.IsOn = Settings.MinimizeToTray;
            StartToggle.IsOn = Settings.StartWithWindows;
            if (!string.IsNullOrEmpty(Settings.LastCleaned))
                LastCleanedText.Text = Settings.LastCleaned;
            if (!MemoryCleaner.IsAdmin)
            {
                AdminNoteText.Visibility = Visibility.Visible;
                RestartAdminBtn.Visibility = Visibility.Visible;
            }
            loadingSettings = false;

            // Tray icon.
            tray = new TrayIcon(this);
            tray.Show();

            // Sample RAM once a second: gauge, cards, graph, and
            // the auto-clean check.
            sampleTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            sampleTimer.Tick += (s, e) => SampleTick();
            sampleTimer.Start();

            // Gauge animation timer, started on demand.
            gaugeTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
            gaugeTimer.Tick += (s, e) => GaugeTick();

            Closed += (s, e) =>
            {
                try { sampleTimer?.Stop(); } catch { }
                try { gaugeTimer?.Stop(); } catch { }
                try { tray?.Hide(); } catch { }
                SaveWindowSize();
            };

            // First sample right away, so the window never opens
            // with empty numbers.
            SampleTick();
        }

        // ---------- Sampling, gauge, graph ----------

        private void SampleTick()
        {
            MemoryCleaner.MemoryStats stats = null;
            try { stats = MemoryCleaner.GetStats(); } catch { }
            if (stats == null) return;
            lastStats = stats;
            double pct = stats.UsedPercent;

            // Gauge: animate to the new value.
            AnimateGaugeTo(pct);

            // Stat cards.
            try
            {
                UsedValueText.Text = MemoryCleaner.FormatGB(stats.UsedBytes);
                UsedSubText.Text = "of " + MemoryCleaner.FormatGB(stats.TotalBytes) + " total";
                FreeValueText.Text = MemoryCleaner.FormatGB(stats.AvailableBytes);
                FreeSubText.Text = "available now";
                StandbyValueText.Text = stats.StandbyBytes.HasValue
                    ? MemoryCleaner.FormatGB(stats.StandbyBytes.Value) : "—";
                StandbySubText.Text = stats.StandbyBytes.HasValue
                    ? "ready to be freed" : "could not be read";
                CachedValueText.Text = MemoryCleaner.FormatGB(stats.CachedBytes);
                LiveValueText.Text = ((int)Math.Round(pct)).ToString() + "%";
                TopRightText.Text = MemoryCleaner.FormatGB(stats.TotalBytes) + " RAM" +
                    (MemoryCleaner.IsAdmin ? "  •  Admin" : "");
            }
            catch { }

            // Graph: add this second's sample, keep the last 60.
            history.Add(pct);
            while (history.Count > 60) history.RemoveAt(0);
            RedrawGraph();

            // Auto-clean: when usage passes the threshold, clean
            // once, then wait at least a minute before doing it
            // again so it cannot clean in a loop.
            if (!cleaning && Settings.AutoClean && pct >= Settings.Threshold &&
                (DateTime.Now - lastAutoClean).TotalSeconds > 60)
            {
                lastAutoClean = DateTime.Now;
                _ = RunCleanAsync(true);
            }
        }

        private void AnimateGaugeTo(double target)
        {
            gaugeFrom = gaugeShown;
            gaugeTo = target;
            gaugeStep = 0;
            try { gaugeTimer.Start(); } catch { }
        }

        private void GaugeTick()
        {
            try
            {
                gaugeStep++;
                double t = Math.Min(1.0, (double)gaugeStep / GaugeSteps);
                double value = gaugeFrom + (gaugeTo - gaugeFrom) * t;
                gaugeShown = value;
                UpdateGaugeDisplay(value);
                if (gaugeStep >= GaugeSteps) gaugeTimer.Stop();
            }
            catch { try { gaugeTimer.Stop(); } catch { } }
        }

        private void UpdateGaugeDisplay(double pct)
        {
            try
            {
                GaugeRing.Value = pct;
                GaugePercentText.Text = ((int)Math.Round(pct)).ToString() + "%";
                if (lastStats != null)
                {
                    GaugeGbText.Text = MemoryCleaner.FormatGB(lastStats.UsedBytes) +
                        " / " + MemoryCleaner.FormatGB(lastStats.TotalBytes);
                }
                Windows.UI.Color color;
                string status;
                if (pct > 85) { color = Windows.UI.Color.FromArgb(255, 239, 68, 68); status = "Very high"; }
                else if (pct >= 75) { color = Windows.UI.Color.FromArgb(255, 245, 158, 11); status = "High"; }
                else { color = Windows.UI.Color.FromArgb(255, 34, 197, 94); status = "Normal"; }
                var brush = new SolidColorBrush(color);
                GaugeRing.Foreground = brush;
                GaugeStatusText.Text = status;
                GaugeStatusText.Foreground = brush;
            }
            catch { }
        }

        private void RedrawGraph()
        {
            try
            {
                double w = GraphHost.ActualWidth;
                double h = GraphHost.ActualHeight;
                if (w <= 0 || h <= 0 || history.Count == 0) return;
                var linePoints = new PointCollection();
                var areaPoints = new PointCollection();
                for (int i = 0; i < history.Count; i++)
                {
                    double x = history.Count == 1 ? 0 : i * (w / 59.0);
                    double y = h - (history[i] / 100.0) * h;
                    if (y < 2) y = 2;
                    if (y > h - 2) y = h - 2;
                    var pt = new Windows.Foundation.Point(x, y);
                    linePoints.Add(pt);
                    areaPoints.Add(pt);
                }
                // Close the area fill along the bottom.
                areaPoints.Add(new Windows.Foundation.Point(w, h));
                areaPoints.Add(new Windows.Foundation.Point(0, h));
                GraphLine.Points = linePoints;
                GraphArea.Points = areaPoints;
            }
            catch { }
        }

        private void GraphHost_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            RedrawGraph();
        }

        // ---------- Cleaning ----------

        private async void CleanBtn_Click(object sender, RoutedEventArgs e)
        {
            await RunCleanAsync(false);
        }

        private async Task RunCleanAsync(bool isAuto)
        {
            if (cleaning) return;
            cleaning = true;
            try
            {
                DispatcherQueue.TryEnqueue(() =>
                {
                    try { CleanBtn.IsEnabled = false; CleanBtn.Content = "Cleaning…"; } catch { }
                });
                MemoryCleaner.CleanResult result = null;
                try { result = await Task.Run(() => MemoryCleaner.Clean()); } catch { }
                if (result == null) return;
                // Fresh numbers after the clean, so the gauge
                // animates down to the real new value.
                MemoryCleaner.MemoryStats after = null;
                try { after = MemoryCleaner.GetStats(); } catch { }
                string freed = MemoryCleaner.FormatGB(result.FreedBytes);
                string when = DateTime.Now.ToString("HH:mm");
                string line;
                if (result.FreedBytes > 0)
                    line = "Last cleaned: " + when + "  •  Freed " + freed;
                else
                    line = "Last cleaned: " + when + "  •  Nothing to free right now";
                if (result.StandbyAttempted && !result.StandbyPurged)
                    line += "  •  Standby purge failed";
                Settings.LastCleaned = line;
                DispatcherQueue.TryEnqueue(() =>
                {
                    try
                    {
                        LastCleanedText.Text = line;
                        if (after != null)
                        {
                            lastStats = after;
                            AnimateGaugeTo(after.UsedPercent);
                            history.Add(after.UsedPercent);
                            while (history.Count > 60) history.RemoveAt(0);
                            RedrawGraph();
                        }
                    }
                    catch { }
                });
                if (isAuto || !AppWindow.IsVisible)
                {
                    try { tray?.ShowBalloon("MemBai", "Auto-clean freed " + freed + " of memory."); } catch { }
                }
            }
            finally
            {
                cleaning = false;
                DispatcherQueue.TryEnqueue(() =>
                {
                    try { CleanBtn.IsEnabled = true; CleanBtn.Content = "Clean Memory"; } catch { }
                });
            }
        }

        public void CleanNowFromTray()
        {
            _ = RunCleanAsync(false);
        }

        private void RestartAdminBtn_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (MemoryCleaner.RestartAsAdmin())
                {
                    trayExiting = true;
                    Close();
                }
            }
            catch { }
        }

        // ---------- Settings handlers ----------

        private void AutoCleanToggle_Toggled(object sender, RoutedEventArgs e)
        {
            if (loadingSettings) return;
            try { Settings.AutoClean = AutoCleanToggle.IsOn; } catch { }
        }

        private void ThresholdCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (loadingSettings) return;
            try
            {
                if (ThresholdCombo.SelectedItem is ComboBoxItem item && item.Tag != null)
                {
                    int t;
                    if (int.TryParse(item.Tag.ToString(), out t)) Settings.Threshold = t;
                }
            }
            catch { }
        }

        private void TrayToggle_Toggled(object sender, RoutedEventArgs e)
        {
            if (loadingSettings) return;
            try { Settings.MinimizeToTray = TrayToggle.IsOn; } catch { }
        }

        private void StartToggle_Toggled(object sender, RoutedEventArgs e)
        {
            if (loadingSettings) return;
            try { Settings.StartWithWindows = StartToggle.IsOn; } catch { }
        }

        // ---------- Window / tray ----------

        public void ToggleWindow()
        {
            try
            {
                if (AppWindow.IsVisible) HideToTray();
                else ShowFromTray();
            }
            catch { }
        }

        public void ShowFromTray()
        {
            try
            {
                AppWindow.Show();
                Activate();
            }
            catch { }
        }

        public void HideToTray()
        {
            try { AppWindow.Hide(); } catch { }
        }

        public void QuitApp()
        {
            trayExiting = true;
            try { Close(); } catch { }
        }

        private void SaveWindowSize()
        {
            try
            {
                Settings.WinW = AppWindow.Size.Width;
                Settings.WinH = AppWindow.Size.Height;
                var pos = AppWindow.Position;
                Settings.WinX = pos.X;
                Settings.WinY = pos.Y;
                bool max = AppWindow.Presenter is OverlappedPresenter op && op.State == OverlappedPresenterState.Maximized;
                Settings.WinMax = max;
            }
            catch { }
        }
    }
}
