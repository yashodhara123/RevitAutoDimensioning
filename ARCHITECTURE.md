# Solution Architecture

## Overview

RevitAutoDimensioningTool is a Revit add-in that automatically generates chain dimensions for architectural elements in plan views. It is structured as a layered MVVM application following SOLID principles, with a Strategy pattern for per-category dimension logic and manual dependency injection composed at the single entry-point command.

---

## Layer Diagram

```
┌─────────────────────────────────────────────────────┐
│                   Revit Host Process                 │
└─────────────────────────┬───────────────────────────┘
                          │ IExternalApplication / IExternalCommand
┌─────────────────────────▼───────────────────────────┐
│  Entry Point                                        │
│  Application.cs           (ribbon registration)     │
│  Commands/RevitAutoDimensioningCommand.cs           │
│  └─ Manual DI: constructs all services & strategies │
└───┬────────────────────────┬────────────────────────┘
    │                        │
┌───▼────────────────┐  ┌────▼────────────────────────┐
│  Presentation      │  │  Domain / Application       │
│  ViewModels/       │  │  Strategies/                │
│  Views/            │  │  Factories/                 │
└───┬────────────────┘  └────┬────────────────────────┘
    │ ICommand / bindings    │ IElementDimensionStrategy
┌───▼────────────────────────▼────────────────────────┐
│  Services Layer                                     │
│  Services/  (9 implementations of Interfaces/)      │
└───┬─────────────────────────────────────────────────┘
    │ Revit API calls
┌───▼─────────────────────────────────────────────────┐
│  Geometry Layer                                     │
│  Geometry/WallGeometryExtractor.cs                  │
│  Geometry/GeometryHelper.cs                         │
└─────────────────────────────────────────────────────┘
```

---

## Dependency Injection

There is no DI container. `RevitAutoDimensioningCommand.Execute()` is the single composition root — it constructs every service, injects dependencies through constructors, and passes the assembled `MainViewModel` to `MainWindow`. This is deliberate: Revit add-ins are single-instance per session, the object graph is small and stable, and a container would add complexity with no runtime benefit.

```
RevitAutoDimensioningCommand.Execute()
  ├─ LoggerService
  ├─ ViewValidationService
  ├─ ElementCollectionService(logger)
  ├─ ReferenceExtractionService(logger)
  ├─ DimensionPlacementService(logger)
  ├─ CollisionDetectionService
  ├─ AnnotationAvoidanceService
  ├─ DimensionCreationService(logger)
  ├─ ConfigurationService
  ├─ WallDimensionStrategy(refExtraction, placement, collision, avoidance, logger)
  ├─ DoorDimensionStrategy(refExtraction, logger)
  ├─ WindowDimensionStrategy(refExtraction, logger)
  ├─ DimensionStrategyFactory([strategies])
  └─ MainViewModel(uiDoc, viewValidation, elementCollection,
                   dimensionCreation, configuration, factory, logger)
        └─ MainWindow(viewModel)
```

---

## Key Flows

### Run Dimensioning (happy path)

```
User clicks Run
  │
  ▼
MainViewModel.RunDimensioning()
  ├─ ViewValidationService.IsSupported(activeView)     — must be FloorPlan/CeilingPlan
  ├─ DimensionStrategyFactory.GetStrategy(category)
  ├─ ElementCollectionService.CollectByCategory(doc, view, category)
  │     └─ FilteredElementCollector(doc, view.Id).OfCategory(...).WhereElementIsNotElementType()
  ├─ IElementDimensionStrategy.BuildDimensionData(doc, elements, view, settings)
  │     [see per-strategy detail below]
  └─ DimensionCreationService.CreateDimensions(doc, view, dimensionDataList)
        ├─ Transaction.Start()
        ├─ foreach DimensionData:
        │     SubTransaction.Start()
        │     document.Create.NewDimension(view, line, referenceArray)
        │     SubTransaction.Commit() or SubTransaction.RollBack()
        └─ Transaction.Commit()
```

The SubTransaction wrapper around each `NewDimension` call is critical: if Revit rejects a reference array (e.g., co-planar or duplicate references), the failure puts the outer transaction in an error state. Rolling back a SubTransaction isolates the failure so all remaining dimensions can still be attempted.

---

### Wall Strategy — BuildDimensionData

