using Autodesk.Revit.DB;
using RevitAutoDimensioningTool.Models;

namespace RevitAutoDimensioningTool.Interfaces;

public interface IElementDimensionStrategy
{
    string CategoryName { get; }
    BuiltInCategory TargetCategory { get; }
    IList<DimensionData> BuildDimensionData(Document document, IList<Element> elements, View view, DimensionSettings settings);
}
