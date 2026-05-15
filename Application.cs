using Autodesk.Revit.UI;
using Nice3point.Revit.Toolkit.External;
using RevitAutoDimensioningTool.Commands;

namespace RevitAutoDimensioningTool
{
    /// <summary>
    ///     Application entry point
    /// </summary>
    
    public class Application : ExternalApplication
    {
        string _RevitAutoDimensioning;
        string tabName = "RevitToolKit";
        string panelName = "RevitAutoDimensioningTool";
        public override void OnStartup()
        {
            RibbonPanel panel = CreateCustomRibbon(Application);
            string assemblyPath = System.Reflection.Assembly.GetExecutingAssembly().Location;
            PushButtonData btnData = new PushButtonData("_RevitAutoDimensioning", "_RevitAutoDimensioning", assemblyPath, typeof(RevitAutoDimensioningCommand).FullName);
            panel.AddItem(btnData);
        }

       

        private RibbonPanel CreateCustomRibbon(UIControlledApplication app)
        {
            RibbonPanel _panel = null;
            RibbonPanel _pluginmanagerpanel = null;
            // Try to create the tab (will throw if it already exists)
            try
            {
                app.CreateRibbonTab(tabName);
            }
            catch
            {
                // Tab already exists, do nothing
            }

            // Check if panel already exists under this tab
            bool panelExists = false;
            bool PluginManagerpanelExists = false;
            try
            {
                IList<RibbonPanel> panels = app.GetRibbonPanels(tabName);
                foreach (RibbonPanel panel in panels)
                {
                    if (panel.Name.Equals(panelName, StringComparison.InvariantCultureIgnoreCase))
                    {
                        _panel = panel;
                        panelExists = true;
                        //break;
                    }


                }
            }
            catch
            {
                // Tab doesn't exist or some error – ignore since we handle tab creation above
            }

            // Create panel only if it doesn't exist
            if (!panelExists)
            {

                _panel = app.CreateRibbonPanel(tabName, panelName);
            }

            return _panel;
        }
    }
}