```
WallDimensionStrategy.BuildDimensionData(doc, walls, view, settings)
  │
  ├─ Group walls by (angleBucket, perpBucket)
  │     angleBucket = round(atan2(dir.Y, dir.X) / 5°)
  │     perpBucket  = round((midPt · perpDir) / 1.0 ft)
  │     — Walls in the same parallel row get the same key
  │
  └─ foreach group:
        ├─ CollectWallRefs()
        │     ├─ WallGeometryExtractor.GetEndFaceReferences(wall)
        │     │     Strategy 1: FindByNormal — face whose normal ≈ wall tangent
        │     │     Strategy 2: FindByProximity — face whose plane passes nearest
        │     │                 to each LocationCurve endpoint (handles joined walls)
        │     └─ [if includeOpenings] FamilyInstance.GetReferences(Left/Right)
        │
        ├─ Sort all refs by projection along groupDir
        ├─ CalculateGroupDimensionLine()
        │     — spans min→max projection of all wall endpoints
        │     — offset = maxNormalProj + BaseOffsetMm (exterior side)
        └─ ResolveCollision() — shift by ChainSpacingMm increments (max 4 shifts)
```

### Door / Window Strategy — BuildDimensionData

```
foreach FamilyInstance:
  ├─ ReferenceExtractionService.GetOpeningReferences(fi)
  │     └─ fi.GetReferences(FamilyInstanceReferenceType.Left/Right)
  └─ Build dimension line:
        locPt + extNormal * BaseOffsetMm   (centre of dim line)
        ± halfWidth along wall direction
```

---

## Geometry: End-Face Reference Extraction

The most technically complex part of the codebase. Revit's `NewDimension` requires `Reference` objects pointing to specific geometry faces — it cannot use arbitrary coordinate points. Extracting valid face references from walls has three non-obvious constraints:

**1. Do not pass a View to Options**

```csharp
// Wrong — plan-cut geometry has null References on end-cap faces
var options = new Options { ComputeReferences = true, View = view };

// Correct — element-level geometry has stable, non-null References
var options = new Options { ComputeReferences = true };
```

**2. Joined walls replace end-cap faces**

When two walls join at a corner, Revit modifies the physical solid so the original perpendicular end-cap faces are replaced by miter/butt join faces. Those join faces have normals at arbitrary angles — normal-direction detection cannot find them.

Two-strategy fallback:

```
Strategy 1 (FindByNormal):
  foreach PlanarFace in solid:
    if |face.FaceNormal · wallTangent| > 0.90 → end-cap candidate
  Works for: unjoined walls, walls joined at one end

Strategy 2 (FindByProximity):
  foreach PlanarFace: distance = |(endpoint − face.Origin) · face.FaceNormal|
  The face whose infinite plane passes nearest to the LocationCurve endpoint
  is the join face (or end cap) that Revit will use as the dimension anchor.
  Works for: all join types (L, T, Y, miter, butt)
```

**3. Face exclusion uses geometric identity, not object identity**

`solid.Faces` may return new managed wrapper objects on each enumeration (COM-backed collection). Excluding the start face from the end-face pass by `pf == startFace` is unreliable. Instead:

```csharp
pf.Origin.IsAlmostEqualTo(startFace.Origin) &&
pf.FaceNormal.IsAlmostEqualTo(startFace.FaceNormal)
```

---

## Interfaces

| Interface | Responsibility |
|-----------|---------------|
| `ILoggerService` | In-memory log with `LogAdded` event for UI binding |
| `IViewValidationService` | Rejects views that are not FloorPlan or CeilingPlan |
| `IElementCollectionService` | Wraps `FilteredElementCollector` by category |
| `IReferenceExtractionService` | End-face refs for walls; jamb refs for openings |
| `IDimensionPlacementService` | Calculates single-wall offset dimension line |
| `ICollisionDetectionService` | Checks bounding-box overlap against existing dimensions |
| `IAnnotationAvoidanceService` | Checks bounding-box overlap against text/tags |
| `IDimensionCreationService` | Owns the `Transaction`; wraps each `NewDimension` in a `SubTransaction` |
| `IConfigurationService` | XML serialization of `DimensionSettings` to `%APPDATA%` |
| `IElementDimensionStrategy` | Per-category dimension data builder |

---

## Models

