using Autodesk.Revit.DB;

namespace RevitAutoDimensioningTool.Interfaces;

public interface IElementCollectionService
{
    IList<Element> CollectByCategory(Document document, View view, BuiltInCategory category);
}
