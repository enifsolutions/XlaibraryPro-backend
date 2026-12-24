using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using XlibraryPro.Application.Common.Security;

namespace XlibraryPro.API.Controllers;

[ApiController]
[Authorize(Policy = Permissions.ManageBooks)]
[Route("api/upload")]
public class UploadController : ControllerBase
{
    // The only folders under wwwroot/images that may be written to.
    private static readonly string[] Folders = ["covers"];

    private readonly IWebHostEnvironment _env;

    public UploadController(IWebHostEnvironment env)
    {
        _env = env;
    }

    // POST api/upload/image?folder=covers
    // The server names the file. Nothing from the client's file name is used.
    [HttpPost("image")]
    public async Task<IActionResult> UploadImage(IFormFile file, [FromQuery] string folder = "covers")
    {
        if (!Folders.Contains(folder, StringComparer.Ordinal))
            return BadRequest(new { error = "Unknown folder." });

        if (file is null || file.Length == 0)
            return BadRequest(new { error = "No file provided." });

        if (file.Length > 5 * 1024 * 1024)
            return BadRequest(new { error = "File size must not exceed 5 MB." });

        var type = await DetectImageAsync(file);
        if (type is null)
            return BadRequest(new { error = "Only image files are allowed (jpg, png, webp, gif)." });

        var wwwroot = _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");
        var folderPath = Path.Combine(wwwroot, "images", folder);
        Directory.CreateDirectory(folderPath);

        var savedName = $"{Guid.NewGuid()}{type.Value.Extension}";

        await using (var stream = new FileStream(Path.Combine(folderPath, savedName), FileMode.CreateNew))
            await file.CopyToAsync(stream);

        return Ok(new
        {
            url = $"/images/{folder}/{savedName}",
            filename = savedName,
            folder,
            size = file.Length,
            mimeType = type.Value.MimeType,
        });
    }

    /// <summary>The kind of image by its first bytes, or null when it is none of the allowed ones.</summary>
    private static async Task<(string Extension, string MimeType)?> DetectImageAsync(IFormFile file)
    {
        var header = new byte[12];
        await using var stream = file.OpenReadStream();
        var read = await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false);
        ReadOnlySpan<byte> bytes = header.AsSpan(0, read);

        if (bytes.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF]))
            return (".jpg", "image/jpeg");
        if (bytes.StartsWith((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]))
            return (".png", "image/png");
        if (bytes.StartsWith("GIF87a"u8) || bytes.StartsWith("GIF89a"u8))
            return (".gif", "image/gif");
        if (bytes.Length >= 12 && bytes.StartsWith("RIFF"u8) && bytes[8..12].SequenceEqual("WEBP"u8))
            return (".webp", "image/webp");
        return null;
    }
}