| Type | Purpose |
|------|---------|
| `DimensionSettings` | User-configurable parameters; `[XmlRoot]` for serialization |
| `DimensionData` | Immutable input to `CreateDimensions`: a `Line` + `ReferenceArray` + description |
| `DimensionResult` | Success/failure output from `CreateDimensions`: either an `ElementId` or an error message |
| `CategoryOption` | UI binding model: display name + `BuiltInCategory` |
| `LogEntry` | Timestamped log record with `LogLevel` enum |

---

## ViewModel Layer

`MainViewModel` (CommunityToolkit.Mvvm `ObservableObject`):

- `[ObservableProperty]` generates backing fields, property change notification, and partial method hooks for `SelectedCategory`, `IsRunning`, `StatusMessage`, `SuccessCount`, `FailCount`
- `IsInputEnabled => !IsRunning` — computed, notified via `partial void OnIsRunningChanged`
- `[RelayCommand(CanExecute = nameof(CanRun))]` generates `RunDimensioningCommand` with automatic `CanExecuteChanged` wiring
- `LogAdded` event marshals log entries onto the UI dispatcher when called from non-UI threads
- Settings are loaded from `ConfigurationService` at construction and saved after each successful run

`DimensionSettingsViewModel`:
- `[ObservableProperty]` for each `DimensionSettings` field
- `ToModel()` converts to the plain `DimensionSettings` model consumed by strategies

---

## Transaction Strategy

```
DimensionCreationService.CreateDimensions()
│
├─ Transaction("Auto Dimension — RevitAutoDimensioningTool")
│   ├─ SubTransaction #1  → NewDimension() → Commit or RollBack
│   ├─ SubTransaction #2  → NewDimension() → Commit or RollBack
│   ├─ ...
│   └─ Transaction.Commit()        (all sub-committed items land together)
│
└─ On unexpected exception → Transaction.RollBack() (undo everything)
```

A failed `NewDimension` call inside an uncommitted transaction leaves the transaction in an error state. All subsequent operations in the same transaction also fail. Isolating each attempt in its own `SubTransaction` means one bad reference array does not prevent the remaining dimensions from being created.

---

## Settings Persistence

`ConfigurationService` uses `XmlSerializer` to read/write `DimensionSettings` at:

```
%APPDATA%\RevitAutoDimensioningTool\settings.xml
```

The directory is created on first write if it does not exist. Settings are loaded at ViewModel construction and saved automatically after each successful run.

---

## Multi-Target Build

The `.csproj` defines build configurations per Revit version. The framework and Revit API package versions are resolved from the configuration name:

```xml
<Configurations>Debug R21;Debug R22;...;Release R26</Configurations>

<PropertyGroup Condition="$(Configuration.Contains('R21'))">
    <TargetFramework>net48</TargetFramework>
    <RevitVersion>2021</RevitVersion>
</PropertyGroup>
<PropertyGroup Condition="$(Configuration.Contains('R25'))">
    <TargetFramework>net8.0-windows</TargetFramework>
    <RevitVersion>2025</RevitVersion>
</PropertyGroup>
```

`Nice3point.Revit.Api.*` packages use `$(RevitVersion).*` versioning, ensuring the correct Revit API assemblies are referenced without manual management.

The `Utilities/IsExternalInit.cs` polyfill is required for .NET 4.8 targets because `init`-only properties (C# 9) depend on a compiler-service type that does not exist in the .NET 4.8 BCL:

```csharp
#if !NET5_0_OR_GREATER
namespace System.Runtime.CompilerServices
{
    internal static class IsExternalInit { }
}
#endif
```

---

## Adding a New Category

Only two files change:

1. **New strategy** implementing `IElementDimensionStrategy` — `CategoryName`, `TargetCategory`, `BuildDimensionData`
2. **`RevitAutoDimensioningCommand.cs`** — add the new strategy to the `strategies` array

The factory, ViewModel, and all services pick it up automatically. No interface changes, no new switches.

---

## Known Limitations

- **Plan views only** — `ViewValidationService` rejects 3D, section, and elevation views. `NewDimension` on non-plan views requires a different API path.
- **Proximity face selection ambiguity** — for very short walls (< 150mm), the face nearest to one endpoint might be a side face rather than a join face. Acceptable for typical architectural wall lengths.
- **Door/Window dimension line direction** — uses the host wall chord direction. For doors/windows in arc walls, the dimension line may appear slightly off-parallel to the opening.
- **No multi-segment arc wall grouping** — arc walls are treated individually; they are not grouped with straight walls in the same row.
