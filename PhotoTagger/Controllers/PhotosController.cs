using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PhotoTagger.Models;
using PhotoTagger.Services.Photos;
using PhotoTagger.Services.Storage;

namespace PhotoTagger.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PhotosController : ControllerBase
{
    private readonly IPhotoService _photoService;

    public PhotosController(IPhotoService photoService)
    {
        _photoService = photoService;
    }

    [HttpPost("upload")]
    [EnableRateLimiting("upload-policy")]
    [RequestSizeLimit(FileSignatureValidator.MaxFileSizeBytes)]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> Upload([FromForm] UploadRequest form, CancellationToken ct)
    {
        var result = await _photoService.UploadAsync(form.File, ct);
        if (!result.Success || result.Data is null)
            return BadRequest(new { message = result.Error });

        return Ok(new
        {
            message = "Fotoğraf yüklendi ve etiketlendi",
            result.Data.Id,
            result.Data.FilePath,
            result.Data.Tags
        });
    }

    [HttpGet("search")]
    public async Task<IActionResult> Search([FromQuery] string? q, CancellationToken ct)
    {
        var list = await _photoService.SearchAsync(q, ct);
        return Ok(list);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var deleted = await _photoService.DeleteAsync(id, ct);
        if (!deleted)
            return NotFound(new { message = "Fotoğraf bulunamadı." });

        return Ok(new { ok = true, id, message = "Fotoğraf silindi." });
    }
}