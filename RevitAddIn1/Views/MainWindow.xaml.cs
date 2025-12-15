using System.Windows;
using RevitAddin1.ViewModels;

namespace RevitAddin1.Views
{
    public partial class MainWindow : Window
    {
        public MainWindow() : this(new MainWindowViewModel())
        {
        }

        public MainWindow(MainWindowViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
            viewModel.SetWindow(this);
        }
    }
}
