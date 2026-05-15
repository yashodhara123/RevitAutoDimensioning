using CommunityToolkit.Mvvm.ComponentModel;
using RevitAutoDimensioningTool.Models;

namespace RevitAutoDimensioningTool.ViewModels;

public sealed partial class DimensionSettingsViewModel : ObservableObject
{
    [ObservableProperty] private double _baseOffsetMm = 150.0;
    [ObservableProperty] private double _chainSpacingMm = 100.0;
    [ObservableProperty] private double _minDistanceMm = 25.0;
    [ObservableProperty] private bool _includeOpenings = true;
    [ObservableProperty] private bool _enableCollisionAvoidance = true;
    [ObservableProperty] private bool _enableAnnotationAvoidance = true;

    public DimensionSettingsViewModel() { }

    public DimensionSettingsViewModel(DimensionSettings model)
    {
        _baseOffsetMm = model.BaseOffsetMm;
        _chainSpacingMm = model.ChainSpacingMm;
        _minDistanceMm = model.MinDistanceMm;
        _includeOpenings = model.IncludeOpenings;
        _enableCollisionAvoidance = model.EnableCollisionAvoidance;
        _enableAnnotationAvoidance = model.EnableAnnotationAvoidance;
    }

    public DimensionSettings ToModel() => new()
    {
        BaseOffsetMm = BaseOffsetMm,
        ChainSpacingMm = ChainSpacingMm,
        MinDistanceMm = MinDistanceMm,
        IncludeOpenings = IncludeOpenings,
        EnableCollisionAvoidance = EnableCollisionAvoidance,
        EnableAnnotationAvoidance = EnableAnnotationAvoidance
    };
}
