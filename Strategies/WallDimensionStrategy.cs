using Autodesk.Revit.DB;
using RevitAutoDimensioningTool.Geometry;
using RevitAutoDimensioningTool.Interfaces;
using RevitAutoDimensioningTool.Models;
using RevitAutoDimensioningTool.Utilities;

namespace RevitAutoDimensioningTool.Strategies;

/// <summary>
/// Dimensions ALL walls in the view by grouping them into parallel rows.
/// Each row (same orientation + same perpendicular band) produces one chain dimension:
///   [RowStart] … [WallEnd] [Gap] [WallStart] … [WallEnd] … [RowEnd]
/// This matches professional architectural drafting practice.
/// </summary>
public sealed class WallDimensionStrategy : IElementDimensionStrategy
{
    private readonly IReferenceExtractionService _referenceExtraction;
    private readonly ICollisionDetectionService _collisionDetection;
    private readonly IAnnotationAvoidanceService _annotationAvoidance;
    private readonly ILoggerService _logger;

    // Grouping constants
    private const double AngleBucketRad = 5.0 * Math.PI / 180; // 5° tolerance
    private const double RowBucketFt    = 1.0;                  // 1-foot (~300mm) perpendicular band

    public string CategoryName => "Walls";
    public BuiltInCategory TargetCategory => BuiltInCategory.OST_Walls;

    public WallDimensionStrategy(
        IReferenceExtractionService referenceExtraction,
        IDimensionPlacementService  _unused,           // kept in ctor for DI symmetry
        ICollisionDetectionService  collisionDetection,
        IAnnotationAvoidanceService annotationAvoidance,
        ILoggerService              logger)
    {
        _referenceExtraction = referenceExtraction;
        _collisionDetection  = collisionDetection;
        _annotationAvoidance = annotationAvoidance;
        _logger              = logger;
    }

