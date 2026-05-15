using Autodesk.Revit.DB;

namespace RevitAutoDimensioningTool.Interfaces;

public interface IReferenceExtractionService
{
    /// <summary>Returns ordered end-face references for the wall, with hosted opening references interleaved.</summary>
    ReferenceArray ExtractWallChainReferences(Document document, Wall wall, View view, bool includeOpenings);

    IList<Reference> GetWallEndFaceReferences(Wall wall, View view);
    IList<Reference> GetOpeningReferences(FamilyInstance opening);
}
