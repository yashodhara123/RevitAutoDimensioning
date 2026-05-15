using Autodesk.Revit.DB;

namespace RevitAutoDimensioningTool.Interfaces;

public interface ICollisionDetectionService
{
    bool Intersects(BoundingBoxXYZ a, BoundingBoxXYZ b);
    IList<BoundingBoxXYZ> GetExistingDimensionBounds(Document document, View view);
}
