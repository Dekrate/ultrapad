using RectifyPad;
using RectifyPad;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Windows.Storage;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Navigation;

namespace WordPad.WordPadUI
{
    public sealed partial class Pageprop : ContentDialog
    {
        public Dictionary<string, (double Width, double Height)> paperSizes;
        private Thickness currentMargins;
        private bool isOrientationChanged = false;
        
        // Debug logger
        private static async void LogDebug(string message)
        {
            try
            {
                var folder = Windows.Storage.ApplicationData.Current.LocalFolder;
                var file = await folder.CreateFileAsync("pageprop_debug.txt", Windows.Storage.CreationCollisionOption.OpenIfExists);
                await Windows.Storage.FileIO.AppendTextAsync(file, $"{DateTime.Now:HH:mm:ss.fff} - {message}\n");
            }
            catch { }
        }
        
        public Pageprop()
        {
            InitializeComponent();
            LogDebug("Pageprop constructor called");
            LoadUI();
        }

        private void LoadUI()
        {
            var settings = ApplicationData.Current.LocalSettings;

            // Define the dimensions for each paper size based on A4 as a reference
            paperSizes = new Dictionary<string, (double Width, double Height)>
            {
                { "A3", (165 * 297 / 210, 165 * 210 / 297) },
                { "A4", (165, 120) },
                { "B5_1", (120 * 176 / 250, 165 * 250 / 176) },
                { "B5_2", (120 * 176 / 250, 165 * 250 / 176) },
                { "Executive", (120 * 184 / 215, 165 * 215 / 184) },
                { "Legal", (120 * 216 / 356, 165 * 356 / 216) },
                { "Letter", (120 * 216 / 279, 165 * 279 / 216) },
                { "Tabloid", (120 * 279 / 432, 165 * 432 / 279) }
            };

            if (settings.Values.TryGetValue("papersize", out object value))
            {
                string orientation = (string)settings.Values["orientation"];
                string selectedPaperSize = value.ToString();

                if (paperSizes.TryGetValue(selectedPaperSize, out var dimensions))
                {
                    SetPaperSizeAndOrientation(dimensions.Width, dimensions.Height, orientation);
                    PaperTypeCombo.SelectedIndex = paperSizes.Keys.ToList().IndexOf(selectedPaperSize);
                }
            }

            // Load margin values and set limits
            LoadMarginValues();

            // Load the Print Page Numbers setting
            LoadPrintPageNumbersSetting();

            // Load the saved unit value and set ComboBox
            string unit = (string)Windows.Storage.ApplicationData.Current.LocalSettings.Values["unitSetting"] ?? "Centimeters";
            
            // Set ComboBox selection
            foreach (ComboBoxItem item in UnitComboBox.Items)
            {
                if (item.Tag.ToString() == unit)
                {
                    UnitComboBox.SelectedItem = item;
                    break;
                }
            }
            
            UpdateUnitVisibility(unit);
        }

        private void SetPaperSizeAndOrientation(double width, double height, string orientation)
        {
            // Swap width and height if orientation is Landscape
            if (orientation == "Landscape")
            {
                double temp = width;
                width = height;
                height = temp;
                isOrientationChanged = true;
            }

            Paper.Width = width;
            Paper.Height = height;

            // Update the exampletextgrid margin
            //UpdateMarginPreview();

            // Update the orientation radio buttons
            orientationportait.IsChecked = orientation == "Portrait";
            orientationlandscape.IsChecked = orientation == "Landscape";
        }

        private void LoadMarginValues()
        {
            LogDebug("=== LoadMarginValues START ===");
            
            // Load margin values and set limits
            string unit = (string)Windows.Storage.ApplicationData.Current.LocalSettings.Values["unitSetting"] ?? "Centimeters";
            LogDebug($"Unit from settings: {unit}");
            LogDebug($"LeftMarginTextBox null: {LeftMarginTextBox == null}");
            LogDebug($"RightMarginTextBox null: {RightMarginTextBox == null}");
            LogDebug($"TopMarginTextBox null: {TopMarginTextBox == null}");
            LogDebug($"BottomMarginTextBox null: {BottomMarginTextBox == null}");
            
            double maxMargin = 100.0; // Set a maximum margin value

            LoadAndLimitMarginValue(LeftMarginTextBox, "pagesetupLmargin", unit, maxMargin);
            LoadAndLimitMarginValue(RightMarginTextBox, "pagesetupRmargin", unit, maxMargin);
            LoadAndLimitMarginValue(TopMarginTextBox, "pagesetupTmargin", unit, maxMargin);
            LoadAndLimitMarginValue(BottomMarginTextBox, "pagesetupBmargin", unit, maxMargin);

            // Show correct unit label
            UpdateUnitVisibility(unit);
            
            LogDebug($"LeftMarginTextBox.Text after: '{LeftMarginTextBox?.Text}'");
            LogDebug($"RightMarginTextBox.Text after: '{RightMarginTextBox?.Text}'");
            LogDebug("=== LoadMarginValues END ===");

            // Update the exampletextgrid margin based on the loaded values
            //UpdateMarginPreview();
        }

