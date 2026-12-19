namespace PhotoTagger.Services.Storage;

public static class FileSignatureValidator
{
    public const long MaxFileSizeBytes = 10 * 1024 * 1024; // 10 MB

    private static readonly Dictionary<string, byte[][]> Signatures = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"]  = [[0xFF, 0xD8, 0xFF]],
        [".jpeg"] = [[0xFF, 0xD8, 0xFF]],
        [".png"]  = [[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]],
        [".gif"]  = [[0x47, 0x49, 0x46, 0x38, 0x37, 0x61], [0x47, 0x49, 0x46, 0x38, 0x39, 0x61]],
        [".bmp"]  = [[0x42, 0x4D]]
    };

    public static async Task<(bool IsValid, string? Error, string Extension)> ValidateAsync(
        IFormFile? file, CancellationToken ct = default)
    {
        if (file is null || file.Length == 0)
            return (false, "Dosya yok veya boş.", string.Empty);

        if (file.Length > MaxFileSizeBytes)
            return (false, "Dosya boyutu en fazla 10 MB olabilir.", string.Empty);

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!Signatures.ContainsKey(ext) && ext != ".webp")
            return (false, "Sadece jpg/jpeg/png/bmp/gif/webp yükleyin.", string.Empty);

        var header = new byte[12];
        await using var stream = file.OpenReadStream();
        var bytesRead = await stream.ReadAsync(header.AsMemory(0, header.Length), ct);

        if (ext == ".webp")
        {
            var isWebp = bytesRead >= 12
                && header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46
                && header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50;
            return isWebp
                ? (true, null, ext)
                : (false, "Dosya içeriği geçerli bir WEBP görseli değil.", string.Empty);
        }

        var validSignature = Signatures[ext].Any(sig =>
            bytesRead >= sig.Length && header.AsSpan(0, sig.Length).SequenceEqual(sig));

        return validSignature
            ? (true, null, ext)
            : (false, "Dosya içeriği uzantısıyla eşleşmiyor (geçersiz görsel).", string.Empty);
    }
}