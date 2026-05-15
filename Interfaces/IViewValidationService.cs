using Autodesk.Revit.DB;

namespace RevitAutoDimensioningTool.Interfaces;

public interface IViewValidationService
{
    bool IsSupported(View view);
    string GetValidationMessage(View view);
}
