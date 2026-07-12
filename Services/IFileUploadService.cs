using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;

namespace SecureBookstore.Mvc.Services
{
    public interface IFileUploadService
    {
        Task<(bool IsSuccess, string FileUrlOrError)> UploadBookCoverAsync(IFormFile file, string? oldFileUrl = null);
    }
}
