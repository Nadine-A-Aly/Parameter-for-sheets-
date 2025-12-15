using RevitAddIn1.ViewModels;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace RevitAddIn1.Views
{
    public partial class SheetParameterImporterView : Window
    {
        public SheetParameterImporterView(SheetParameterImporterViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
        }

        // Window drag - anywhere on window
        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            try
            {
                if (e.ChangedButton == MouseButton.Left)
                {
                    this.DragMove();
                }
            }
            catch
            {
                // Ignore errors if window is maximized
            }
        }

        // Title bar drag
        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            try
            {
                if (e.ChangedButton == MouseButton.Left)
                {
                    this.DragMove();
                }
            }
            catch
            {
                // Ignore errors if window is maximized
            }
        }

        // Minimize button
        private void MinimizeButton_Click(object sender, RoutedEventArgs e)
        {
            this.WindowState = WindowState.Minimized;
        }

        // Maximize/Restore button
        private void MaximizeButton_Click(object sender, RoutedEventArgs e)
        {
            if (this.WindowState == WindowState.Maximized)
            {
                this.WindowState = WindowState.Normal;
            }
            else
            {
                this.WindowState = WindowState.Maximized;
            }
        }

        // Close button
        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }


        // Enable mouse wheel scrolling in the ScrollViewer
        private void ScrollViewer_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            ScrollViewer scrollViewer = sender as ScrollViewer;
            if (scrollViewer != null)
            {
                if (e.Delta > 0)
                {
                    scrollViewer.LineUp();
                    scrollViewer.LineUp();
                    scrollViewer.LineUp();
                }
                else
                {
                    scrollViewer.LineDown();
                    scrollViewer.LineDown();
                    scrollViewer.LineDown();
                }
                e.Handled = true;
            }
        }
    }
}