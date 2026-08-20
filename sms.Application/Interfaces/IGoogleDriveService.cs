using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sms.Application.Interfaces
{
    public interface IGoogleDriveService
    {
        Task<string> UploadPhotoAsync(
            string base64Data,
            string fileName,
            string mimeType = "image/jpeg");
    }
}
