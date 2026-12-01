using System.IO;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Hosting;

namespace HeThongGiaSuToan.Web.Services;

public class ProfileImageService
{
    private const long MaximumFileSize = 2 * 1024 * 1024;
    private static readonly Regex GeneratedFileNamePattern =
        new(@"^[a-f0-9]{32}\.(jpg|png|webp)$", RegexOptions.Compiled);

    private readonly string _avatarDirectory;

    public ProfileImageService(IWebHostEnvironment environment)
    {
        _avatarDirectory = Path.Combine(environment.WebRootPath, "uploads", "avatars");
    }

    public async Task<string> SaveAvatarAsync(
        IFormFile file,
        CancellationToken cancellationToken = default)
    {
        if (file.Length is <= 0 or > MaximumFileSize)
        {
            throw new InvalidDataException("Ảnh đại diện phải có dung lượng tối đa 2 MB.");
        }

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (extension is not (".jpg" or ".jpeg" or ".png" or ".webp"))
        {
            throw new InvalidDataException("Chỉ chấp nhận ảnh JPG, PNG hoặc WebP.");
        }

        await using var input = file.OpenReadStream();
        using var buffer = new MemoryStream((int)file.Length);
        await input.CopyToAsync(buffer, cancellationToken);
        var imageBytes = buffer.ToArray();
        var normalizedExtension = extension == ".jpeg" ? ".jpg" : extension;

        if (!HasValidSignature(imageBytes, normalizedExtension))
        {
            throw new InvalidDataException("Nội dung file không phải ảnh JPG, PNG hoặc WebP hợp lệ.");
        }

        Directory.CreateDirectory(_avatarDirectory);
        var fileName = $"{Guid.NewGuid():N}{normalizedExtension}";
        var physicalPath = Path.Combine(_avatarDirectory, fileName);
        await File.WriteAllBytesAsync(physicalPath, imageBytes, cancellationToken);

        return $"/Profile/Avatar?fileName={fileName}";
    }

    public string? GetAvatarPath(string? fileName)
    {
        if (string.IsNullOrEmpty(fileName) || !GeneratedFileNamePattern.IsMatch(fileName))
        {
            return null;
        }

        var path = Path.Combine(_avatarDirectory, fileName);
        return File.Exists(path) ? path : null;
    }

    public void DeleteAvatar(string? avatarUrl)
    {
        if (string.IsNullOrWhiteSpace(avatarUrl) ||
            !Uri.TryCreate(avatarUrl, UriKind.Relative, out var uri))
        {
            return;
        }

        var fileName = Path.GetFileName(uri.Query.StartsWith("?fileName=", StringComparison.Ordinal)
            ? uri.Query["?fileName=".Length..]
            : string.Empty);
        var path = GetAvatarPath(fileName);
        if (path is not null)
        {
            File.Delete(path);
        }
    }

    private static bool HasValidSignature(byte[] bytes, string extension)
    {
        return extension switch
        {
            ".jpg" => bytes.Length >= 3 &&
                bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF,
            ".png" => bytes.Length >= 8 &&
                bytes.AsSpan(0, 8).SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }),
            ".webp" => bytes.Length >= 12 &&
                bytes.AsSpan(0, 4).SequenceEqual("RIFF"u8) &&
                bytes.AsSpan(8, 4).SequenceEqual("WEBP"u8),
            _ => false
        };
    }
}
