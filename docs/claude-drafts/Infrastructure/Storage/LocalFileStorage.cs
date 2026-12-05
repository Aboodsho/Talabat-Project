using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using Service.Interfaces;

namespace Infrastructure.Storage
{
    /// Saves under {WebRoot}/uploads/{folder}/{guid}{ext}. Name is generated: the client's file name is never used (path traversal, overwrite).
    /// Production: swap for Azure Blob / S3 behind the same IFileStorage (local disk breaks with multiple servers / containers without a volume).
    public sealed class LocalFileStorage(IWebHostEnvironment env, ILogger<LocalFileStorage> logger) : IFileStorage
    {
        private string Root => Path.Combine(env.WebRootPath ?? Path.Combine(env.ContentRootPath, "wwwroot"), "uploads");

        public async Task<string> SaveAsync(Stream content, string extension, string folder, CancellationToken cancellationToken = default)
        {
            if (extension is not (".jpg" or ".png" or ".webp"))
                throw new ArgumentException("Extension not allowed.", nameof(extension));
            if (folder.Any(c => !char.IsLetterOrDigit(c)))
                throw new ArgumentException("Invalid folder.", nameof(folder));

            var dir = Path.Combine(Root, folder);
            Directory.CreateDirectory(dir);

            var name = $"{Guid.NewGuid():N}{extension}";
            await using var file = new FileStream(Path.Combine(dir, name), FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true);
            content.Position = 0;
            await content.CopyToAsync(file, cancellationToken);

            return $"/uploads/{folder}/{name}";
        }

        public Task DeleteAsync(string relativeUrl, CancellationToken cancellationToken = default)
        {
            try
            {
                var name = Path.GetFileName(relativeUrl);                       // drop any path part
                var folder = Path.GetFileName(Path.GetDirectoryName(relativeUrl.Replace('/', Path.DirectorySeparatorChar)) ?? "");
                var full = Path.Combine(Root, folder, name);
                if (File.Exists(full)) File.Delete(full);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Could not delete file {Url}", relativeUrl);
            }
            return Task.CompletedTask;
        }
    }
}
