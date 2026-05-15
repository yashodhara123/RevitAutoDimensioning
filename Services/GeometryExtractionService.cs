using Autodesk.Revit.DB;
using RevitAutoDimensioningTool.Interfaces;

namespace RevitAutoDimensioningTool.Services;

public sealed class GeometryExtractionService : IGeometryExtractionService
{
    public GeometryElement? GetGeometry(Element element, Options options)
    {
        try { return element.get_Geometry(options); }
        catch { return null; }
    }

    public BoundingBoxXYZ? GetBoundingBox(Element element, View view)
    {
        try { return element.get_BoundingBox(view); }
        catch { return null; }
    }
}
