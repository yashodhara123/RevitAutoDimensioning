using Autodesk.Revit.DB;
using RevitAutoDimensioningTool.Geometry;
using RevitAutoDimensioningTool.Interfaces;
using RevitAutoDimensioningTool.Models;
using RevitAutoDimensioningTool.Utilities;

namespace RevitAutoDimensioningTool.Strategies;

/// <summary>
/// Dimensions each door individually, showing its width (left-jamb to right-jamb).
/// The dimension line is offset outward from the host wall.
/// </summary>
public sealed class DoorDimensionStrategy : IElementDimensionStrategy
{
    private readonly IReferenceExtractionService _referenceExtraction;
    private readonly ILoggerService _logger;

    public string CategoryName => "Doors";
    public BuiltInCategory TargetCategory => BuiltInCategory.OST_Doors;

    public DoorDimensionStrategy(IReferenceExtractionService referenceExtraction, ILoggerService logger)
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
            if (element is not FamilyInstance door) continue;
            if (door.Host is not Wall hostWall) continue;

            var refs = _referenceExtraction.GetOpeningReferences(door);
            if (refs.Count < 2) continue;

            var dimLine = BuildDoorDimensionLine(door, hostWall, settings);
            if (dimLine is null) continue;

            var refArray = new ReferenceArray();
            foreach (var r in refs) refArray.Append(r);

            result.Add(new DimensionData
            {
                DimensionLine = dimLine,
                References = refArray,
                Description = $"Door {door.Id} width"
            });
        }

        _logger.LogInfo($"Door strategy built {result.Count} dimension(s).");
        return result;
    }

    private static Line? BuildDoorDimensionLine(FamilyInstance door, Wall hostWall, DimensionSettings settings)
    {
        try
        {
            var locPt = (door.Location as LocationPoint)?.Point;
            if (locPt is null) return null;

            var wallCurve = ((LocationCurve)hostWall.Location).Curve;
            var wallDir = (wallCurve.GetEndPoint(1) - wallCurve.GetEndPoint(0)).Normalize();
            var extNormal = WallGeometryExtractor.GetExteriorNormal(hostWall);
            var offsetFt = UnitConverter.MmToFeet(settings.BaseOffsetMm);

            var doorWidth = door.Symbol.get_Parameter(BuiltInParameter.DOOR_WIDTH)?.AsDouble() ?? 0.25;
            var halfWidth = Math.Max(doorWidth / 2.0, UnitConverter.MmToFeet(100));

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
