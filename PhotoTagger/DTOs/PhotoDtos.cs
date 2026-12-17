namespace PhotoTagger.DTOs;

public record PhotoUploadResultDto(int Id, string FilePath, List<string> Tags);

public record PhotoSearchItemDto(int Id, string FilePath, List<string> Tags);

public record ServiceResult<T>(bool Success, T? Data = default, string? Error = null)
{
    public static ServiceResult<T> Ok(T data) => new(true, data);
    public static ServiceResult<T> Fail(string error) => new(false, default, error);
}