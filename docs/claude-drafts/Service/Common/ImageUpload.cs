namespace Service.Common
{
    /// Service layer must not know IFormFile (that is ASP.NET). The controller maps IFormFile -> ImageUpload.
    public sealed record ImageUpload(Stream Content, string FileName, long Length);

    public static class ImageRules
    {
        public const long MaxBytes = 5 * 1024 * 1024;
        public const int MaxImagesPerProduct = 8;

        /// Reads the first bytes and decides the REAL type. Never trust the file name or Content-Type (the client controls both).
        /// Returns the safe extension (".jpg", ".png", ".webp") or null if it is not an allowed image.
        public static string? DetectExtension(Stream s)
        {
            if (!s.CanSeek) return null;

            Span<byte> h = stackalloc byte[12];
            s.Position = 0;
            var read = s.Read(h);
            s.Position = 0;
            if (read < 12) return null;

            if (h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF) return ".jpg";

            if (h[0] == 0x89 && h[1] == 0x50 && h[2] == 0x4E && h[3] == 0x47 &&
                h[4] == 0x0D && h[5] == 0x0A && h[6] == 0x1A && h[7] == 0x0A) return ".png";

            // WebP = "RIFF" .... "WEBP"
            if (h[0] == 0x52 && h[1] == 0x49 && h[2] == 0x46 && h[3] == 0x46 &&
                h[8] == 0x57 && h[9] == 0x45 && h[10] == 0x42 && h[11] == 0x50) return ".webp";

            return null;   // SVG is intentionally NOT allowed: it can carry scripts (stored XSS)
        }
    }
}
