using Autodesk.Revit.DB;

namespace RevitAutoDimensioningTool.Geometry;

/// <summary>Low-level geometry extraction helpers specific to walls.</summary>
public static class WallGeometryExtractor
{
    // Tolerance for normal vs wall-direction alignment (~8 degrees).
    private const double EndFaceAngleTol = 0.10;

    /// <summary>
    /// Returns the two end-cap face references of a wall sorted start → end.
    /// Handles: straight walls, arc walls, and walls joined at either or both ends.
    /// </summary>
    public static IList<Reference> GetEndFaceReferences(Wall wall)
    {
        var curve    = ((LocationCurve)wall.Location).Curve;
        var startPt  = curve.GetEndPoint(0);
        var endPt    = curve.GetEndPoint(1);
        var chordDir = (endPt - startPt).Normalize();

        // For arc/spline walls the end cap is ⊥ to the arc tangent at each endpoint,
        // not to the chord.  For Lines, tangent == chord direction.
        var startTangent = curve.ComputeDerivatives(0, true).BasisX.Normalize();
        var endTangent   = curve.ComputeDerivatives(1, true).BasisX.Normalize();

        // Do NOT pass a View to Options: plan-cut geometry returns null References on
        // end-cap faces.  Element-level geometry gives the full solid with stable refs.
        var options = new Options { ComputeReferences = true };
        var solid   = GetMainSolid(wall.get_Geometry(options));
        if (solid is null) return Array.Empty<Reference>();

        // ── Strategy 1: Normal-direction check ─────────────────────────────
        // Works perfectly for walls with free ends (unjoined).
        var byNormal = FindByNormal(solid, startTangent, endTangent, startPt, chordDir);
        if (byNormal.Count >= 2) return byNormal;

        // ── Strategy 2: Proximity check ────────────────────────────────────
        // When both ends are joined to other walls, the physical solid no longer has
        // faces whose normals are parallel to the wall direction — the join geometry
        // replaces them with miter/butt faces at arbitrary angles.
        // We instead find the face whose infinite plane passes CLOSEST to each endpoint.
        // For any join type (L, T, Y, skewed) the junction face plane always passes
        // through or very near the wall's LocationCurve endpoint.
        return FindByProximity(solid, startPt, endPt, chordDir);
    }

    /// <summary>Gets the exterior face normal of the wall (XY-plane projected).</summary>
    public static XYZ GetExteriorNormal(Wall wall)
    {
        try
        {
            var faceRefs = HostObjectUtils.GetSideFaces(wall, ShellLayerType.Exterior);
            if (faceRefs.Count > 0)
            {
                var faceObj = wall.GetGeometryObjectFromReference(faceRefs[0]);

                if (faceObj is PlanarFace pf)
                    return GeometryHelper.FlattenNormalize(pf.FaceNormal);

                // Curved wall: CylindricalFace / RuledFace — evaluate normal at UV mid
                if (faceObj is Face curved)
                {
                    var bb = curved.GetBoundingBox();
                    var n  = curved.ComputeNormal(new UV(
                        (bb.Min.U + bb.Max.U) * 0.5,
                        (bb.Min.V + bb.Max.V) * 0.5));
                    return GeometryHelper.FlattenNormalize(n);
                }
            }
        }
        catch { /* fall through */ }

        var c = ((LocationCurve)wall.Location).Curve;
        return GeometryHelper.PerpXY((c.GetEndPoint(1) - c.GetEndPoint(0)).Normalize());
    }

    /// <summary>Returns the wall's LocationCurve as a Line (chord for arc walls).</summary>
    public static Line GetLocationLine(Wall wall)
    {
        var c = ((LocationCurve)wall.Location).Curve;
        return Line.CreateBound(c.GetEndPoint(0), c.GetEndPoint(1));
    }

    // ── Strategy implementations ─────────────────────────────────────────────

    private static IList<Reference> FindByNormal(
        Solid solid, XYZ startTangent, XYZ endTangent, XYZ origin, XYZ chordDir)
    {
        var refs = new List<(Reference Ref, double Proj)>();

        foreach (Face face in solid.Faces)
        {
            if (face is not PlanarFace pf || pf.Reference is null) continue;

            var n = pf.FaceNormal;
            var isEnd =
                Math.Abs(n.DotProduct(startTangent)) > 1.0 - EndFaceAngleTol ||
                Math.Abs(n.DotProduct(endTangent))   > 1.0 - EndFaceAngleTol;
            if (!isEnd) continue;

            var proj = GeometryHelper.ProjectOntoLine(pf.Origin, origin, chordDir);
            refs.Add((pf.Reference, proj));
        }

        return refs.OrderBy(r => r.Proj).Select(r => r.Ref).ToList();
    }

    private static IList<Reference> FindByProximity(
        Solid solid, XYZ startPt, XYZ endPt, XYZ chordDir)
    {
        // For each planar face, compute the signed distance from the wall's
        // start/end point to the face's infinite plane.  The "end cap" face
        // (or junction face for joined walls) is the one with the smallest distance.
        PlanarFace? startFace = null, endFace = null;
        double bestStart = double.MaxValue, bestEnd = double.MaxValue;

        // Pass 1 — face whose plane is closest to the start point
        foreach (Face face in solid.Faces)
        {
            if (face is not PlanarFace pf || pf.Reference is null) continue;
            var d = Math.Abs((startPt - pf.Origin).DotProduct(pf.FaceNormal));
            if (d < bestStart) { bestStart = d; startFace = pf; }
        }

        // Pass 2 — face whose plane is closest to the end point, excluding startFace.
        // Compare by geometry rather than object identity — solid.Faces may return new
        // wrapper objects on each enumeration, making reference equality unreliable.
        foreach (Face face in solid.Faces)
        {
            if (face is not PlanarFace pf || pf.Reference is null) continue;
            if (startFace != null &&
                pf.Origin.IsAlmostEqualTo(startFace.Origin) &&
                pf.FaceNormal.IsAlmostEqualTo(startFace.FaceNormal)) continue;
            var d = Math.Abs((endPt - pf.Origin).DotProduct(pf.FaceNormal));
            if (d < bestEnd) { bestEnd = d; endFace = pf; }
        }

        var result = new List<(Reference Ref, double Proj)>();
        var origin = startPt;

        if (startFace?.Reference is not null)
            result.Add((startFace.Reference,
                GeometryHelper.ProjectOntoLine(startFace.Origin, origin, chordDir)));

        if (endFace?.Reference is not null)
            result.Add((endFace.Reference,
                GeometryHelper.ProjectOntoLine(endFace.Origin, origin, chordDir)));

        return result.OrderBy(r => r.Proj).Select(r => r.Ref).ToList();
    }

    // ── Geometry helpers ─────────────────────────────────────────────────────

    private static Solid? GetMainSolid(GeometryElement geom)
    {
        Solid? best = null;
        foreach (var gObj in geom)
        {
            var solid = gObj is GeometryInstance inst
                ? inst.GetInstanceGeometry().OfType<Solid>().OrderByDescending(s => s.Volume).FirstOrDefault()
                : gObj as Solid;

            if (solid is null || solid.Volume < 1e-6) continue;
            if (best is null || solid.Volume > best.Volume) best = solid;
        }
        return best;
    }
}
