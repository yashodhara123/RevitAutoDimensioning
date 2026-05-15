using Autodesk.Revit.DB;
using RevitAutoDimensioningTool.Geometry;
using RevitAutoDimensioningTool.Interfaces;

namespace RevitAutoDimensioningTool.Services;

public sealed class CollisionDetectionService : ICollisionDetectionService
{
    public bool Intersects(BoundingBoxXYZ a, BoundingBoxXYZ b) =>
        GeometryHelper.BoundingBoxesOverlap(a, b);

    public IList<BoundingBoxXYZ> GetExistingDimensionBounds(Document document, View view)
    {
        var bounds = new List<BoundingBoxXYZ>();
        try
        {
            var dims = new FilteredElementCollector(document, view.Id)
                .OfClass(typeof(Dimension))
                .Cast<Dimension>();

            foreach (var dim in dims)
            {
                var bb = dim.get_BoundingBox(view);
                if (bb != null) bounds.Add(bb);
            }
        }
        catch { /* Non-critical — return partial results */ }
        return bounds;
    }
}
