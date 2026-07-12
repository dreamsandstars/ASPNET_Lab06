using System;
using System.Threading.Tasks;
using SecureBookstore.Mvc.Data;
using SecureBookstore.Mvc.Models;

namespace SecureBookstore.Mvc.Services
{
    public class AuditLogService : IAuditLogService
    {
        private readonly ApplicationDbContext _context;

        public AuditLogService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task LogAsync(string action, string entityName, string entityId, string username, string ipAddress, string result, string note = "")
        {
            var audit = new AuditLog
            {
                Action = action,
                EntityName = entityName,
                EntityId = entityId,
                UserName = username,
                IpAddress = ipAddress ?? "Unknown",
                CreatedAt = DateTime.UtcNow,
                Result = result,
                Note = note
            };

            _context.AuditLogs.Add(audit);
            await _context.SaveChangesAsync();
        }
    }
}
