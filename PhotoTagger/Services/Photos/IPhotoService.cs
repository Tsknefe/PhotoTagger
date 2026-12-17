using PhotoTagger.DTOs;

namespace PhotoTagger.Services.Photos;

public interface IPhotoService
{
    Task<ServiceResult<PhotoUploadResultDto>> UploadAsync(IFormFile? file, CancellationToken ct = default);
    Task<List<PhotoSearchItemDto>> SearchAsync(string? query, CancellationToken ct = default);
    Task<bool> DeleteAsync(int id, CancellationToken ct = default);
}