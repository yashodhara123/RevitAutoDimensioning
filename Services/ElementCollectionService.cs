using Autodesk.Revit.DB;
using RevitAutoDimensioningTool.Interfaces;

namespace RevitAutoDimensioningTool.Services;

public sealed class ElementCollectionService : IElementCollectionService
{
    private readonly ILoggerService _logger;

    public ElementCollectionService(ILoggerService logger) => _logger = logger;

    public IList<Element> CollectByCategory(Document document, View view, BuiltInCategory category)
    {
        try
        {
            var collector = new FilteredElementCollector(document, view.Id)
                .OfCategory(category)
                .WhereElementIsNotElementType();

            var elements = collector.ToList();
            _logger.LogInfo($"Collected {elements.Count} elements in category '{category}'.");
            return elements;
        }
        catch (Exception ex)
        {
            _logger.LogError($"Element collection failed for category '{category}'.", ex);
            return Array.Empty<Element>();
        }
    }
}
