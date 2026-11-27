using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using TeamsTools.Services;

namespace TeamsTools.Windows
{
    public partial class TeamsViewportWindow : Window
    {
        private readonly DispatcherTimer captureTimer;
        private DesktopRegionCapture? capture;

        public TeamsViewportWindow()
        {
            DataContext = this;
            InitializeComponent();
            captureTimer = new DispatcherTimer(DispatcherPriority.Background)
            {
                Interval = TimeSpan.FromMilliseconds(66)
            };
            captureTimer.Tick += CaptureFrame;
            IsVisibleChanged += Window_IsVisibleChanged;
            StateChanged += (_, _) => UpdatePauseControls();
        }

        private void Window_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (!IsVisible)
            {
                captureTimer.Stop();
                capture?.Dispose();
                capture = null;
                UpdatePauseControls();
                return;
            }

            try
            {
                ViewportToolbar.Visibility = Visibility.Collapsed;
                capture = new DesktopRegionCapture(this);
                capture.CloseRequested += (_, _) => Hide();
                UpdatePauseControls();
                captureTimer.Start();
            }
            catch (Exception exception) when (IsCaptureError(exception))
            {
                ReportCaptureError(exception);
            }
        }

        private void CaptureFrame(object? sender, EventArgs e)
        {
            if (capture == null || capture.IsPaused)
            {
                return;
            }

            try
            {
                if (WindowState == WindowState.Minimized)
                {
                    capture.ShowStatus("Restore the purple selection frame to resume capture.");
                    return;
                }

                capture.UpdateSource(DesktopRegionCapture.GetBounds(this));
            }
            catch (Exception exception) when (IsCaptureError(exception))
            {
                ReportCaptureError(exception);
            }
        }

        private void TogglePause_Click(object sender, RoutedEventArgs e)
        {
            if (capture == null)
            {
                return;
            }

            try
            {
                if (capture.IsPaused)
                {
                    capture.Resume(DesktopRegionCapture.GetBounds(this));
                }
                else
                {
                    capture.Pause();
                }
                UpdatePauseControls();
            }
            catch (Exception exception) when (IsCaptureError(exception))
            {
                ReportCaptureError(exception);
            }
        }

        private void ToggleBlur_Click(object sender, RoutedEventArgs e)
        {
            if (capture == null)
            {
                return;
            }

            try
            {
                capture.ToggleBlur(DesktopRegionCapture.GetBounds(this));
                UpdatePauseControls();
            }
            catch (Exception exception) when (IsCaptureError(exception))
            {
                ReportCaptureError(exception);
            }
        }

        private void ToggleToolbar_Click(object sender, RoutedEventArgs e)
        {
            ViewportToolbar.Visibility = ViewportToolbar.Visibility == Visibility.Visible
                ? Visibility.Collapsed : Visibility.Visible;
            UpdateToolbarToggle();
            if (ViewportToolbar.Visibility == Visibility.Visible)
            {
                CollapseToolbarButton.Focus();
            }
            else
            {
                ToolbarToggleButton.Focus();
            }
        }

        private void UpdateToolbarToggle()
        {
            bool expanded = ViewportToolbar.Visibility == Visibility.Visible;
            ToolbarToggleButton.Visibility = expanded ? Visibility.Collapsed : Visibility.Visible;
            ToolbarToggleButton.ToolTip = $"Show capture controls - {CaptureStateLabel.Text} (local capture status)";
            System.Windows.Automation.AutomationProperties.SetName(ToolbarToggleButton, $"Show capture controls, {CaptureStateLabel.Text}");
        }

        private void UpdatePauseControls()
        {
            bool paused = capture?.IsPaused == true;
            bool blurred = capture?.IsBlurred == true;
            PauseButton.IsEnabled = capture != null && !blurred;
            PauseIcon.Visibility = paused ? Visibility.Collapsed : Visibility.Visible;
            PlayIcon.Visibility = paused ? Visibility.Visible : Visibility.Collapsed;
            string action = paused ? "Resume sharing" : "Pause sharing";
            PauseButton.ToolTip = action;
            System.Windows.Automation.AutomationProperties.SetName(PauseButton, action);
            BlurButton.IsEnabled = capture != null;
            BlurButton.Foreground = new SolidColorBrush(blurred
                ? Color.FromRgb(255, 207, 112) : Color.FromRgb(180, 167, 255));
            string blurAction = blurred ? "Remove blur (restore previous sharing state)" : "Freeze and blur sharing";
            BlurButton.ToolTip = blurAction;
            System.Windows.Automation.AutomationProperties.SetName(BlurButton, blurAction);
            PauseButton.ToolTip = blurred ? "Remove blur before using pause or resume" : action;
            bool suspended = WindowState == WindowState.Minimized;
            string state = capture == null ? "STOPPED" : blurred ? "BLURRED" : paused || suspended ? "PAUSED" : "LIVE";
            var foreground = capture == null ? Color.FromRgb(180, 180, 200)
                : blurred ? Color.FromRgb(196, 181, 253)
                : paused || suspended ? Color.FromRgb(255, 207, 112)
                : Color.FromRgb(110, 231, 160);
            var background = capture == null ? Color.FromRgb(36, 36, 55)
                : blurred ? Color.FromRgb(66, 49, 91)
                : paused || suspended ? Color.FromRgb(79, 62, 33)
                : Color.FromRgb(32, 65, 53);
            CaptureStateLabel.Text = state;
            CaptureStateLabel.Foreground = new SolidColorBrush(foreground);
            CaptureStateDot.Fill = CaptureStateLabel.Foreground;
            CaptureStateBadge.Background = new SolidColorBrush(background);
            System.Windows.Automation.AutomationProperties.SetName(CaptureStateBadge, $"Capture status: {state}");
            UpdateToolbarToggle();
        }

        private static bool IsCaptureError(Exception exception)
        {
            return exception is Win32Exception or NotSupportedException or OverflowException;
        }

        private void ReportCaptureError(Exception exception)
        {
            Hide();
            Trace.TraceError("Teams Viewport capture failed: {0}", exception);
            MessageBox.Show($"Teams Viewport could not capture the desktop.\n\n{exception.Message}",
                "Teams Viewport", MessageBoxButton.OK, MessageBoxImage.Error);
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            e.Cancel = true;
            Hide();
            base.OnClosing(e);
        }

        private void Window_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                DragMove();
            }
        }

        private void Close_Window(object sender, RoutedEventArgs e)
        {
            Hide();
        }
    }
}
