namespace Project_MVC.Services
{
    /// <summary>Saves uploaded images under wwwroot/images/uploads/{folder}.</summary>
    public class ImageStorageService
    {
        private const long MaxBytes = 3 * 1024 * 1024;
        private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
        private const string UploadsRoot = "/images/uploads/";

        private readonly IWebHostEnvironment _env;

        public ImageStorageService(IWebHostEnvironment env) => _env = env;

        /// <summary>Returns an error message, or null when the file is acceptable.</summary>
        public string? Validate(IFormFile file)
        {
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(ext))
                return "Image must be a JPG, PNG or WEBP file.";
            if (file.Length == 0)
                return "The selected image is empty.";
            if (file.Length > MaxBytes)
                return "Image must be 3 MB or smaller.";
            return null;
        }

        public async Task<string> SaveAsync(IFormFile file, string folder)
        {
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            var fileName = $"{Guid.NewGuid():N}{ext}";
            var directory = Path.Combine(_env.WebRootPath, "images", "uploads", folder);
            Directory.CreateDirectory(directory);

            await using var stream = File.Create(Path.Combine(directory, fileName));
            await file.CopyToAsync(stream);
            return $"{UploadsRoot}{folder}/{fileName}";
        }

        /// <summary>Deletes a previously uploaded image. Built-in images are never deleted.</summary>
        public void Delete(string? webPath)
        {
            if (string.IsNullOrEmpty(webPath) || !webPath.StartsWith(UploadsRoot, StringComparison.OrdinalIgnoreCase))
                return;

            var relative = webPath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
            var fullPath = Path.GetFullPath(Path.Combine(_env.WebRootPath, relative));
            var uploadsDir = Path.GetFullPath(Path.Combine(_env.WebRootPath, "images", "uploads"));
            if (fullPath.StartsWith(uploadsDir) && File.Exists(fullPath))
                File.Delete(fullPath);
        }
    }
}
