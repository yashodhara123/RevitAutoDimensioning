using Autodesk.Revit.DB;
using RevitAutoDimensioningTool.Models;

namespace RevitAutoDimensioningTool.Interfaces;

public interface IDimensionPlacementService
{
    Line? CalculateWallDimensionLine(Wall wall, DimensionSettings settings, int chainIndex = 0);
}
