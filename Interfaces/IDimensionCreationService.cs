using Autodesk.Revit.DB;
using RevitAutoDimensioningTool.Models;

namespace RevitAutoDimensioningTool.Interfaces;

public interface IDimensionCreationService
{
    DimensionResult CreateDimension(Document document, View view, Line line, ReferenceArray references);
    IList<DimensionResult> CreateDimensions(Document document, View view, IList<DimensionData> dimensionDataList);
}