    // ─────────────────────────────────────────────────────────────────────────
    public IList<DimensionData> BuildDimensionData(
        Document document, IList<Element> elements, View view, DimensionSettings settings)
    {
        var result = new List<DimensionData>();

        var walls = elements
            .OfType<Wall>()
            .Where(w => w.Location is LocationCurve)
            .ToList();

        if (walls.Count == 0)
        {
            _logger.LogWarning("No valid walls found in the active view.");
            return result;
        }

        var obstacles = CollectObstacles(document, view, settings);

        // Group every wall into a (directionBucket, rowBucket) key so that
        // parallel walls in the same band end up in the same dimension chain.
        var groups = walls.GroupBy(ComputeGroupKey);

        foreach (var group in groups)
        {
            var groupWalls = group.ToList();
            var groupDir   = ComputeGroupDirection(groupWalls);

            // ── 1. Collect face + opening references from every wall in this group ──
            var projectedRefs = new List<(Reference Ref, double Projection)>();
            var refOrigin = ((LocationCurve)groupWalls[0].Location).Curve.GetEndPoint(0);

            foreach (var wall in groupWalls)
                CollectWallRefs(document, wall, view, groupDir, refOrigin,
                                settings.IncludeOpenings, projectedRefs);

            if (projectedRefs.Count < 2)
            {
                _logger.LogWarning($"Wall group has fewer than 2 references — skipped.");
                continue;
            }

            // ── 2. Sort along dimension axis and build ReferenceArray ──
            var refArray = new ReferenceArray();
            foreach (var item in projectedRefs.OrderBy(x => x.Projection))
                refArray.Append(item.Ref);

            // ── 3. Calculate dimension line for the group ──
            var dimLine = CalculateGroupDimensionLine(groupWalls, groupDir, settings);
            if (dimLine is null) continue;

            if (obstacles.Count > 0)
                dimLine = ResolveCollision(groupWalls, groupDir, dimLine, obstacles, settings);
            if (dimLine is null) continue;

            result.Add(new DimensionData
            {
                DimensionLine = dimLine,
                References    = refArray,
                Description   = $"Wall row ({groupDir.X:F1},{groupDir.Y:F1}) — {groupWalls.Count} walls"
            });
        }

        _logger.LogInfo($"Wall strategy: {result.Count} dimension(s) for {walls.Count} wall(s) in {walls.GroupBy(ComputeGroupKey).Count()} row(s).");
        return result;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Grouping helpers
    // ─────────────────────────────────────────────────────────────────────────

    private static (int angleBucket, int perpBucket) ComputeGroupKey(Wall wall)
    {
        var curve  = ((LocationCurve)wall.Location).Curve;
        var rawDir = NormaliseDirection(curve.GetEndPoint(1) - curve.GetEndPoint(0));

        var angle       = Math.Atan2(rawDir.Y, rawDir.X);
        var angleBucket = (int)Math.Round(angle / AngleBucketRad);

        // Perpendicular offset (which "row" of parallel walls)
        var perpDir   = GeometryHelper.PerpXY(rawDir);
        var midPt     = curve.Evaluate(0.5, true);
        var perpOffset = midPt.X * perpDir.X + midPt.Y * perpDir.Y;
        var perpBucket = (int)Math.Round(perpOffset / RowBucketFt);

        return (angleBucket, perpBucket);
    }

    private static XYZ ComputeGroupDirection(IList<Wall> walls)
    {
        var dirs = walls.Select(w =>
        {
            var c = ((LocationCurve)w.Location).Curve;
            return NormaliseDirection(c.GetEndPoint(1) - c.GetEndPoint(0));
        }).ToList();

        var avg = new XYZ(dirs.Average(d => d.X), dirs.Average(d => d.Y), 0);
        return avg.GetLength() < 1e-6 ? dirs[0] : avg.Normalize();
    }

    /// <summary>Folds a direction into the [0,π) half-plane so opposite walls hash the same.</summary>
    private static XYZ NormaliseDirection(XYZ raw)
    {
        var n = new XYZ(raw.X, raw.Y, 0).Normalize();
        return n.X < 0 || (Math.Abs(n.X) < 1e-6 && n.Y < 0)
            ? new XYZ(-n.X, -n.Y, 0)
            : n;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Reference collection
    // ─────────────────────────────────────────────────────────────────────────

    private void CollectWallRefs(
        Document document, Wall wall, View view,
        XYZ groupDir, XYZ refOrigin, bool includeOpenings,
        List<(Reference, double)> bucket)
    {
        var wallCurve = ((LocationCurve)wall.Location).Curve;

        // End-face references
        var endRefs = _referenceExtraction.GetWallEndFaceReferences(wall, view);
        foreach (var r in endRefs)
        {
            var face = wall.GetGeometryObjectFromReference(r) as PlanarFace;
            if (face is null) continue;
            var proj = GeometryHelper.ProjectOntoLine(face.Origin, refOrigin, groupDir);
            bucket.Add((r, proj));
        }

        if (!includeOpenings) return;

        // Hosted door/window references
        try
        {
            foreach (var id in wall.FindInserts(true, false, false, false))
            {
                if (document.GetElement(id) is not FamilyInstance fi) continue;

                var openingRefs = _referenceExtraction.GetOpeningReferences(fi);
                var locPt = (fi.Location as LocationPoint)?.Point
                            ?? wallCurve.Evaluate(0.5, true);
                var proj = GeometryHelper.ProjectOntoLine(locPt, refOrigin, groupDir);

                foreach (var r in openingRefs)
                    bucket.Add((r, proj));
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning($"Opening refs skipped for wall {wall.Id}: {ex.Message}");
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Dimension line geometry
    // ─────────────────────────────────────────────────────────────────────────

    private static Line? CalculateGroupDimensionLine(
        IList<Wall> walls, XYZ groupDir, DimensionSettings settings, int collisionShift = 0)
    {
        try
        {
            // Average exterior normal for the group
            var extNormals = walls.Select(WallGeometryExtractor.GetExteriorNormal).ToList();
            var avgNormal  = new XYZ(extNormals.Average(n => n.X), extNormals.Average(n => n.Y), 0);
            if (avgNormal.GetLength() < 1e-6) return null;
            avgNormal = avgNormal.Normalize();

            // Reference origin: first wall's first endpoint
            var refOrigin = ((LocationCurve)walls[0].Location).Curve.GetEndPoint(0);

            // Span along groupDir
            double minProj = double.MaxValue, maxProj = double.MinValue;
            // Outermost position along avgNormal
            double maxNormalProj = double.MinValue;

            foreach (var wall in walls)
            {
                var curve = ((LocationCurve)wall.Location).Curve;
                var ep0   = curve.GetEndPoint(0);
                var ep1   = curve.GetEndPoint(1);
                var mid   = curve.Evaluate(0.5, true);

                minProj = Math.Min(minProj, GeometryHelper.ProjectOntoLine(ep0, refOrigin, groupDir));
                minProj = Math.Min(minProj, GeometryHelper.ProjectOntoLine(ep1, refOrigin, groupDir));
                maxProj = Math.Max(maxProj, GeometryHelper.ProjectOntoLine(ep0, refOrigin, groupDir));
                maxProj = Math.Max(maxProj, GeometryHelper.ProjectOntoLine(ep1, refOrigin, groupDir));
                maxNormalProj = Math.Max(maxNormalProj,
                    GeometryHelper.ProjectOntoLine(mid, refOrigin, avgNormal));
            }

            var totalOffsetFt = UnitConverter.MmToFeet(
                settings.BaseOffsetMm + collisionShift * settings.ChainSpacingMm);
            const double overhangFt = 0.5; // ~150 mm visual overhang

            var normalOffset = maxNormalProj + totalOffsetFt;
            var dimStart = refOrigin + groupDir * (minProj - overhangFt) + avgNormal * normalOffset;
            var dimEnd   = refOrigin + groupDir * (maxProj + overhangFt) + avgNormal * normalOffset;

            return dimStart.DistanceTo(dimEnd) < 1e-6
                ? null
                : Line.CreateBound(dimStart, dimEnd);
        }
        catch { return null; }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Collision resolution
    // ─────────────────────────────────────────────────────────────────────────

    private IList<BoundingBoxXYZ> CollectObstacles(
        Document document, View view, DimensionSettings settings)
    {
        var list = new List<BoundingBoxXYZ>();
        if (settings.EnableCollisionAvoidance)
            list.AddRange(_collisionDetection.GetExistingDimensionBounds(document, view));
        if (settings.EnableAnnotationAvoidance)
            list.AddRange(_annotationAvoidance.CollectAnnotationBounds(document, view));
        return list;
    }

    private Line? ResolveCollision(
        IList<Wall> walls, XYZ groupDir, Line candidate,
        IList<BoundingBoxXYZ> obstacles, DimensionSettings settings)
    {
        for (var shift = 0; shift <= 4; shift++)
        {
            var bb = LineBoundingBox(candidate);
            if (!obstacles.Any(o => _collisionDetection.Intersects(bb, o)))
                return candidate;

            candidate = CalculateGroupDimensionLine(walls, groupDir, settings, shift + 1)!;
            if (candidate is null) return null;
        }
        return candidate;
    }

    private static BoundingBoxXYZ LineBoundingBox(Line line)
    {
        var p0 = line.GetEndPoint(0);
        var p1 = line.GetEndPoint(1);
        return new BoundingBoxXYZ
        {
            Min = new XYZ(Math.Min(p0.X, p1.X), Math.Min(p0.Y, p1.Y), Math.Min(p0.Z, p1.Z)),
            Max = new XYZ(Math.Max(p0.X, p1.X), Math.Max(p0.Y, p1.Y), Math.Max(p0.Z, p1.Z))
        };
    }
}
