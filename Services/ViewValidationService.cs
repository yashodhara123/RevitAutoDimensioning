using Autodesk.Revit.DB;
using RevitAutoDimensioningTool.Interfaces;

namespace RevitAutoDimensioningTool.Services;

public sealed class ViewValidationService : IViewValidationService
{
    private static readonly HashSet<ViewType> SupportedViewTypes = new()
    {
        ViewType.FloorPlan,
        ViewType.CeilingPlan
    };

    public bool IsSupported(View view) =>
        view is ViewPlan && SupportedViewTypes.Contains(view.ViewType);

    public string GetValidationMessage(View view)
    {
        if (view is not ViewPlan)
            return $"Auto-dimensioning requires a plan view. Current view type: {view.ViewType}.";
        if (!SupportedViewTypes.Contains(view.ViewType))
            return $"View type '{view.ViewType}' is not supported. Use a Floor Plan or Ceiling Plan.";
        return "View is valid.";
    }
}
