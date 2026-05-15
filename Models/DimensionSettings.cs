using System.Xml.Serialization;

namespace RevitAutoDimensioningTool.Models;

[XmlRoot("DimensionSettings")]
public class DimensionSettings
{
    [XmlElement] public double BaseOffsetMm { get; set; } = 150.0;
    [XmlElement] public double ChainSpacingMm { get; set; } = 100.0;
    [XmlElement] public double MinDistanceMm { get; set; } = 25.0;
    [XmlElement] public bool IncludeOpenings { get; set; } = true;
    [XmlElement] public bool EnableCollisionAvoidance { get; set; } = true;
    [XmlElement] public bool EnableAnnotationAvoidance { get; set; } = true;
}
