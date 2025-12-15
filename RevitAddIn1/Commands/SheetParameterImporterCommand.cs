using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Nice3point.Revit.Toolkit.External;
using RevitAddIn1.Models;  // ✅ ADD THIS LINE!
using RevitAddIn1.ViewModels;
using RevitAddIn1.Views;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;

namespace RevitAddIn1.Commands
{
    [UsedImplicitly]
    [Transaction(TransactionMode.Manual)]
    public class SheetParameterImporterCommand : ExternalCommand
    {
        public override void Execute()
        {
            var viewModel = new SheetParameterImporterViewModel(UiDocument);
            var view = new SheetParameterImporterView(viewModel);
            view.ShowDialog();
        }
    }

    /// <summary>
    /// Service class to handle Excel reading and sheet parameter population
    /// </summary>
    public class SheetParameterImporterService
    {
        private readonly UIDocument _uidoc;
        private readonly Document _doc;
        private StringBuilder _debugLog;

        public SheetParameterImporterService(UIDocument uidoc)
        {
            _uidoc = uidoc;
            _doc = uidoc.Document;
            _debugLog = new StringBuilder();
        }

        /// <summary>
        /// Reads villa data from Excel/CSV file - WORKS WITH ANY COLUMNS!
        /// </summary>
        public Dictionary<string, VillaSheetData> ReadExcelData(string filePath)
        {
            var villaData = new Dictionary<string, VillaSheetData>();

            try
            {
                var lines = File.ReadAllLines(filePath);

                if (lines.Length < 2)
                {
                    MessageBox.Show("Excel file is empty or has no data rows.", "Error",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return villaData;
                }

                // Parse header to find ALL column indices
                var header = ParseCsvLine(lines[0]);
                var columnMap = new Dictionary<string, int>();

                _debugLog.AppendLine("=== CSV COLUMNS FOUND ===");
                for (int i = 0; i < header.Length; i++)
                {
                    columnMap[header[i].Trim().ToUpper()] = i;
                    _debugLog.AppendLine($"Column {i}: '{header[i].Trim()}'");
                }

                // Find the ID column (try multiple possible names)
                string idColumn = null;
                foreach (var possibleName in new[] { "DEVELOPER PLOT_ID", "DEVELOPER_PLOT_ID", "PLOT NUMBER",
                                                      "PLOT_NUMBER", "PLOT ID", "PLOT_ID", "ID" })
                {
                    if (columnMap.ContainsKey(possibleName))
                    {
                        idColumn = possibleName;
                        _debugLog.AppendLine($"\n✓ ID Column found: '{possibleName}'");
                        break;
                    }
                }

                if (idColumn == null)
                {
                    MessageBox.Show("Could not find ID column. Looking for: DEVELOPER PLOT_ID, PLOT NUMBER, or PLOT ID",
                        "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    return villaData;
                }

                // Parse ALL data rows
                for (int i = 1; i < lines.Length; i++)
                {
                    var values = ParseCsvLine(lines[i]);

                    if (values.Length == 0) continue;

                    // Get the plot ID
                    var plotNumber = GetValue(values, columnMap, idColumn);

                    if (string.IsNullOrWhiteSpace(plotNumber)) continue;

                    var data = new VillaSheetData(plotNumber.Trim());

                    // Store ALL columns in the dictionary
                    for (int j = 0; j < header.Length; j++)
                    {
                        if (j < values.Length && !string.IsNullOrWhiteSpace(values[j]))
                        {
                            string columnName = header[j].Trim();
                            data.Parameters[columnName] = values[j].Trim();
                        }
                    }

                    villaData[plotNumber.Trim().ToUpper()] = data;
                }

                MessageBox.Show($"Loaded {villaData.Count} records with {header.Length} columns",
                    "Data Loaded", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error reading Excel file: {ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }

            return villaData;
        }

        /// <summary>
        /// Parses a CSV line handling quoted values
        /// </summary>
        private string[] ParseCsvLine(string line)
        {
            var values = new List<string>();
            var currentValue = "";
            bool inQuotes = false;

            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];

                if (c == '"')
                {
                    inQuotes = !inQuotes;
                }
                else if (c == ',' && !inQuotes)
                {
                    values.Add(currentValue.Trim());
                    currentValue = "";
                }
                else
                {
                    currentValue += c;
                }
            }

            values.Add(currentValue.Trim());
            return values.ToArray();
        }

        /// <summary>
        /// Gets value from CSV row by column name
        /// </summary>
        private string GetValue(string[] values, Dictionary<string, int> columnMap, string columnName)
        {
            if (columnMap.TryGetValue(columnName, out int index) && index < values.Length)
            {
                return values[index];
            }
            return null;
        }

        /// <summary>
        /// Extracts villa identifier from sheet name
        /// </summary>
        public string ExtractVillaIdentifier(string sheetName)
        {
            if (string.IsNullOrWhiteSpace(sheetName))
                return null;

            string cleaned = sheetName.Trim();

            // Remove "plot" prefix if it exists (case-insensitive)
            if (cleaned.StartsWith("plot ", StringComparison.OrdinalIgnoreCase))
            {
                cleaned = cleaned.Substring(5).Trim(); // Remove "plot " (5 characters)
            }

            // Try regex pattern for villa IDs like THC-V6-003
            var villaIdPattern = @"[A-Z]+[-][A-Z0-9]+[-][0-9]+";
            var match = Regex.Match(cleaned, villaIdPattern, RegexOptions.IgnoreCase);

            if (match.Success)
            {
                return match.Value.ToUpper();
            }

            // Fallback: Split by " - " and find the part that looks like an ID
            string[] mainParts = cleaned.Split(new[] { " - " }, StringSplitOptions.RemoveEmptyEntries);

            foreach (var mainPart in mainParts)
            {
                string trimmedPart = mainPart.Trim();

                // Skip pure numbers
                if (Regex.IsMatch(trimmedPart, @"^\d+$"))
                    continue;

                // Skip common sheet description words
                string lowerPart = trimmedPart.ToLower();
                if (lowerPart.Contains("cover") || lowerPart.Contains("sheet") ||
                    lowerPart.Contains("setting") || lowerPart.Contains("area") ||
                    lowerPart.Contains("calculation") || lowerPart.Contains("document") ||
                    lowerPart.Contains("project") || lowerPart == "out")
                    continue;

                // Look for pattern with at least 2 hyphens and contains both letters and numbers
                if (trimmedPart.Contains("-") && trimmedPart.Count(c => c == '-') >= 2)
                {
                    if (Regex.IsMatch(trimmedPart, @"[A-Z]", RegexOptions.IgnoreCase) &&
                        Regex.IsMatch(trimmedPart, @"\d"))
                    {
                        return trimmedPart.ToUpper();
                    }
                }
            }

            // Last fallback: Find any part with hyphens that looks like a villa ID
            var partsWithHyphens = mainParts
                .Where(p => p.Contains("-"))
                .Where(p => p.Length >= 5)
                .Where(p => Regex.IsMatch(p, @"[A-Z]", RegexOptions.IgnoreCase))
                .Where(p => Regex.IsMatch(p, @"\d"))
                .OrderByDescending(p => p.Length)
                .FirstOrDefault();

            return partsWithHyphens?.Trim().ToUpper();
        }

        /// <summary>
        /// Populates sheet parameters from Excel data - WITH DETAILED DEBUGGING!
        /// </summary>
        public int PopulateSheetParameters(Dictionary<string, VillaSheetData> villaData)
        {
            _debugLog.Clear();
            _debugLog.AppendLine("=== SHEET PARAMETER UPDATE DEBUG LOG ===\n");

            int updatedCount = 0;
            int totalMatched = 0;
            var sheets = new FilteredElementCollector(_doc)
                .OfClass(typeof(ViewSheet))
                .Cast<ViewSheet>()
                .ToList();

            // First, get ALL available parameters from the first matched sheet for debugging
            ViewSheet sampleSheet = null;
            foreach (var sheet in sheets)
            {
                string villaId = ExtractVillaIdentifier(sheet.Name);
                if (string.IsNullOrEmpty(villaId))
                    villaId = ExtractVillaIdentifier(sheet.SheetNumber);

                if (!string.IsNullOrEmpty(villaId) && villaData.ContainsKey(villaId))
                {
                    sampleSheet = sheet;
                    break;
                }
            }

            if (sampleSheet != null)
            {
                _debugLog.AppendLine($"=== SAMPLE SHEET: {sampleSheet.SheetNumber} - {sampleSheet.Name} ===\n");
                _debugLog.AppendLine("Available Parameters on this sheet:");

                foreach (Parameter param in sampleSheet.Parameters)
                {
                    if (!param.IsReadOnly)
                    {
                        _debugLog.AppendLine($"  ✓ '{param.Definition.Name}' (Type: {param.StorageType})");
                    }
                }
                _debugLog.AppendLine();
            }

            using (Transaction trans = new Transaction(_doc, "Update Sheet Parameters"))
            {
                trans.Start();

                foreach (var sheet in sheets)
                {
                    string sheetName = sheet.Name;
                    string villaId = ExtractVillaIdentifier(sheetName);

                    if (string.IsNullOrEmpty(villaId))
                    {
                        villaId = ExtractVillaIdentifier(sheet.SheetNumber);
                    }

                    if (string.IsNullOrEmpty(villaId))
                    {
                        continue;
                    }

                    // Find matching data in Excel
                    if (villaData.TryGetValue(villaId, out VillaSheetData data))
                    {
                        totalMatched++;
                        bool updated = false;

                        _debugLog.AppendLine($"\n--- Processing Sheet: {sheet.SheetNumber} (Villa: {villaId}) ---");

                        // Try to update EVERY column from Excel to matching Revit parameter
                        foreach (var kvp in data.Parameters)
                        {
                            string columnName = kvp.Key;
                            string columnValue = kvp.Value;

                            _debugLog.AppendLine($"  Trying CSV column: '{columnName}' = '{columnValue}'");

                            // Try exact match first
                            if (SetSheetParameterByName(sheet, columnName, columnValue))
                            {
                                _debugLog.AppendLine($"    ✓ SUCCESS: Exact match!");
                                updated = true;
                                continue;
                            }

                            // Try common variations
                            var variations = new[]
                            {
                                columnName.Replace("_", " "),  // DEVELOPER_PLOT_ID → DEVELOPER PLOT ID
                                columnName.Replace(" ", "_"),  // SUPER PLOT NO. → SUPER_PLOT_NO.
                                columnName.Replace(".", ""),   // SUPER PLOT NO. → SUPER PLOT NO
                                columnName.Replace("_", ""),   // DEVELOPER_PLOT_ID → DEVELOPERPLOTID
                                ToPascalCase(columnName),      // DEVELOPER_PLOT_ID → DeveloperPlotId
                                columnName.Replace(" NO", " Number"), // PLOT NO → PLOT Number
                                columnName.Replace("NO.", "Number"),   // NO. → Number
                                columnName.ToLower(),          // Try lowercase
                                columnName.Replace(" ", "")    // Remove all spaces
                            };

                            bool foundMatch = false;
                            foreach (var variation in variations)
                            {
                                if (SetSheetParameterByName(sheet, variation, columnValue))
                                {
                                    _debugLog.AppendLine($"    ✓ SUCCESS: Matched as '{variation}'");
                                    updated = true;
                                    foundMatch = true;
                                    break;
                                }
                            }

                            if (!foundMatch)
                            {
                                _debugLog.AppendLine($"    ✗ FAILED: No matching parameter found");
                            }
                        }

                        if (updated)
                        {
                            updatedCount++;
                            _debugLog.AppendLine($"  ✓ Sheet updated successfully!");
                        }
                        else
                        {
                            _debugLog.AppendLine($"  ✗ No parameters were updated for this sheet");
                        }
                    }
                }

                trans.Commit();
            }

            // Save debug log to file
            try
            {
                string desktopPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
                string logPath = Path.Combine(desktopPath, $"SheetParameterImporter_DebugLog_{DateTime.Now:yyyyMMdd_HHmmss}.txt");
                File.WriteAllText(logPath, _debugLog.ToString());

                _debugLog.AppendLine($"\n\n=== SUMMARY ===");
                _debugLog.AppendLine($"Total sheets with matched Villa IDs: {totalMatched}");
                _debugLog.AppendLine($"Sheets successfully updated: {updatedCount}");
                _debugLog.AppendLine($"\nDebug log saved to: {logPath}");

                MessageBox.Show(_debugLog.ToString(), "Debug Log",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Could not save debug log: {ex.Message}\n\n{_debugLog}",
                    "Debug Info", MessageBoxButton.OK, MessageBoxImage.Information);
            }

            return updatedCount;
        }

        /// <summary>
        /// Converts string to PascalCase
        /// </summary>
        private string ToPascalCase(string text)
        {
            var words = text.Split(new[] { ' ', '_', '-', '.' }, StringSplitOptions.RemoveEmptyEntries);
            return string.Join("", words.Select(w =>
                char.ToUpper(w[0]) + w.Substring(1).ToLower()));
        }

        /// <summary>
        /// Sets a sheet parameter value by trying the parameter name
        /// </summary>
        private bool SetSheetParameterByName(ViewSheet sheet, string parameterName, string value)
        {
            try
            {
                Parameter param = sheet.LookupParameter(parameterName);

                if (param != null && !param.IsReadOnly)
                {
                    param.Set(value);
                    return true;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error setting parameter {parameterName}: {ex.Message}");
            }

            return false;
        }

        /// <summary>
        /// Gets preview of what will be updated
        /// </summary>
        public List<SheetUpdatePreview> GetUpdatePreview(Dictionary<string, VillaSheetData> villaData)
        {
            var preview = new List<SheetUpdatePreview>();

            // DEBUG: Show what's in the villa data dictionary
            _debugLog.Clear();
            _debugLog.AppendLine("=== VILLA DATA IN DICTIONARY ===");
            foreach (var key in villaData.Keys.Take(10))
            {
                _debugLog.AppendLine($"Key: '{key}'");
            }
            _debugLog.AppendLine($"Total villa data entries: {villaData.Count}\n");

            var sheets = new FilteredElementCollector(_doc)
                .OfClass(typeof(ViewSheet))
                .Cast<ViewSheet>()
                .ToList();

            _debugLog.AppendLine("=== SHEET EXTRACTION ===");

            foreach (var sheet in sheets)
            {
                string sheetName = sheet.Name;
                string sheetNumber = sheet.SheetNumber;
                string villaId = ExtractVillaIdentifier(sheetName);

                if (string.IsNullOrEmpty(villaId))
                {
                    villaId = ExtractVillaIdentifier(sheetNumber);
                }

                bool hasMatch = !string.IsNullOrEmpty(villaId) && villaData.ContainsKey(villaId);

                // DEBUG: Log extraction results
                _debugLog.AppendLine($"Sheet: '{sheetName}'");
                _debugLog.AppendLine($"  Extracted ID: '{villaId ?? "NULL"}'");
                _debugLog.AppendLine($"  Has Match: {hasMatch}");
                if (!hasMatch && !string.IsNullOrEmpty(villaId))
                {
                    _debugLog.AppendLine($"  ❌ ID '{villaId}' NOT FOUND in dictionary!");
                }
                _debugLog.AppendLine();

                preview.Add(new SheetUpdatePreview
                {
                    SheetNumber = sheetNumber,
                    SheetName = sheetName,
                    ExtractedVillaId = villaId ?? "No ID Found",
                    HasMatch = hasMatch,
                    MatchedData = hasMatch ? villaData[villaId] : null
                });
            }

            // Show debug log
            MessageBox.Show(_debugLog.ToString(), "Debug: Villa ID Extraction",
                MessageBoxButton.OK, MessageBoxImage.Information);

            return preview;
        }
    }

}