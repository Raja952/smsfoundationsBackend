using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using Microsoft.Extensions.Configuration;
using sms.Application.Interfaces;
using System.Security.Principal;

namespace sms.Infrastructure.Services
{
    public class CloudinaryService : ICloudinaryService
    {
        private readonly Cloudinary _cloudinary;

        public CloudinaryService(IConfiguration config)
        {
            var section = config.GetSection("Cloudinary");

            var account = new Account(
                section["CloudName"],
                section["ApiKey"],
                section["ApiSecret"]
            );

            _cloudinary = new Cloudinary(account);
            _cloudinary.Api.Secure = true; // always use HTTPS
        }

        public async Task<string> UploadPhotoAsync(
            string base64Data,
            string fileName,
            string mimeType = "image/jpeg")
        {
            // Convert Base64 to stream
            var bytes = Convert.FromBase64String(base64Data);
            var stream = new MemoryStream(bytes);

            // Remove extension from fileName for public_id
            var publicId = Path.GetFileNameWithoutExtension(fileName);

            var uploadParams = new ImageUploadParams
            {
                File = new FileDescription(fileName, stream),
                PublicId = $"sms-registrations/{publicId}",
                Overwrite = false,
                Transformation = new Transformation()
                                     .Width(400)
                                     .Height(500)
                                     .Crop("fill")
                                     .Gravity("face")  // auto-center on face
                                     .Quality("auto")
                                     .FetchFormat("auto")
            };

            var result = await _cloudinary.UploadAsync(uploadParams);

            if (result.Error != null)
                throw new Exception($"Cloudinary upload failed: {result.Error.Message}");

            // Return the secure URL of the uploaded photo
            return result.SecureUrl.ToString();
        }
    }
}