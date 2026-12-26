using Basemix.Lib.Pedigrees;

namespace Basemix.Lib.Settings;

public class Profile
{
    public long Id { get; set; }
    public string Name { get; set; } = null!;
    public string? RatteryName { get; set; }
    public PedigreeSettings Pedigree { get; set; } = null!;
    public LitterEstimationParameters LitterEstimation { get; set; } = null!;
    public PhotoSettings Photo { get; set; } = null!;
    public AgeDisplaySettings AgeDisplay { get; set; } = null!;

    public class PedigreeSettings
    {
        public string? Footer { get; set; }
        public bool ShowSex { get; set; }
        public PdfSettings Pdf { get; set; } = null!;

        public class PdfSettings
        {
            public int PageMargin { get; set; }
            public string Font { get; set; } = null!;
            public int HeaderFontSize { get; set; }
            public int SubheaderFontSize { get; set; }
            public int FontSize { get; set; }
            public int FooterFontSize { get; set; }
            public PedigreeOrientation Orientation { get; set; } = PedigreeOrientation.LeftToRight;
        }
    }
    
    public class PhotoSettings
    {
        public int MaxResolution { get; set; } = 1080;
        public bool CompressionEnabled { get; set; } = true;
    }

    public class AgeDisplaySettings
    {
        /// <summary>
        /// Ages up to this many weeks are displayed in weeks and days instead of months and years.
        /// A value of 0 disables week-based age display.
        /// </summary>
        public int WeeksBeforeMonths { get; set; }
    }

    public class LitterEstimationParameters
    {
        public int MinBirthDaysAfterPairing { get; set; }
        public int MaxBirthDaysAfterPairing { get; set; }
        public int MinWeaningDaysAfterBirth { get; set; }
        public int MinSeparationDaysAfterBirth { get; set; }
        public int MinRehomeDaysAfterBirth { get; set; }
    }
}