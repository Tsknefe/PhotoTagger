namespace PhotoTagger.Services.Storage;

public class LocalStorageService : IStorageService
{
    private readonly string _uploadsRoot;
    private readonly ILogger<LocalStorageService> _logger;

    public LocalStorageService(IWebHostEnvironment env, ILogger<LocalStorageService> logger)
    {
        var wwwroot = env.WebRootPath ?? Path.Combine(env.ContentRootPath, "wwwroot");
        _uploadsRoot = Path.GetFullPath(Path.Combine(wwwroot, "uploads"));
        Directory.CreateDirectory(_uploadsRoot);
        _logger = logger;
    }

    public async Task<(string FileName, string PublicPath)> SaveAsync(
        IFormFile file, string extension, CancellationToken ct = default)
    {
        var safeName = $"{Guid.NewGuid():N}{extension}";
        var fullPath = ResolveSafePath(safeName);

        await using var fs = File.Create(fullPath);
        await file.CopyToAsync(fs, ct);

        return (safeName, $"/uploads/{safeName}");
    }

    public Stream OpenRead(string fileName)
    {
        var fullPath = ResolveSafePath(fileName);
        return File.OpenRead(fullPath);
    }

    public void Delete(string? publicOrFileName)
    {
        if (string.IsNullOrWhiteSpace(publicOrFileName))
            return;

        try
        {
            var fileName = Path.GetFileName(publicOrFileName);
            var fullPath = ResolveSafePath(fileName);
            if (File.Exists(fullPath))
                File.Delete(fullPath);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Fiziksel dosya silinemedi: {File}", publicOrFileName);
        }
    }

    private string ResolveSafePath(string fileName)
    {
        var fullPath = Path.GetFullPath(Path.Combine(_uploadsRoot, fileName));
        if (!fullPath.StartsWith(_uploadsRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("Geçersiz dosya yolu.");
        return fullPath;
    }
}