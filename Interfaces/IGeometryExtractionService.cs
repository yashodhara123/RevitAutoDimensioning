using Autodesk.Revit.DB;

namespace RevitAutoDimensioningTool.Interfaces;

public interface IGeometryExtractionService
{
    GeometryElement? GetGeometry(Element element, Options options);
    BoundingBoxXYZ? GetBoundingBox(Element element, View view);
}
