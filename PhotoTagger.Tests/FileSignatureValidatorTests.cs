using Microsoft.AspNetCore.Http;
using PhotoTagger.Services.Storage;

namespace PhotoTagger.Tests;

public class FileSignatureValidatorTests
{
    private static IFormFile CreateFormFile(byte[] bytes, string fileName)
    {
        var stream = new MemoryStream(bytes);
        return new FormFile(stream, 0, bytes.Length, "file", fileName);
    }

    [Fact]
    public async Task ValidateAsync_ValidPng_ReturnsTrue()
    {
        byte[] pngHeader = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D];
        var file = CreateFormFile(pngHeader, "sample.png");

        var (isValid, error, ext) = await FileSignatureValidator.ValidateAsync(file);

        Assert.True(isValid);
        Assert.Null(error);
        Assert.Equal(".png", ext);
    }

    [Fact]
    public async Task ValidateAsync_FakeJpgWithTextContent_ReturnsFalse()
    {
        var fakeBytes = "not a real jpeg"u8.ToArray();
        var file = CreateFormFile(fakeBytes, "fake.jpg");

        var (isValid, error, _) = await FileSignatureValidator.ValidateAsync(file);

        Assert.False(isValid);
        Assert.NotNull(error);
    }

    [Fact]
    public async Task ValidateAsync_DisallowedExtension_ReturnsFalse()
    {
        var file = CreateFormFile([0x25, 0x50, 0x44, 0x46], "doc.pdf");

        var (isValid, _, _) = await FileSignatureValidator.ValidateAsync(file);

        Assert.False(isValid);
    }

    [Fact]
    public async Task ValidateAsync_EmptyFile_ReturnsFalse()
    {
        var file = CreateFormFile([], "empty.png");

        var (isValid, _, _) = await FileSignatureValidator.ValidateAsync(file);

        Assert.False(isValid);
    }
}