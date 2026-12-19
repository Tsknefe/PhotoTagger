using Azure.AI.Vision.ImageAnalysis;

namespace PhotoTagger.Services.Taggers;

public class AzureVisionTagger : ITagger
{
    private readonly ImageAnalysisClient _vision;

    public AzureVisionTagger(ImageAnalysisClient vision)
    {
        _vision = vision;
    }

    public async Task<IReadOnlyList<string>> GetTagsAsync(Stream imageStream, CancellationToken ct = default)
    {
        var imageData = await BinaryData.FromStreamAsync(imageStream, ct);
        var resp = await _vision.AnalyzeAsync(imageData, VisualFeatures.Tags, cancellationToken: ct);

        return (resp.Value.Tags?.Values ?? Array.Empty<DetectedTag>())
            .Where(t => t.Confidence >= 0.70)
            .Select(t => t.Name)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}