using Autodesk.Revit.UI;
using Microsoft.Win32;
using Nice3point.Revit.Toolkit.External;
using RevitAddIn1.Commands;
using RevitAddIn1.Models;  // ✅ ADD THIS LINE!
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;

namespace RevitAddIn1.ViewModels
{
    public class SheetParameterImporterViewModel : INotifyPropertyChanged
    {
        private readonly UIDocument _uiDocument;
        private readonly SheetParameterImporterService _service;
        private Dictionary<string, VillaSheetData> _villaData;

        private string _selectedFilePath;
        private ObservableCollection<SheetUpdatePreview> _previewData;
        private bool _canPopulate;
        private int _totalSheets;
        private int _matchedSheets;
        private string _statusMessage;

        public SheetParameterImporterViewModel(UIDocument uiDocument)
        {
            _uiDocument = uiDocument;
            _service = new SheetParameterImporterService(uiDocument);

            PreviewData = new ObservableCollection<SheetUpdatePreview>();

            // Initialize commands
            BrowseFileCommand = new RelayCommand(BrowseFile);
            LoadDataCommand = new RelayCommand(LoadData, () => !string.IsNullOrEmpty(SelectedFilePath));
            PopulateParametersCommand = new RelayCommand(PopulateParameters, () => CanPopulate);

            // Window commands
            MinimizeWindowCommand = new RelayCommand<Window>(MinimizeWindow);
            MaximizeWindowCommand = new RelayCommand<Window>(MaximizeWindow);
            CloseWindowCommand = new RelayCommand<Window>(CloseWindow);
            DragWindowCommand = new RelayCommand<Window>(DragWindow);
        }

        #region Properties

        public string SelectedFilePath
        {
            get => _selectedFilePath;
            set
            {
                _selectedFilePath = value;
                OnPropertyChanged();
                ((RelayCommand)LoadDataCommand).RaiseCanExecuteChanged();
            }
        }

        public ObservableCollection<SheetUpdatePreview> PreviewData
        {
            get => _previewData;
            set
            {
                _previewData = value;
                OnPropertyChanged();
            }
        }

        public bool CanPopulate
        {
            get => _canPopulate;
            set
            {
                _canPopulate = value;
                OnPropertyChanged();
                ((RelayCommand)PopulateParametersCommand).RaiseCanExecuteChanged();
            }
        }

        public int TotalSheets
        {
            get => _totalSheets;
            set
            {
                _totalSheets = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(SuccessRateText));
            }
        }

