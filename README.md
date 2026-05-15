# Revit Auto Dimensioning Tool

A Revit add-in that automatically generates chain dimensions for walls, doors, and windows in plan views. Built with MVVM, SOLID principles, and the Strategy pattern.

## Features

- **Chain dimensions** for all walls in a view — parallel walls in the same row are grouped into a single continuous dimension chain
- **Opening dimensions** for individual doors and windows (left jamb to right jamb)
- **Collision detection** — automatically shifts dimension lines to avoid overlapping existing dimensions and annotations
- **Configurable offsets** — base distance from element, chain spacing, and minimum segment length
- **Supports joined walls** — proximity-based reference selection handles walls joined at corners, T-junctions, and mitered joins
- **Supports arc walls** — uses arc tangents at endpoints, not chord direction
- **Persistent settings** — saved to `%APPDATA%\RevitAutoDimensioningTool\settings.xml`
- **Revit 2021–2026** — targets .NET 4.8 (R2021–R2024) and .NET 8 (R2025–R2026)

## Supported Revit Versions

| Revit | Framework | Build Config |
|-------|-----------|--------------|
| 2021  | net48      | Debug/Release R21 |
| 2022  | net48      | Debug/Release R22 |
| 2023  | net48      | Debug/Release R23 |
| 2024  | net48      | Debug/Release R24 |
| 2025  | net8.0-windows | Debug/Release R25 |
| 2026  | net8.0-windows | Debug/Release R26 |

## Prerequisites

- Visual Studio 2022 or later
- Revit 2021–2026 installed (matching the build configuration you target)
- .NET 4.8 SDK (for R21–R24) and .NET 8 SDK (for R25–R26)

## Build

```
git clone <repo-url>
cd RevitAutoDimensioningTool/RevitAutoDimensioningTool
dotnet build -c "Debug R21"
```

Replace `R21` with the target Revit version. The build deploys the `.addin` manifest and assembly automatically via `Nice3point.Revit.Build.Tasks`.

To launch Revit directly from Visual Studio, set the startup project and select the matching build configuration. The project is pre-configured with:

```xml
<StartProgram>C:\Program Files\Autodesk\Revit $(RevitVersion)\Revit.exe</StartProgram>
```

## Usage

1. Open a floor plan or ceiling plan view in Revit.
2. Click **Auto Dimension** on the **RevitToolKit** ribbon tab.
3. Select a category (Walls, Doors, or Windows).
4. Adjust offset and spacing settings as needed.
5. Click **Run**.

The tool dimensions all visible elements of the selected category in the active view within a single undoable transaction.

## Settings

| Setting | Default | Description |
|---------|---------|-------------|
| Base Offset (mm) | 150 | Distance from the outermost element face to the dimension line |
| Chain Spacing (mm) | 100 | Gap between stacked dimension chains |
| Min Distance (mm) | 25 | Minimum segment length — shorter segments are suppressed |
| Include Openings | true | Add door/window jamb references inside wall chain dimensions |
| Collision Avoidance | true | Shift new dimension lines away from existing ones |
| Annotation Avoidance | true | Shift new dimension lines away from existing text/tags |

## Project Structure

```
RevitAutoDimensioningTool/
├── Commands/           Entry point — ExternalCommand, manual DI composition root
├── Application.cs      ExternalApplication — ribbon tab and button registration
├── Interfaces/         11 service and strategy contracts
├── Models/             Plain data types (DimensionSettings, DimensionData, DimensionResult, …)
├── Geometry/           Revit geometry helpers (WallGeometryExtractor, GeometryHelper)
├── Services/           9 service implementations
├── Strategies/         Wall, Door, Window dimension strategies
├── Factories/          DimensionStrategyFactory — resolves strategy by BuiltInCategory
├── ViewModels/         MainViewModel, DimensionSettingsViewModel (CommunityToolkit.Mvvm)
├── Views/              MainWindow.xaml + value converters
└── Utilities/          UnitConverter, IsExternalInit polyfill (net48)
```

## Extending to a New Category

1. Add a class implementing `IElementDimensionStrategy`:
   ```csharp
   public sealed class ColumnDimensionStrategy : IElementDimensionStrategy
   {
       public string CategoryName => "Columns";
       public BuiltInCategory TargetCategory => BuiltInCategory.OST_Columns;
       public IList<DimensionData> BuildDimensionData(...) { ... }
   }
   ```
2. Register it in `Commands/RevitAutoDimensioningCommand.cs`:
   ```csharp
   IElementDimensionStrategy[] strategies =
   {
       new WallDimensionStrategy(...),
       new DoorDimensionStrategy(...),
       new WindowDimensionStrategy(...),
       new ColumnDimensionStrategy(...)   // add here
   };
   ```
3. Add the category to `MainViewModel.PopulateCategories()`.

No other files need to change.

## Dependencies

| Package | Purpose |
|---------|---------|
| `Nice3point.Revit.Api.RevitAPI` | Revit API assemblies |
| `Nice3point.Revit.Api.RevitAPIUI` | Revit UI API assemblies |
| `Nice3point.Revit.Toolkit` | `ExternalCommand` / `ExternalApplication` base classes |
| `Nice3point.Revit.Build.Tasks` | Automatic `.addin` manifest generation and deployment |
| `CommunityToolkit.Mvvm` | `[ObservableProperty]`, `[RelayCommand]`, `ObservableObject` |

## License

MIT