        private void UpdateUnitVisibility(string unit)
        {
            // Unit labels removed - unit is now shown in ComboBox
        }

        private void LoadAndLimitMarginValue(TextBox textBox, string settingKey, string unit, double maxMargin)
        {
            var settings = ApplicationData.Current.LocalSettings;

            // Default margin is 30 pixels (30/96 inches, then convert to target unit)
            double defaultMarginInches = 30.0 / 96.0; // 30 pixels = 0.3125 inches
            double defaultMargin = ConvertToUnit(defaultMarginInches, unit ?? "Inches");
            
            if (settings.Values.TryGetValue(settingKey, out object value))
            {
                Debug.WriteLine("unitsetting!" + value);
                if (double.TryParse(value.ToString(), out double margin))
                {
                    textBox.Text = margin.ToString("0.##").TrimEnd('0').TrimEnd('.');
                }
                else
                {
                    textBox.Text = defaultMargin.ToString("0.##").TrimEnd('0').TrimEnd('.');
                }
            }
            else
            {
                // Set default margin value
                textBox.Text = defaultMargin.ToString("0.##").TrimEnd('0').TrimEnd('.');
            }
        }

        private void UpdateMarginPreview()
        {
            try
            {
                double left = double.Parse(LeftMarginTextBox.Text);
                double right = double.Parse(RightMarginTextBox.Text);
                double top = double.Parse(TopMarginTextBox.Text);
                double bottom = double.Parse(BottomMarginTextBox.Text);

                string unit = (string)Windows.Storage.ApplicationData.Current.LocalSettings.Values["unitSetting"];

                double maxWidth = exampletextgrid.Width;
                double maxHeight = exampletextgrid.Height;

                double maxLeftMargin = maxWidth - ConvertToUnit(right, unit);
                double maxRightMargin = maxWidth - ConvertToUnit(left, unit);
                double maxTopMargin = maxHeight - ConvertToUnit(bottom, unit);
                double maxBottomMargin = maxHeight - ConvertToUnit(top, unit);

                double finalLeftMargin = Math.Max(0, Math.Min(ConvertToUnit(left, unit), maxLeftMargin));
                double finalRightMargin = Math.Max(0, Math.Min(ConvertToUnit(right, unit), maxRightMargin));
                double finalTopMargin = Math.Max(0, Math.Min(ConvertToUnit(top, unit), maxTopMargin));
                double finalBottomMargin = Math.Max(0, Math.Min(ConvertToUnit(bottom, unit), maxBottomMargin));

                currentMargins = new Thickness(
                    finalLeftMargin,
                    finalTopMargin,
                    finalRightMargin,
                    finalBottomMargin);

                exampletextgrid.Margin = currentMargins;
                Debug.WriteLine(currentMargins.ToString());
                Debug.WriteLine(maxLeftMargin.ToString());
            }
            catch (Exception ex)
            {
                // Handle any exceptions that might occur during parsing or margin calculation
                Debug.WriteLine("An error occurred: " + ex.Message);
            }
        }

        private void LoadPrintPageNumbersSetting()
        {
            string no = "no";
            var settings = ApplicationData.Current.LocalSettings;
            if (settings.Values.TryGetValue("isprintpagenumbers", out object value))
            {
                string yesorno = value.ToString();
                if (yesorno != null)
                {
                    if (yesorno != no)
                    {
                        printpagenumbers.IsChecked = true;
                    }
                }
            }
        }

        private void orientationportait_Checked(object sender, RoutedEventArgs e)
        {
            if (isOrientationChanged)
            {
                // Swap width and height back to Portrait orientation
                double temp = Paper.Width;
                Paper.Width = Paper.Height;
                Paper.Height = temp;
                isOrientationChanged = false;
            }

            //UpdateMarginPreview();
        }

