using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using PhotoTagger.Data;
using PhotoTagger.Services.Photos;
using PhotoTagger.Services.Storage;
using PhotoTagger.Services.Taggers;

namespace PhotoTagger.Tests;

public class PhotoServiceTests
{
    private static AppDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options);
    }

    private static IFormFile CreateValidPng(string name = "test.png")
    {
        byte[] pngHeader = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x01, 0x02, 0x03, 0x04];
        return new FormFile(new MemoryStream(pngHeader), 0, pngHeader.Length, "file", name);
    }

    [Fact]
    public async Task UploadAsync_ValidImage_SavesPhotoAndTags()
    {
        await using var db = CreateDb();
        var storage = new FakeStorageService();
        var tagger = new FakeTagger(["nature", "sky"]);
        var service = new PhotoService(db, storage, tagger);

        var result = await service.UploadAsync(CreateValidPng());

        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal(2, result.Data.Tags.Count);
        Assert.Equal(1, await db.Photos.CountAsync());
        Assert.Equal(2, await db.Tags.CountAsync());
    }

    [Fact]
    public async Task UploadAsync_WhenTaggerThrows_DeletesSavedFile()
    {
        await using var db = CreateDb();
        var storage = new FakeStorageService();
        var tagger = new FailingTagger();
        var service = new PhotoService(db, storage, tagger);

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.UploadAsync(CreateValidPng()));

        Assert.Single(storage.DeletedFiles);
        Assert.Equal(0, await db.Photos.CountAsync());
    }

    [Fact]
    public async Task DeleteAsync_ExistingPhoto_RemovesFromDbAndStorage()
    {
        await using var db = CreateDb();
        var storage = new FakeStorageService();
        var tagger = new FakeTagger(["cat"]);
        var service = new PhotoService(db, storage, tagger);

        var upload = await service.UploadAsync(CreateValidPng());
        var deleted = await service.DeleteAsync(upload.Data!.Id);

        Assert.True(deleted);
        Assert.Equal(0, await db.Photos.CountAsync());
        Assert.Single(storage.DeletedFiles);
    }

    [Fact]
    public async Task DeleteAsync_NonExistentId_ReturnsFalse()
    {
        await using var db = CreateDb();
        var service = new PhotoService(db, new FakeStorageService(), new FakeTagger([]));

        var deleted = await service.DeleteAsync(999);

        Assert.False(deleted);
    }

    private sealed class FakeStorageService : IStorageService
    {
        public List<string> DeletedFiles { get; } = [];

        public Task<(string FileName, string PublicPath)> SaveAsync(IFormFile file, string extension, CancellationToken ct = default)
        {
            var name = $"fake{extension}";
            return Task.FromResult((name, $"/uploads/{name}"));
        }

        public Stream OpenRead(string fileName) => new MemoryStream([1, 2, 3]);

        public void Delete(string? publicOrFileName)
        {
            if (!string.IsNullOrWhiteSpace(publicOrFileName))
                DeletedFiles.Add(publicOrFileName);
        }
    }

    private sealed class FakeTagger(IReadOnlyList<string> tags) : ITagger
    {
        public Task<IReadOnlyList<string>> GetTagsAsync(Stream imageStream, CancellationToken ct = default)
            => Task.FromResult(tags);
    }

    private sealed class FailingTagger : ITagger
    {
        public Task<IReadOnlyList<string>> GetTagsAsync(Stream imageStream, CancellationToken ct = default)
            => throw new InvalidOperationException("Vision API error");
    }
}