using Autodesk.Revit.DB;
using RevitAutoDimensioningTool.Interfaces;

namespace RevitAutoDimensioningTool.Factories;

/// <summary>
/// Resolves the correct <see cref="IElementDimensionStrategy"/> for a given category.
/// Open/Closed: register new strategies without touching existing code.
/// </summary>
public sealed class DimensionStrategyFactory
{
    private readonly Dictionary<BuiltInCategory, IElementDimensionStrategy> _strategies;

    public DimensionStrategyFactory(IEnumerable<IElementDimensionStrategy> strategies)
    {
        _strategies = strategies.ToDictionary(s => s.TargetCategory, s => s);
    }

    public IElementDimensionStrategy? GetStrategy(BuiltInCategory category) =>
        _strategies.TryGetValue(category, out var strategy) ? strategy : null;

    public IReadOnlyCollection<BuiltInCategory> SupportedCategories => _strategies.Keys;
}
