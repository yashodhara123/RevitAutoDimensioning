using Autodesk.Revit.DB;

namespace RevitAutoDimensioningTool.Geometry;

public static class GeometryHelper
{
    private const double AngleTolerance = 0.01; // ~0.6 degrees

    /// <summary>Returns true when the face normal is (anti-)parallel to direction — i.e. the face is an end-cap face.</summary>
    public static bool IsEndFace(PlanarFace face, XYZ wallDirection) =>
        Math.Abs(face.FaceNormal.DotProduct(wallDirection)) > 1.0 - AngleTolerance;

    /// <summary>Projects a point onto a line and returns the signed distance from the line origin.</summary>
    public static double ProjectOntoLine(XYZ point, XYZ lineOrigin, XYZ lineDirection) =>
        (point - lineOrigin).DotProduct(lineDirection);

    /// <summary>Returns the perpendicular direction in the XY plane (90° CCW rotation).</summary>
    public static XYZ PerpXY(XYZ direction) =>
        new XYZ(-direction.Y, direction.X, 0).Normalize();

    /// <summary>Flattens a vector to the XY plane and normalizes it.</summary>
    public static XYZ FlattenNormalize(XYZ v) =>
        new XYZ(v.X, v.Y, 0).Normalize();

    public static bool BoundingBoxesOverlap(BoundingBoxXYZ a, BoundingBoxXYZ b) =>
        a.Min.X <= b.Max.X && a.Max.X >= b.Min.X &&
        a.Min.Y <= b.Max.Y && a.Max.Y >= b.Min.Y;

    /// <summary>Expands a bounding box by the given margin on all sides.</summary>
    public static BoundingBoxXYZ Expand(BoundingBoxXYZ box, double margin)
    {
        var expanded = new BoundingBoxXYZ
        {
            Min = new XYZ(box.Min.X - margin, box.Min.Y - margin, box.Min.Z - margin),
            Max = new XYZ(box.Max.X + margin, box.Max.Y + margin, box.Max.Z + margin)
        };
        return expanded;
    }
}
