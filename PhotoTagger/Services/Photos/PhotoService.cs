using Azure.AI.Vision.ImageAnalysis;
using Microsoft.EntityFrameworkCore;
using PhotoTagger.Data;
using PhotoTagger.DTOs;
using PhotoTagger.Models;
using PhotoTagger.Services.Storage;

namespace PhotoTagger.Services.Photos;

public class PhotoService : IPhotoService
{
    private readonly AppDbContext _db;
    private readonly IStorageService _storage;
    private readonly ImageAnalysisClient _vision;

    public PhotoService(AppDbContext db, IStorageService storage, ImageAnalysisClient vision)
    {
        _db = db;
        _storage = storage;
        _vision = vision;
    }

    public async Task<ServiceResult<PhotoUploadResultDto>> UploadAsync(IFormFile? file, CancellationToken ct = default)
    {
        var (isValid, error, ext) = await FileSignatureValidator.ValidateAsync(file, ct);
        if (!isValid || file is null)
            return ServiceResult<PhotoUploadResultDto>.Fail(error ?? "Geçersiz dosya.");

        var (safeName, publicPath) = await _storage.SaveAsync(file, ext, ct);

        try
        {
            List<string> tagNames;
            using (var readStream = _storage.OpenRead(safeName))
            {
                var imageData = BinaryData.FromStream(readStream);
                var resp = await _vision.AnalyzeAsync(imageData, VisualFeatures.Tags, cancellationToken: ct);
                tagNames = (resp.Value.Tags?.Values ?? Array.Empty<DetectedTag>())
                    .Where(t => t.Confidence >= 0.70)
                    .Select(t => t.Name)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();
            }

            var photoEntity = new photo
            {
                FileName = safeName,
                FilePath = publicPath,
                UploadedAt = DateTime.UtcNow
            };
            _db.Photos.Add(photoEntity);

            var existingTags = tagNames.Count > 0
                ? await _db.Tags.Where(t => tagNames.Contains(t.Name)).ToListAsync(ct)
                : new List<tag>();

            var tagLookup = existingTags.ToDictionary(t => t.Name, StringComparer.OrdinalIgnoreCase);

            foreach (var name in tagNames)
            {
                if (!tagLookup.TryGetValue(name, out var tagEntity))
                {
                    tagEntity = new tag { Name = name };
                    _db.Tags.Add(tagEntity);
                    tagLookup[name] = tagEntity;
                }

                _db.PhotoTags.Add(new PhotoTag { Photo = photoEntity, Tag = tagEntity });
            }

            await _db.SaveChangesAsync(ct);

            return ServiceResult<PhotoUploadResultDto>.Ok(
                new PhotoUploadResultDto(photoEntity.Id, photoEntity.FilePath, tagNames));
        }
        catch
        {
            _storage.Delete(safeName);
            throw;
        }
    }

    public async Task<List<PhotoSearchItemDto>> SearchAsync(string? q, CancellationToken ct = default)
    {
        var query = _db.Photos
            .AsNoTracking()
            .Include(p => p.PhotoTags).ThenInclude(pt => pt.Tag)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(p => p.PhotoTags.Any(pt =>
                EF.Functions.ILike(pt.Tag.Name, $"%{term}%")));
        }

        return await query
            .OrderByDescending(p => p.UploadedAt)
            .Select(p => new PhotoSearchItemDto(
                p.Id,
                p.FilePath,
                p.PhotoTags.Select(t => t.Tag.Name).ToList()))
            .ToListAsync(ct);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct = default)
    {
        var photoEntity = await _db.Photos
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id, ct);

        if (photoEntity is null)
            return false;

        var links = await _db.PhotoTags.Where(pt => pt.PhotoId == id).ToListAsync(ct);
        if (links.Count > 0)
            _db.PhotoTags.RemoveRange(links);

        _db.Photos.Remove(new photo { Id = id });
        await _db.SaveChangesAsync(ct);

        _storage.Delete(photoEntity.FilePath);
        return true;
    }
}