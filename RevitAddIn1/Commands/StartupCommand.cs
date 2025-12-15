using Autodesk.Revit.Attributes;
using Nice3point.Revit.Toolkit.External;
using RevitAddin1.ViewModels;
using RevitAddin1.Views;
using RevitAddIn1.ViewModels;
using RevitAddIn1.Views;

namespace RevitAddIn1.Commands
{
    /// <summary>
    ///     External command entry point
    /// </summary>
    [UsedImplicitly]
    [Transaction(TransactionMode.Manual)]
    public class StartupCommand : ExternalCommand
    {
        public override void Execute()
        {
            var viewModel = new MainWindowViewModel();
            var view = new MainWindow(viewModel);

            //var viewModel = new RevitAddIn1ViewModel();
            //var view = new RevitAddIn1View(viewModel);
            view.Show(UiApplication.MainWindowHandle);
        }
    }
}