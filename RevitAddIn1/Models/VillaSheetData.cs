using System.Collections.Generic;

namespace RevitAddIn1.Models
{
    /// <summary>
    /// Represents a single row of villa data from the CSV/Excel file.
    /// Stores all columns dynamically as a dictionary.
    /// </summary>
    public class VillaSheetData
    {
        /// <summary>
        /// The Villa ID extracted from the data (e.g., "THC-V5-018")
        /// </summary>
        public string VillaId { get; set; }

        /// <summary>
        /// All parameters from the CSV file stored as key-value pairs.
        /// Key = Column name from CSV (e.g., "SUPER PLOT NO.")
        /// Value = Cell value (e.g., "12345")
        /// </summary>
        public Dictionary<string, string> Parameters { get; set; }

        /// <summary>
        /// Constructor initializes the Parameters dictionary
        /// </summary>
        public VillaSheetData()
        {
            Parameters = new Dictionary<string, string>();
        }

        /// <summary>
        /// Constructor with Villa ID
        /// </summary>
        public VillaSheetData(string villaId)
        {
            VillaId = villaId;
            Parameters = new Dictionary<string, string>();
        }
    }
}