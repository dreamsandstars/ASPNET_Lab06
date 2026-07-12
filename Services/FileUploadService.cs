using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace SecureBookstore.Mvc.Services
{
    public class FileUploadService : IFileUploadService
    {
        private readonly IWebHostEnvironment _env;
        private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
        private const long MaxFileSizeBytes = 2 * 1024 * 1024; // 2MB

        public FileUploadService(IWebHostEnvironment env)
        {
            _env = env;
        }

        public async Task<(bool IsSuccess, string FileUrlOrError)> UploadBookCoverAsync(IFormFile file, string? oldFileUrl = null)
        {
            if (file == null || file.Length == 0)
            {
                return (false, "File is empty.");
            }

            // Size check
            if (file.Length > MaxFileSizeBytes)
            {
                return (false, "File size exceeds the 2MB limit.");
            }

            // Extension check
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(extension))
            {
                return (false, "Only .jpg, .jpeg, .png, and .webp files are allowed.");
            }

            try
            {
                var uploadsDir = Path.Combine(_env.WebRootPath, "uploads");
                if (!Directory.Exists(uploadsDir))
                {
                    Directory.CreateDirectory(uploadsDir);
                }

                // Generate secure random filename
                var uniqueName = $"{Guid.NewGuid()}{extension}";
                var targetFilePath = Path.Combine(uploadsDir, uniqueName);

                // Anti-Path Traversal Check
                var fullPath = Path.GetFullPath(targetFilePath);
                var fullUploadsDir = Path.GetFullPath(uploadsDir);
                if (!fullPath.StartsWith(fullUploadsDir, StringComparison.OrdinalIgnoreCase))
                {
                    return (false, "Invalid target filepath detected.");
                }

                // Save new file
                using (var stream = new FileStream(targetFilePath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }

                // Return the relative web url
                return (true, $"/uploads/{uniqueName}");
            }
            catch (Exception ex)
            {
                return (false, $"An error occurred during file upload: {ex.Message}");
            }
        }
    }
}
