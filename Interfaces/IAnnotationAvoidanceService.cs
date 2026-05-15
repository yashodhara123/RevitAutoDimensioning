using Autodesk.Revit.DB;

namespace RevitAutoDimensioningTool.Interfaces;

public interface IAnnotationAvoidanceService
{
    IList<BoundingBoxXYZ> CollectAnnotationBounds(Document document, View view);
    double GetSafeOffset(Line proposedLine, IList<BoundingBoxXYZ> obstacles, double baseOffsetFt, double spacingFt);
}
