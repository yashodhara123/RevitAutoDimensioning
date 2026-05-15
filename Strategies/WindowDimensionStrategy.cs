using Autodesk.Revit.DB;
using RevitAutoDimensioningTool.Geometry;
using RevitAutoDimensioningTool.Interfaces;
using RevitAutoDimensioningTool.Models;
using RevitAutoDimensioningTool.Utilities;

namespace RevitAutoDimensioningTool.Strategies;

/// <summary>
/// Dimensions each window individually, showing its width (left-jamb to right-jamb).
/// </summary>
public sealed class WindowDimensionStrategy : IElementDimensionStrategy
{
    private readonly IReferenceExtractionService _referenceExtraction;
    private readonly ILoggerService _logger;

    public string CategoryName => "Windows";
    public BuiltInCategory TargetCategory => BuiltInCategory.OST_Windows;

    public WindowDimensionStrategy(IReferenceExtractionService referenceExtraction, ILoggerService logger)
    {
        _referenceExtraction = referenceExtraction;
        _logger = logger;
    }

    public IList<DimensionData> BuildDimensionData(
        Document document, IList<Element> elements, View view, DimensionSettings settings)
    {
        var result = new List<DimensionData>();

        foreach (var element in elements)
        {
            if (element is not FamilyInstance window) continue;
            if (window.Host is not Wall hostWall) continue;

            var refs = _referenceExtraction.GetOpeningReferences(window);
            if (refs.Count < 2) continue;

            var dimLine = BuildWindowDimensionLine(window, hostWall, settings);
            if (dimLine is null) continue;

            var refArray = new ReferenceArray();
            foreach (var r in refs) refArray.Append(r);

            result.Add(new DimensionData
            {
                DimensionLine = dimLine,
                References = refArray,
                Description = $"Window {window.Id} width"
            });
        }

        _logger.LogInfo($"Window strategy built {result.Count} dimension(s).");
        return result;
    }

    private static Line? BuildWindowDimensionLine(FamilyInstance window, Wall hostWall, DimensionSettings settings)
    {
        try
        {
            var locPt = (window.Location as LocationPoint)?.Point;
            if (locPt is null) return null;

            var wallCurve = ((LocationCurve)hostWall.Location).Curve;
            var wallDir = (wallCurve.GetEndPoint(1) - wallCurve.GetEndPoint(0)).Normalize();
            var extNormal = WallGeometryExtractor.GetExteriorNormal(hostWall);
            var offsetFt = UnitConverter.MmToFeet(settings.BaseOffsetMm);

            var windowWidth = window.Symbol.get_Parameter(BuiltInParameter.WINDOW_WIDTH)?.AsDouble() ?? 0.25;
            var halfWidth = Math.Max(windowWidth / 2.0, UnitConverter.MmToFeet(100));

            var dimPt = locPt + extNormal * offsetFt;
            var dimStart = dimPt - wallDir * halfWidth;
            var dimEnd = dimPt + wallDir * halfWidth;

            if (dimStart.DistanceTo(dimEnd) < 1e-6) return null;
            return Line.CreateBound(dimStart, dimEnd);
        }
        catch
        {
            return null;
        }
    }
}
