using System.Threading.Tasks;

namespace SecureBookstore.Mvc.Services
{
    public interface IAuditLogService
    {
        Task LogAsync(string action, string entityName, string entityId, string username, string ipAddress, string result, string note = "");
    }
}
