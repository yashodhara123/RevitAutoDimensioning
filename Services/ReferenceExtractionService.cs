using Autodesk.Revit.DB;
using RevitAutoDimensioningTool.Geometry;
using RevitAutoDimensioningTool.Interfaces;

namespace RevitAutoDimensioningTool.Services;

public sealed class ReferenceExtractionService : IReferenceExtractionService
{
    private readonly ILoggerService _logger;

    public ReferenceExtractionService(ILoggerService logger) => _logger = logger;

    /// <inheritdoc/>
    public ReferenceArray ExtractWallChainReferences(Document document, Wall wall, View view, bool includeOpenings)
    {
        var allRefs = new List<(Reference Ref, double Projection)>();

        // 1. Wall end face references
        var curve = ((LocationCurve)wall.Location).Curve;
        var wallDir = (curve.GetEndPoint(1) - curve.GetEndPoint(0)).Normalize();
        var origin = curve.GetEndPoint(0);

        var endRefs = GetWallEndFaceReferences(wall, view);
        if (endRefs.Count < 2)
        {
            _logger.LogWarning($"Wall {wall.Id} — fewer than 2 end-face references found. Skipping.");
            return new ReferenceArray();
        }

        foreach (var r in endRefs)
        {
            var face = wall.GetGeometryObjectFromReference(r) as PlanarFace;
            var proj = face != null
                ? GeometryHelper.ProjectOntoLine(face.Origin, origin, wallDir)
                : 0;
            allRefs.Add((r, proj));
        }

        // 2. Opening references
        if (includeOpenings)
        {
            try
            {
                var insertIds = wall.FindInserts(true, false, false, false);
                foreach (var id in insertIds)
                {
                    if (document.GetElement(id) is not FamilyInstance fi)
                        continue;

                    var openingRefs = GetOpeningReferences(fi);
                    foreach (var r in openingRefs)
                    {
                        var locPt = (fi.Location as LocationPoint)?.Point ?? curve.Evaluate(0.5, true);
                        var proj = GeometryHelper.ProjectOntoLine(locPt, origin, wallDir);
                        allRefs.Add((r, proj));
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"Opening reference extraction failed for wall {wall.Id}: {ex.Message}");
            }
        }

        // 3. Sort by projection along wall axis
        var sorted = allRefs
            .OrderBy(x => x.Projection)
            .Select(x => x.Ref)
            .ToList();

        // 4. Deduplicate adjacent identical references
        var refArray = new ReferenceArray();
        foreach (var r in sorted)
            refArray.Append(r);

        return refArray;
    }

    /// <inheritdoc/>
    public IList<Reference> GetWallEndFaceReferences(Wall wall, View view) =>
        WallGeometryExtractor.GetEndFaceReferences(wall);

    /// <inheritdoc/>
    public IList<Reference> GetOpeningReferences(FamilyInstance opening)
    {
        var refs = new List<Reference>();
        try
        {
            var leftRefs = opening.GetReferences(FamilyInstanceReferenceType.Left);
            var rightRefs = opening.GetReferences(FamilyInstanceReferenceType.Right);

            if (leftRefs.Count > 0) refs.Add(leftRefs[0]);
            if (rightRefs.Count > 0) refs.Add(rightRefs[0]);
        }
        catch (Exception ex)
        {
            _logger.LogWarning($"Could not extract opening references for element {opening.Id}: {ex.Message}");
        }
        return refs;
    }
}