        private void orientationlandscape_Checked(object sender, RoutedEventArgs e)
        {
            if (!isOrientationChanged)
            {
                // Swap width and height for Landscape orientation
                double temp = Paper.Width;
                Paper.Width = Paper.Height;
                Paper.Height = temp;
                isOrientationChanged = true;
            }

            //UpdateMarginPreview();
        }

        private double ConvertToUnit(double value, string unit)
        {
            switch (unit)
            {
                case "Inches":
                    return value;
                case "Centimeters":
                    return value * 2.54; // Convert inches to centimeters
                case "Points":
                    return value * 72; // Convert inches to points
                case "Picas":
                    return value * 6; // Convert inches to picas
                default:
                    return value; // Default to inches
            }
        }

        private double ConvertFromUnit(double value, string unit)
        {
            switch (unit)
            {
                case "Inches":
                    return value;
                case "Centimeters":
                    return value / 2.54; // Convert centimeters to inches
                case "Points":
                    return value / 72; // Convert points to inches
                case "Picas":
                    return value / 6; // Convert picas to inches
                default:
                    return value; // Default to inches
            }
        }

        private void PaperTypeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (PaperTypeCombo.SelectedItem != null)
            {
                string selectedPaperSize = (PaperTypeCombo.SelectedItem as ComboBoxItem).Content.ToString();
                if (paperSizes.TryGetValue(selectedPaperSize, out var dimensions))
                {
                    double width = dimensions.Width;
                    double height = dimensions.Height;

                    // Calculate the new width and height based on proportions
                    double originalWidth = 812; // Original RichEditBox width
                    double originalHeight = 1151; // Original RichEditBox height

                    if (width > height)
                    {
                        // Landscape paper size, adjust height while maintaining proportions
                        double scaleFactor = height / originalHeight;
                        height = dimensions.Height;
                        width = originalWidth * scaleFactor;
                    }
                    else
                    {
                        // Portrait paper size, adjust width while maintaining proportions
                        double scaleFactor = width / originalWidth;
                        width = dimensions.Width;
                        height = originalHeight * scaleFactor;
                    }

                    // Set the size of the Paper grid
                    Paper.Width = width;
                    Paper.Height = height;
                }
            }
        }

        private void UnitComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (UnitComboBox.SelectedItem is ComboBoxItem selectedItem)
            {
                string newUnit = selectedItem.Tag.ToString();
                string oldUnit = (string)Windows.Storage.ApplicationData.Current.LocalSettings.Values["unitSetting"] ?? "Centimeters";
                
                // Convert current margin values to new unit
                if (double.TryParse(LeftMarginTextBox.Text, out double left))
                    LeftMarginTextBox.Text = ConvertMarginValue(left, oldUnit, newUnit).ToString("0.##").TrimEnd('0').TrimEnd('.');
                
                if (double.TryParse(RightMarginTextBox.Text, out double right))
                    RightMarginTextBox.Text = ConvertMarginValue(right, oldUnit, newUnit).ToString("0.##").TrimEnd('0').TrimEnd('.');
                
                if (double.TryParse(TopMarginTextBox.Text, out double top))
                    TopMarginTextBox.Text = ConvertMarginValue(top, oldUnit, newUnit).ToString("0.##").TrimEnd('0').TrimEnd('.');
                
                if (double.TryParse(BottomMarginTextBox.Text, out double bottom))
                    BottomMarginTextBox.Text = ConvertMarginValue(bottom, oldUnit, newUnit).ToString("0.##").TrimEnd('0').TrimEnd('.');
                
                // Update visibility of unit labels
                UpdateUnitVisibility(newUnit);
                
                // Save new unit setting
                Windows.Storage.ApplicationData.Current.LocalSettings.Values["unitSetting"] = newUnit;
            }
        }
        
        private double ConvertMarginValue(double value, string fromUnit, string toUnit)
        {
            // First convert to inches
            double inches;
            switch (fromUnit)
            {
                case "Centimeters":
                    inches = value / 2.54;
                    break;
                case "Points":
                    inches = value / 72.0;
                    break;
                case "Picas":
                    inches = value / 6.0;
                    break;
                default:
                    inches = value; // Inches
                    break;
            }
            
            // Then convert from inches to target unit
            switch (toUnit)
            {
                case "Centimeters":
                    return inches * 2.54;
                case "Points":
                    return inches * 72.0;
                case "Picas":
                    return inches * 6.0;
                default:
                    return inches; // Inches
            }
        }
    }
}
