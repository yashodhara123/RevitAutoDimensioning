using Autodesk.Revit.DB;

namespace RevitAutoDimensioningTool.Models;

public sealed class DimensionData
{
    public Line DimensionLine { get; init; } = null!;
    public ReferenceArray References { get; init; } = new ReferenceArray();
    public string Description { get; init; } = string.Empty;
}
