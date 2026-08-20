using Google.Apis.Auth.OAuth2;
using Google.Apis.Auth.OAuth2.Flows;
using Google.Apis.Auth.OAuth2.Responses;
using Google.Apis.Drive.v3;
using Google.Apis.Services;
using Microsoft.Extensions.Configuration;
using sms.Application.Interfaces;

namespace sms.Infrastructure.Services
{
    public class GoogleDriveService : IGoogleDriveService
    {
        private readonly DriveService _driveService;
        private readonly string _photoFolderId;

        public GoogleDriveService(IConfiguration config)
        {
            var section = config.GetSection("GoogleDrive");
            _photoFolderId = section["PhotoFolderId"]!;

            var flow = new GoogleAuthorizationCodeFlow(
                new GoogleAuthorizationCodeFlow.Initializer
                {
                    ClientSecrets = new ClientSecrets
                    {
                        ClientId = section["ClientId"]!,
                        ClientSecret = section["ClientSecret"]!
                    },
                    Scopes = new[] { DriveService.Scope.DriveFile }
                }
            );

            var tokenResponse = new TokenResponse
            {
                RefreshToken = section["RefreshToken"]!
            };

            var credential = new UserCredential(flow, "user", tokenResponse);

            _driveService = new DriveService(new BaseClientService.Initializer
            {
                HttpClientInitializer = credential,
                ApplicationName = "SMS Foundation Registration"
            });
        }

        public async Task<string> UploadPhotoAsync(
            string base64Data,
            string fileName,
            string mimeType = "image/jpeg")
        {
            var bytes = Convert.FromBase64String(base64Data);
            var stream = new MemoryStream(bytes);

            var fileMetadata = new Google.Apis.Drive.v3.Data.File
            {
                Name = fileName,
                Parents = new List<string> { _photoFolderId }
            };

            var request = _driveService.Files.Create(fileMetadata, stream, mimeType);
            request.Fields = "id, webViewLink";

            var uploadResult = await request.UploadAsync();

            if (uploadResult.Status != Google.Apis.Upload.UploadStatus.Completed)
                throw new Exception($"Upload failed: {uploadResult.Exception?.Message}");

            var uploadedFile = request.ResponseBody;

            await _driveService.Permissions.Create(
                new Google.Apis.Drive.v3.Data.Permission
                {
                    Type = "anyone",
                    Role = "reader"
                },
                uploadedFile.Id
            ).ExecuteAsync();

            return $"https://drive.google.com/file/d/{uploadedFile.Id}/view";
        }
    }
}