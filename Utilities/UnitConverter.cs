namespace RevitAutoDimensioningTool.Utilities;

/// <summary>Converts between Revit internal units (feet) and user-facing units (mm).</summary>
public static class UnitConverter
{
    private const double FeetPerMm = 1.0 / 304.8;
    private const double MmPerFeet = 304.8;

    public static double MmToFeet(double mm) => mm * FeetPerMm;
    public static double FeetToMm(double feet) => feet * MmPerFeet;
    public static double InchesToFeet(double inches) => inches / 12.0;
}
