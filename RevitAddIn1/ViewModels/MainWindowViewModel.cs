using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using RevitAddin1.Themes;
using WpfPoint = System.Windows.Point;
using WpfColor = System.Windows.Media.Color;
using WpfColors = System.Windows.Media.Colors;

namespace RevitAddin1.ViewModels
{
    public sealed class MainWindowViewModel : ObservableObject
    {
        private bool _isLightTheme;
        private LightThemeStyle _lightThemeStyle = LightThemeStyle.ClassicGray;
        private Window _currentWindow;

        public ICommand CloseWindow { get; }
        public ICommand MaximizeRestoreCommand { get; }
        public ICommand MinimizeWindow { get; }
        public ICommand DragWindowCommand { get; }
        public ICommand BackCommand { get; }
        public ICommand NextCommand { get; }
        public ICommand CycleLightThemeCommand { get; }
        public ICommand LoadedCommand { get; }
        public ICommand ThemeToggleCommand { get; }
        public bool IsLightTheme
        {
            get => _isLightTheme;
            set
            {
                System.Diagnostics.Debug.WriteLine($"IsLightTheme changing from {_isLightTheme} to {value}");
                if (_isLightTheme != value)
                {
                    _isLightTheme = value;
                    OnPropertyChanged();
                    UpdateTheme(value);
                }
            }
        }

        public LightThemeStyle LightThemeStyle
        {
            get => _lightThemeStyle;
            set
            {
                if (_lightThemeStyle != value)
                {
                    _lightThemeStyle = value;
                    OnPropertyChanged();
                    // If currently in light theme, update immediately
                    if (_isLightTheme)
                    {
                        UpdateTheme(true);
                    }
                }
            }
        }

        public string CurrentLightThemeName => _lightThemeStyle.ToString();

        public MainWindowViewModel()
        {
            CloseWindow = new RelayCommand<object>(ExecuteClose);
            MaximizeRestoreCommand = new RelayCommand<object>(ExecuteMaximizeRestore);
            MinimizeWindow = new RelayCommand<object>(ExecuteMinimize);
            DragWindowCommand = new RelayCommand<object>(ExecuteDragWindow);
            BackCommand = new RelayCommand(ExecuteBack);
            NextCommand = new RelayCommand(ExecuteNext);
            CycleLightThemeCommand = new RelayCommand(ExecuteCycleLightTheme);
            LoadedCommand = new RelayCommand(ExecuteLoaded);
            ThemeToggleCommand = new RelayCommand<object>(ExecuteThemeToggle);

            // Initialize with dark theme by default
            _isLightTheme = false;
        }

        public void SetWindow(Window window)
        {
            _currentWindow = window;
        }

