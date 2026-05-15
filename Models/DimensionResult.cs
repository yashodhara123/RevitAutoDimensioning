using Autodesk.Revit.DB;

namespace RevitAutoDimensioningTool.Models;

public sealed class DimensionResult
{
    public bool Success { get; private init; }
    public string? ErrorMessage { get; private init; }
    public ElementId? DimensionId { get; private init; }

    public static DimensionResult Ok(ElementId id) => new() { Success = true, DimensionId = id };
    public static DimensionResult Fail(string message) => new() { Success = false, ErrorMessage = message };
}
