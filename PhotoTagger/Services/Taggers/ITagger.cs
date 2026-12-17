namespace PhotoTagger.Services.Taggers
{
    public interface Itagger
    {
        Task<IReadOnlyList<string>> GetTagsAsync(string localFilePath, CancellationToken ct = default);

    }
}
