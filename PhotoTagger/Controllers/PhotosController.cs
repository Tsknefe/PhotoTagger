using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PhotoTagger.Data;
using PhotoTagger.Models;
using Azure.AI.Vision.ImageAnalysis;

namespace PhotoTagger.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PhotosController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly IWebHostEnvironment _env;
        private readonly ImageAnalysisClient _vision;

        public PhotosController(AppDbContext db, IWebHostEnvironment env, ImageAnalysisClient vision)
        {
            _db = db;
            _env = env;
            _vision = vision;
        }

        [HttpPost("upload")]
        [RequestSizeLimit(50_000_000)]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> Upload([FromForm] UploadRequest form) 
        {
            try
            {
                var file = form.File;
                if (file is null || file.Length == 0)
                    return BadRequest("Dosya yok veya boş.");

                var allowed = new[] { ".jpg", ".jpeg", ".png", ".bmp", ".gif", ".webp" };
                var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
                if (!allowed.Contains(ext))
                    return BadRequest("Sadece jpg/jpeg/png/bmp/gif/webp yükleyin.");

                var wwwroot = _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");
                var uploads = Path.Combine(wwwroot, "uploads");
                Directory.CreateDirectory(uploads);

                var safeName = $"{Guid.NewGuid():N}{ext}";
                var fullPath = Path.Combine(uploads, safeName);

                await using (var fs = System.IO.File.Create(fullPath))
                    await file.CopyToAsync(fs);

                var photo = new photo
                {
                    FileName = safeName,
                    FilePath = $"/uploads/{safeName}",
                    UploadedAt = DateTime.UtcNow
                };
                _db.Photos.Add(photo);
                await _db.SaveChangesAsync();

                using var readStream = System.IO.File.OpenRead(fullPath);
                var imageData = BinaryData.FromStream(readStream);

                var resp = await _vision.AnalyzeAsync(
                    imageData,
                    VisualFeatures.Tags
                );
                var analysis = resp.Value;

                var tags = (analysis.Tags?.Values ?? Array.Empty<DetectedTag>())
                    .Where(t => t.Confidence >= 0.70)
                    .Select(t => t.Name)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();

                foreach (var name in tags)
                {
                    var tagEntity = await _db.Tags.FirstOrDefaultAsync(t => t.Name == name);
                    if (tagEntity is null)
                    {
                        tagEntity = new tag { Name = name };
                        _db.Tags.Add(tagEntity);
                        await _db.SaveChangesAsync();
                    }

                    var exists = await _db.PhotoTags
                        .AnyAsync(pt => pt.PhotoId == photo.Id && pt.TagId == tagEntity.Id);
                    if (!exists)
                        _db.PhotoTags.Add(new PhotoTag { PhotoId = photo.Id, TagId = tagEntity.Id });
                }
                await _db.SaveChangesAsync();

                return Ok(new { message = "Fotoğraf yüklendi ve etiketlendi", photo.Id, photo.FilePath, tags });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }
        [HttpGet("search")] 
        public async Task<IActionResult> Search([FromQuery] string? q, CancellationToken ct)
        {
            var query = _db.Photos
                .AsNoTracking()
                .Include(p => p.PhotoTags).ThenInclude(pt => pt.Tag)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(q))
            {
                var term = q.Trim();
                // PostgreSQL'de case-insensitive arama
                query = query.Where(p => p.PhotoTags.Any(pt =>
                    EF.Functions.ILike(pt.Tag.Name, $"%{term}%")));
            }

            var list = await query
                .OrderByDescending(p => p.UploadedAt)
                .Select(p => new
                {
                    p.Id,
                    p.FilePath,
                    Tags = p.PhotoTags.Select(t => t.Tag.Name).ToList()
                })
                .ToListAsync(ct);

            return Ok(list);
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id, CancellationToken ct)
        {
            var photo = await _db.Photos
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == id, ct);

            if (photo is null)
                return NotFound(new { message = "Fotoğraf bulunamadı." });

            var links = await _db.PhotoTags
                .Where(pt => pt.PhotoId == id)
                .ToListAsync(ct);
            if (links.Count > 0)
            {
                _db.PhotoTags.RemoveRange(links);
                await _db.SaveChangesAsync(ct);
            }

            // 2) Fotoğrafı sil
            _db.Photos.Remove(new photo { Id = id });
            await _db.SaveChangesAsync(ct);

            // 3) Fiziksel dosyayı sil (hata yutuluyor)
            try
            {
                var root = _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");
                var relative = (photo.FilePath ?? "").TrimStart('/', '\\');
                var full = Path.Combine(root, relative);
                if (System.IO.File.Exists(full))
                    System.IO.File.Delete(full);
            }
            catch { /* loglayabilirsin */ }

            return Ok(new { ok = true, id, message = "Fotoğraf silindi." });
        }

    }
}
