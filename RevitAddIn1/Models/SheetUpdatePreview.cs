namespace RevitAddIn1.Models
{
    /// <summary>
    /// Preview of sheet data showing what will be updated in the UI.
    /// Used for displaying sheets in the DataGrid before populating parameters.
    /// </summary>
    public class SheetUpdatePreview
    {
        /// <summary>
        /// The Revit sheet number (e.g., "A101")
        /// </summary>
        public string SheetNumber { get; set; }

        /// <summary>
        /// The Revit sheet name (e.g., "Ground Floor Plan - Villa THC-V5-018")
        /// </summary>
        public string SheetName { get; set; }

        /// <summary>
        /// The Villa ID extracted from the sheet name (e.g., "THC-V5-018")
        /// </summary>
        public string ExtractedVillaId { get; set; }

        /// <summary>
        /// Alias property for XAML binding (binds to ExtractedVillaId)
        /// </summary>
        public string VillaId => ExtractedVillaId;

        /// <summary>
        /// True if matching villa data was found in the CSV
        /// </summary>
        public bool HasMatch { get; set; }

        /// <summary>
        /// The matched villa data from the CSV file (if HasMatch is true)
        /// </summary>
        public VillaSheetData MatchedData { get; set; }

        /// <summary>
        /// Text to display in the Status column: "✓ Matched" or "✗ No Match"
        /// </summary>
        public string MatchStatusText => HasMatch ? "✓ Matched" : "✗ No Match";
    }
}