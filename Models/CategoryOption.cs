using Autodesk.Revit.DB;

namespace RevitAutoDimensioningTool.Models;

public sealed class CategoryOption
{
    public string DisplayName { get; init; } = string.Empty;
    public BuiltInCategory Category { get; init; }

    public override string ToString() => DisplayName;
}
