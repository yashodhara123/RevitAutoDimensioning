using Autodesk.Revit.UI;
using Nice3point.Revit.Toolkit.External;
using RevitAutoDimensioningTool.Commands;

namespace RevitAutoDimensioningTool;

public class Application : ExternalApplication
{
    private const string TabName = "RevitToolKit";
    private const string PanelName = "Auto Dimension";

    public override void OnStartup()
    {
        var panel = GetOrCreatePanel(Application);
        var assemblyPath = System.Reflection.Assembly.GetExecutingAssembly().Location;

        var btnData = new PushButtonData(
            "AutoDimension",
            "Auto\nDimension",
            assemblyPath,
            typeof(RevitAutoDimensioningCommand).FullName)
        {
            ToolTip = "Automatically generate chain dimensions for walls, doors, and windows in the active plan view.",
            LargeImage = LoadIcon("RibbonIcon32"),
            Image = LoadIcon("RibbonIcon16")
        };

        panel.AddItem(btnData);
    }

    private static RibbonPanel GetOrCreatePanel(UIControlledApplication app)
    {
        try { app.CreateRibbonTab(TabName); }
        catch { /* Already exists */ }

        try
        {
            foreach (var panel in app.GetRibbonPanels(TabName))
                if (panel.Name.Equals(PanelName, StringComparison.OrdinalIgnoreCase))
                    return panel;
        }
        catch { /* Fall through to create */ }

        return app.CreateRibbonPanel(TabName, PanelName);
    }

    private static System.Windows.Media.ImageSource? LoadIcon(string resourceName)
    {
        try
        {
            var uri = new Uri(
                $"pack://application:,,,/RevitAutoDimensioningTool;component/Resources/Icons/{resourceName}.png");
            return new System.Windows.Media.Imaging.BitmapImage(uri);
        }
        catch { return null; }
    }
}