        public void UpdateTheme(bool isLight)
        {
            System.Diagnostics.Debug.WriteLine($"UpdateTheme called with isLight: {isLight}, style: {_lightThemeStyle}");

            try
            {
                // Try to get resources from the current window first, then fall back to Application
                ResourceDictionary resources = null;

                if (_currentWindow?.Resources != null && _currentWindow.Resources.MergedDictionaries.Count > 0)
                {
                    resources = _currentWindow.Resources.MergedDictionaries[0];
                }
                else if (Application.Current?.Resources != null)
                {
                    resources = Application.Current.Resources;
                }

                if (resources == null)
                {
                    System.Diagnostics.Debug.WriteLine("No resources found for theme update");
                    return;
                }

                System.Diagnostics.Debug.WriteLine($"Updating theme in resources with {resources.Count} items");

                // Define theme colors based on selected style
                var themeColors = isLight ? GetLightThemeColors(_lightThemeStyle) : GetDarkThemeColors();

                // Update the theme colors
                foreach (var colorPair in themeColors)
                {
                    if (resources.Contains(colorPair.Key))
                    {
                        resources[colorPair.Key] = colorPair.Value;
                    }
                    else
                    {
                        resources.Add(colorPair.Key, colorPair.Value);
                    }
                }

                System.Diagnostics.Debug.WriteLine($"Theme updated successfully to {(isLight ? $"Light ({_lightThemeStyle})" : "Dark")}");

                // Force UI refresh if we have a window reference
                if (_currentWindow != null)
                {
                    _currentWindow.InvalidateVisual();
                    _currentWindow.UpdateLayout();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Theme switching error: {ex.Message}");
            }
        }

        private Dictionary<string, WpfColor> GetDarkThemeColors()
        {
            return new Dictionary<string, WpfColor>
            {
                ["ThemePrimaryDarkColor"] = WpfColor.FromRgb(0x1A, 0x33, 0x33),
                ["ThemeSecondaryColor"] = WpfColor.FromRgb(0x2D, 0x5A, 0x5A),
                ["ThemeWindowGradient1"] = WpfColor.FromRgb(0x51, 0x6B, 0x6E),
                ["ThemeWindowGradient2"] = WpfColor.FromRgb(0x2D, 0x44, 0x47),
                ["ThemeWindowGradient3"] = WpfColor.FromRgb(0x13, 0x28, 0x2B),
                ["ThemeTextColor"] = WpfColors.White,
                ["ThemeContentBackground"] = WpfColors.White,
                ["ThemeContentText"] = WpfColors.Black,
                ["TabHoverColor"] = WpfColor.FromRgb(0x4A, 0x7A, 0x7A), // Teal hover for dark theme
                ["ButtonHoverColor"] = WpfColor.FromRgb(0x3A, 0x6A, 0x6A) // Darker teal for buttons
            };
        }

        private Dictionary<string, WpfColor> GetLightThemeColors(LightThemeStyle style)
        {
            Dictionary<string, WpfColor> colorDict;

            // Use traditional switch statement for .NET Framework compatibility
            switch (style)
            {
                case LightThemeStyle.ClassicGray:
                    colorDict = LightThemeVariations.GetClassicGrayGradient();
                    break;
                case LightThemeStyle.BlueGray:
                    colorDict = LightThemeVariations.GetBlueGrayGradient();
                    break;
                case LightThemeStyle.WarmGray:
                    colorDict = LightThemeVariations.GetWarmGrayGradient();
                    break;
                case LightThemeStyle.Steel:
                    colorDict = LightThemeVariations.GetSteelGradient();
                    break;
                default:
                    colorDict = LightThemeVariations.GetClassicGrayGradient();
                    break;
            }

            return colorDict;
        }

        private void ExecuteCycleLightTheme()
        {
            // Cycle through light theme styles - Fixed for .NET Framework compatibility
            var values = (LightThemeStyle[])Enum.GetValues(typeof(LightThemeStyle));
            var currentIndex = Array.IndexOf(values, _lightThemeStyle);
            var nextIndex = (currentIndex + 1) % values.Length;
            LightThemeStyle = values[nextIndex];

            System.Diagnostics.Debug.WriteLine($"Cycled to light theme: {_lightThemeStyle}");
        }

        private void ExecuteMinimize(object obj)
        {
            if (obj is Window window)
                window.WindowState = WindowState.Minimized;
        }

        private void ExecuteMaximizeRestore(object obj)
        {
            if (obj is Window window)
            {
                window.WindowState = window.WindowState == WindowState.Maximized
                    ? WindowState.Normal
                    : WindowState.Maximized;
            }
        }

        private void ExecuteClose(object obj)
        {
            if (obj is Window window)
                window.Close();
        }

        private void ExecuteDragWindow(object obj)
        {
            if (obj is Window window && Mouse.LeftButton == MouseButtonState.Pressed)
            {
                // Prevent dragging when maximized
                if (window.WindowState == WindowState.Maximized)
                {
                    // Get the mouse position relative to the window
                    WpfPoint mousePos = Mouse.GetPosition(window);
                    // Calculate the relative position as a percentage
                    double percentX = mousePos.X / window.ActualWidth;
                    // Restore the window first
                    window.WindowState = WindowState.Normal;
                    // Reposition the mouse to maintain relative position
                    var screenPos = window.PointToScreen(mousePos);
                    window.Left = screenPos.X - (window.ActualWidth * percentX);
                    window.Top = screenPos.Y - mousePos.Y;
                }
                try
                {
                    window.DragMove();
                }
                catch (InvalidOperationException)
                {
                    // Handle the case where mouse is not pressed
                    // This can happen in some edge cases
                }
            }
        }

        private void ExecuteBack()
        {
            // Implement your back navigation logic here
        }

        private void ExecuteNext()
        {
            // Implement your next navigation logic here
        }
        private void ExecuteLoaded()
        {
            UpdateTheme(_isLightTheme);
        }

        private void ExecuteThemeToggle(object param)
        {
            if (param is bool isLight)
            {
                IsLightTheme = isLight;
            }
        }
    }
}