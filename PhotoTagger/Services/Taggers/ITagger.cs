namespace PhotoTagger.Services.Taggers;

public interface ITagger
{
    Task<IReadOnlyList<string>> GetTagsAsync(Stream imageStream, CancellationToken ct = default);
}