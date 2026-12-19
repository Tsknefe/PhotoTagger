namespace PhotoTagger.Services.Storage;

public interface IStorageService
{
    Task<(string FileName, string PublicPath)> SaveAsync(IFormFile file, string extension, CancellationToken ct = default);
    Stream OpenRead(string fileName);
    void Delete(string? publicOrFileName);
}