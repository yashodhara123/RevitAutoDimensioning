using RevitAutoDimensioningTool.Models;

namespace RevitAutoDimensioningTool.Interfaces;

public interface IConfigurationService
{
    DimensionSettings Load();
    void Save(DimensionSettings settings);
}
