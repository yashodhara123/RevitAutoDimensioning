using Autodesk.Revit.DB;
using RevitAutoDimensioningTool.Geometry;
using RevitAutoDimensioningTool.Interfaces;

namespace RevitAutoDimensioningTool.Services;

public sealed class AnnotationAvoidanceService : IAnnotationAvoidanceService
{
    public IList<BoundingBoxXYZ> CollectAnnotationBounds(Document document, View view)
    {
        var bounds = new List<BoundingBoxXYZ>();
        var annotationTypes = new[]
        {
            typeof(TextNote),
            typeof(IndependentTag),
            typeof(Dimension)
        };

        foreach (var type in annotationTypes)
        {
            try
            {
                var elements = new FilteredElementCollector(document, view.Id)
                    .OfClass(type);

                foreach (Element el in elements)
                {
                    var bb = el.get_BoundingBox(view);
                    if (bb != null) bounds.Add(bb);
                }
            }
            catch { /* Continue with remaining types */ }
        }

        return bounds;
    }

    public double GetSafeOffset(Line proposedLine, IList<BoundingBoxXYZ> obstacles, double baseOffsetFt, double spacingFt)
    {
        // Build an approximate bounding box for the proposed line at the base offset
        var lineBb = BuildLineBoundingBox(proposedLine);

        foreach (var obstacle in obstacles)
        {
            if (GeometryHelper.BoundingBoxesOverlap(lineBb, obstacle))
                return baseOffsetFt + spacingFt; // Push outward by one spacing increment
        }

        return baseOffsetFt;
    }

    private static BoundingBoxXYZ BuildLineBoundingBox(Line line)
    {
        var p0 = line.GetEndPoint(0);
        var p1 = line.GetEndPoint(1);
        return new BoundingBoxXYZ
        {
            Min = new XYZ(Math.Min(p0.X, p1.X), Math.Min(p0.Y, p1.Y), Math.Min(p0.Z, p1.Z)),
            Max = new XYZ(Math.Max(p0.X, p1.X), Math.Max(p0.Y, p1.Y), Math.Max(p0.Z, p1.Z))
        };
    }
}
