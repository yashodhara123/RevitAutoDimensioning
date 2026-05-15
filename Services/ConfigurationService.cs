using System.IO;
using System.Xml.Serialization;
using RevitAutoDimensioningTool.Interfaces;
using RevitAutoDimensioningTool.Models;

namespace RevitAutoDimensioningTool.Services;

public sealed class ConfigurationService : IConfigurationService
{
    private static readonly string SettingsDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "RevitAutoDimensioningTool");

    private static readonly string SettingsPath = Path.Combine(SettingsDirectory, "settings.xml");

    private static readonly XmlSerializer Serializer = new(typeof(DimensionSettings));

    public DimensionSettings Load()
    {
        if (!File.Exists(SettingsPath))
            return new DimensionSettings();

        try
        {
            using var stream = File.OpenRead(SettingsPath);
            return Serializer.Deserialize(stream) as DimensionSettings ?? new DimensionSettings();
        }
        catch
        {
            return new DimensionSettings();
        }
    }

    public void Save(DimensionSettings settings)
    {
        try
        {
            Directory.CreateDirectory(SettingsDirectory);
            using var stream = File.Create(SettingsPath);
            Serializer.Serialize(stream, settings);
        }
        catch
        {
            // Settings save is non-critical — swallow silently
        }
    }
}
