using System.Windows.Interop;
using Autodesk.Revit.Attributes;
using Nice3point.Revit.Toolkit.External;
using RevitAutoDimensioningTool.Factories;
using RevitAutoDimensioningTool.Interfaces;
using RevitAutoDimensioningTool.Services;
using RevitAutoDimensioningTool.Strategies;
using RevitAutoDimensioningTool.ViewModels;
using RevitAutoDimensioningTool.Views;

namespace RevitAutoDimensioningTool.Commands;

[Transaction(TransactionMode.Manual)]
public class RevitAutoDimensioningCommand : ExternalCommand
{
    public override void Execute()
    {
        // Compose the object graph (manual DI — no container required)
        var logger              = new LoggerService();
        var viewValidation      = new ViewValidationService();
        var elementCollection   = new ElementCollectionService(logger);
        var referenceExtraction = new ReferenceExtractionService(logger);
        var placement           = new DimensionPlacementService(logger);
        var collision           = new CollisionDetectionService();
        var avoidance           = new AnnotationAvoidanceService();
        var dimensionCreation   = new DimensionCreationService(logger);
        var configuration       = new ConfigurationService();

        // Register strategies (OCP: add new strategies here to extend without modification)
        IElementDimensionStrategy[] strategies =
        {
            new WallDimensionStrategy(referenceExtraction, placement, collision, avoidance, logger),
            new DoorDimensionStrategy(referenceExtraction, logger),
            new WindowDimensionStrategy(referenceExtraction, logger)
        };

        var factory = new DimensionStrategyFactory(strategies);

        var viewModel = new MainViewModel(
            Application.ActiveUIDocument,
            viewValidation,
            elementCollection,
            dimensionCreation,
            configuration,
            factory,
            logger);

        var window = new MainWindow(viewModel);

        // Parent the dialog to Revit's main window
        new WindowInteropHelper(window)
        {
            Owner = System.Diagnostics.Process.GetCurrentProcess().MainWindowHandle
        };

        window.ShowDialog();
    }
}
