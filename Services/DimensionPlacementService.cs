using Autodesk.Revit.DB;
using RevitAutoDimensioningTool.Geometry;
using RevitAutoDimensioningTool.Interfaces;
using RevitAutoDimensioningTool.Models;
using RevitAutoDimensioningTool.Utilities;

namespace RevitAutoDimensioningTool.Services;

public sealed class DimensionPlacementService : IDimensionPlacementService
{
    private readonly ILoggerService _logger;

    public DimensionPlacementService(ILoggerService logger) => _logger = logger;

    /// <inheritdoc/>
    public Line? CalculateWallDimensionLine(Wall wall, DimensionSettings settings, int chainIndex = 0)
    {
        try
        {
            var wallLine = WallGeometryExtractor.GetLocationLine(wall);
            var p0 = wallLine.GetEndPoint(0);
            var p1 = wallLine.GetEndPoint(1);
            var wallDir = (p1 - p0).Normalize();

            var extNormal = WallGeometryExtractor.GetExteriorNormal(wall);

            var totalOffsetFt = UnitConverter.MmToFeet(
                settings.BaseOffsetMm + chainIndex * settings.ChainSpacingMm);

            var offsetVec = extNormal * totalOffsetFt;

            // Extend slightly beyond the wall ends for visual clarity
            const double extensionFt = 0.5; // ~150 mm
            var dimStart = p0 + offsetVec - wallDir * extensionFt;
            var dimEnd = p1 + offsetVec + wallDir * extensionFt;

            if (dimStart.DistanceTo(dimEnd) < 1e-6)
            {
                _logger.LogWarning($"Wall {wall.Id} produced a zero-length dimension line.");
                return null;
            }

            return Line.CreateBound(dimStart, dimEnd);
        }
        catch (Exception ex)
        {
            _logger.LogError($"Failed to calculate dimension line for wall {wall.Id}.", ex);
            return null;
        }
    }
}
