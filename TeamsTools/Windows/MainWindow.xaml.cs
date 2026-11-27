using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using TeamsTools.Services;

namespace TeamsTools.Windows
{
    public partial class MainWindow : Window
    {

        internal ITeamsKeepAliveService TeamsKeepAliveService { get; }
        public TeamsViewportWindow TeamsViewportWindow { get; }

        public MainWindow(ITeamsKeepAliveService teamsKeepAliveService, TeamsViewportWindow teamsViewportWindow)
        {
            DataContext = this;
            InitializeComponent();
            TeamsKeepAliveService = teamsKeepAliveService;
            TeamsViewportWindow = teamsViewportWindow;
            TeamsKeepAliveService.ActiveStateChanged += HandleTeamsAliveActiveStateChanged;
            this.Loaded += new RoutedEventHandler(Window_Loaded);
            SizeChanged += Window_SizeChanged;
        }

        private void Window_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (IsLoaded && e.WidthChanged)
            {
                Left += e.PreviousSize.Width - e.NewSize.Width;
            }
        }

        private void Window_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                DragMove();
            }
        }

        private void Exit_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }

        private void ShowTeamsViewportButton_Click(object sender, RoutedEventArgs e)
        {
            TeamsViewportWindow.Show();
        }

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            var key = e.Key == Key.System ? e.SystemKey : e.Key;
            if (key == Key.A && Keyboard.IsKeyDown(Key.LeftAlt) && Keyboard.Modifiers == ModifierKeys.Alt)
            {
                e.Handled = true;
                if (!e.IsRepeat)
                {
                    TeamsKeepAliveService.ToggleTeamsAlive();
                }
            }
        }

        private void ToggleTeamsKeepAliveButton_Click(object sender, RoutedEventArgs e)
        {
            TeamsKeepAliveService.ToggleTeamsAlive();
        }
        private void HandleTeamsAliveActiveStateChanged(object? sender, bool e)
        {
            ToggleTeamsKeepAliveButton.Visibility = e ? Visibility.Visible : Visibility.Collapsed;
            ToggleTeamsKeepAliveButton.Foreground = e ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#7f85f4")) : new SolidColorBrush(Colors.White);
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            var desktopWorkingArea = SystemParameters.WorkArea;
            Left = desktopWorkingArea.Right - ActualWidth - 15;
            Top = desktopWorkingArea.Bottom - Height - 15;
        }
    }
}
