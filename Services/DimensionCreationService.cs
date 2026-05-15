using Autodesk.Revit.DB;
using RevitAutoDimensioningTool.Interfaces;
using RevitAutoDimensioningTool.Models;

namespace RevitAutoDimensioningTool.Services;

public sealed class DimensionCreationService : IDimensionCreationService
{
    private readonly ILoggerService _logger;

    public DimensionCreationService(ILoggerService logger) => _logger = logger;

    /// <inheritdoc/>
    public DimensionResult CreateDimension(Document document, View view, Line line, ReferenceArray references)
    {
        if (references.Size < 2)
            return DimensionResult.Fail("ReferenceArray must contain at least 2 references.");

        try
        {
            var dim = document.Create.NewDimension(view, line, references);
            return dim != null
                ? DimensionResult.Ok(dim.Id)
                : DimensionResult.Fail("NewDimension returned null.");
        }
        catch (Exception ex)
        {
            return DimensionResult.Fail(ex.Message);
        }
    }

    /// <inheritdoc/>
    public IList<DimensionResult> CreateDimensions(Document document, View view, IList<DimensionData> dimensionDataList)
    {
        var results = new List<DimensionResult>();

        if (dimensionDataList.Count == 0)
        {
            _logger.LogWarning("No dimension data to process.");
            return results;
        }

        using var transaction = new Transaction(document, "Auto Dimension — RevitAutoDimensioningTool");
        try
        {
            transaction.Start();

            foreach (var data in dimensionDataList)
            {
                // Each attempt is wrapped in a SubTransaction so that a failed
                // NewDimension call does not poison the parent transaction state,
                // allowing all remaining dimensions to still be attempted.
                using var sub = new SubTransaction(document);
                sub.Start();

                var result = CreateDimension(document, view, data.DimensionLine, data.References);

                if (result.Success)
                {
                    sub.Commit();
                    _logger.LogInfo($"Created [{data.Description}] → ID {result.DimensionId}");
                }
                else
                {
                    sub.RollBack();
                    _logger.LogWarning($"Skipped [{data.Description}]: {result.ErrorMessage}");
                }

                results.Add(result);
            }

            transaction.Commit();
        }
        catch (Exception ex)
        {
            _logger.LogError("Transaction failed — rolling back all dimensions.", ex);
            if (transaction.HasStarted())
                transaction.RollBack();

            results.Clear();
            results.Add(DimensionResult.Fail($"Transaction rolled back: {ex.Message}"));
        }

        return results;
    }
}
