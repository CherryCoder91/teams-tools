using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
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
        }

        private void Window_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (!IsVisible)
            {
                captureTimer.Stop();
                capture?.Dispose();
                capture = null;
                return;
            }

            try
            {
                capture = new DesktopRegionCapture(this);
                capture.CloseRequested += (_, _) => Hide();
                captureTimer.Start();
            }
            catch (Exception exception) when (IsCaptureError(exception))
            {
                ReportCaptureError(exception);
            }
        }

        private void CaptureFrame(object? sender, EventArgs e)
        {
            if (capture == null)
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