        public int MatchedSheets
        {
            get => _matchedSheets;
            set
            {
                _matchedSheets = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(SuccessRateText));
            }
        }

        public string StatusMessage
        {
            get => _statusMessage;
            set
            {
                _statusMessage = value;
                OnPropertyChanged();
            }
        }

        public string SuccessRateText
        {
            get
            {
                if (TotalSheets == 0) return "0%";
                double rate = (double)MatchedSheets / TotalSheets * 100;
                return $"{rate:F0}%";
            }
        }

        #endregion

        #region Commands

        public ICommand BrowseFileCommand { get; }
        public ICommand LoadDataCommand { get; }
        public ICommand PopulateParametersCommand { get; }
        public ICommand MinimizeWindowCommand { get; }
        public ICommand MaximizeWindowCommand { get; }
        public ICommand CloseWindowCommand { get; }
        public ICommand DragWindowCommand { get; }

        #endregion

        #region Command Methods

        private void BrowseFile()
        {
            var openFileDialog = new OpenFileDialog
            {
                Filter = "Excel/CSV Files|*.xlsx;*.xls;*.csv|All Files|*.*",
                Title = "Select Villa Data File"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                SelectedFilePath = openFileDialog.FileName;
                StatusMessage = "File selected. Click 'Load Data' to continue.";
            }
        }

        private void LoadData()
        {
            try
            {
                StatusMessage = "Loading data...";

                // Read Excel data
                _villaData = _service.ReadExcelData(SelectedFilePath);

                if (_villaData == null || _villaData.Count == 0)
                {
                    StatusMessage = "No data found in file!";
                    MessageBox.Show("No data found in file!", "Warning",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Get preview
                var preview = _service.GetUpdatePreview(_villaData);

                PreviewData.Clear();
                foreach (var item in preview)
                {
                    PreviewData.Add(item);
                }

                // Update counters
                TotalSheets = preview.Count;
                MatchedSheets = preview.Count(p => p.HasMatch);

                // Enable populate button if we have matches
                CanPopulate = MatchedSheets > 0;

                StatusMessage = $"Loaded {_villaData.Count} records. Found {MatchedSheets} matching sheets.";

                MessageBox.Show(
                    $"Data loaded successfully!\n\n" +
                    $"Total records: {_villaData.Count}\n" +
                    $"Total sheets: {TotalSheets}\n" +
                    $"Matched sheets: {MatchedSheets}",
                    "Data Loaded",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error: {ex.Message}";
                MessageBox.Show($"Error loading file:\n\n{ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void PopulateParameters()
        {
            if (_villaData == null || _villaData.Count == 0)
            {
                MessageBox.Show("Please load data first!", "No Data",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                var result = MessageBox.Show(
                    $"This will update ALL matching sheet parameters.\n\n" +
                    $"Sheets to update: {MatchedSheets}\n\n" +
                    $"The flexible version will update ALL columns from your CSV,\n" +
                    $"regardless of which parameters exist.\n\n" +
                    $"Continue?",
                    "Confirm Update",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    StatusMessage = "Updating parameters...";

                    int updatedCount = _service.PopulateSheetParameters(_villaData);

                    StatusMessage = $"Successfully updated {updatedCount} sheets!";

                    MessageBox.Show(
                        $"Sheet parameters updated successfully!\n\n" +
                        $"Sheets updated: {updatedCount}\n\n" +
                        $"NOTE: The flexible version updated ALL matching parameters\n" +
                        $"from your CSV, regardless of checkbox settings.",
                        "Success",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error: {ex.Message}";
                MessageBox.Show($"Error updating parameters:\n\n{ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Window Commands
        private void MinimizeWindow(Window window)
        {
            if (window != null)
            {
                window.WindowState = WindowState.Minimized;
            }
        }

        private void MaximizeWindow(Window window)
        {
            if (window != null)
            {
                window.WindowState = window.WindowState == WindowState.Maximized
                    ? WindowState.Normal
                    : WindowState.Maximized;
            }
        }

        private void CloseWindow(Window window)
        {
            window?.Close();
        }

        private void DragWindow(Window window)
        {
            if (window != null && Mouse.LeftButton == MouseButtonState.Pressed)
            {
                window.DragMove();
            }
        }

        #endregion

        #region INotifyPropertyChanged

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        #endregion
    }

    #region RelayCommand

    /// <summary>
    /// Simple RelayCommand implementation for commands without parameters
    /// </summary>
    public class RelayCommand : ICommand
    {
        private readonly Action _execute;
        private readonly Func<bool> _canExecute;

        public RelayCommand(Action execute, Func<bool> canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        public event EventHandler CanExecuteChanged;

        public bool CanExecute(object parameter) => _canExecute?.Invoke() ?? true;

        public void Execute(object parameter) => _execute();

        public void RaiseCanExecuteChanged()
        {
            CanExecuteChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    /// Generic RelayCommand implementation for commands with parameters
    /// </summary>
    public class RelayCommand<T> : ICommand
    {
        private readonly Action<T> _execute;
        private readonly Func<T, bool> _canExecute;

        public RelayCommand(Action<T> execute, Func<T, bool> canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        public event EventHandler CanExecuteChanged;

        public bool CanExecute(object parameter)
        {
            if (parameter is T typedParameter)
            {
                return _canExecute?.Invoke(typedParameter) ?? true;
            }
            return _canExecute == null;
        }

        public void Execute(object parameter)
        {
            if (parameter is T typedParameter)
            {
                _execute(typedParameter);
            }
        }

        public void RaiseCanExecuteChanged()
        {
            CanExecuteChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    #endregion
}