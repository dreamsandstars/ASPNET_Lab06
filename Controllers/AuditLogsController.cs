using System;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SecureBookstore.Mvc.Data;
using SecureBookstore.Mvc.Models;

namespace SecureBookstore.Mvc.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AuditLogsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AuditLogsController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? userName, string? actionName, string? resultName, DateTime? startDate, DateTime? endDate)
        {
            var query = _context.AuditLogs.AsNoTracking();

            if (!string.IsNullOrEmpty(userName))
            {
                query = query.Where(al => al.UserName.ToLower().Contains(userName.ToLower()));
            }

            if (!string.IsNullOrEmpty(actionName))
            {
                query = query.Where(al => al.Action.ToLower().Contains(actionName.ToLower()));
            }

            if (!string.IsNullOrEmpty(resultName))
            {
                query = query.Where(al => al.Result == resultName);
            }

            if (startDate.HasValue)
            {
                query = query.Where(al => al.CreatedAt >= startDate.Value);
            }

            if (endDate.HasValue)
            {
                // Align to end of day
                var endOfDay = endDate.Value.Date.AddDays(1).AddTicks(-1);
                query = query.Where(al => al.CreatedAt <= endOfDay);
            }

            var logs = await query
                .OrderByDescending(al => al.CreatedAt)
                .ToListAsync();

            // Retain filter parameters safely (HTML encoded by Razor on view rendering)
            ViewData["FilterUser"] = userName;
            ViewData["FilterAction"] = actionName;
            ViewData["FilterResult"] = resultName;
            ViewData["FilterStart"] = startDate?.ToString("yyyy-MM-dd");
            ViewData["FilterEnd"] = endDate?.ToString("yyyy-MM-dd");

            return View(logs);
        }

        [HttpGet]
        public async Task<IActionResult> ExportToCsv(string? userName, string? actionName, string? resultName, DateTime? startDate, DateTime? endDate)
        {
            var query = _context.AuditLogs.AsNoTracking();

            if (!string.IsNullOrEmpty(userName))
            {
                query = query.Where(al => al.UserName.ToLower().Contains(userName.ToLower()));
            }

            if (!string.IsNullOrEmpty(actionName))
            {
                query = query.Where(al => al.Action.ToLower().Contains(actionName.ToLower()));
            }

            if (!string.IsNullOrEmpty(resultName))
            {
                query = query.Where(al => al.Result == resultName);
            }

            if (startDate.HasValue)
            {
                query = query.Where(al => al.CreatedAt >= startDate.Value);
            }

            if (endDate.HasValue)
            {
                var endOfDay = endDate.Value.Date.AddDays(1).AddTicks(-1);
                query = query.Where(al => al.CreatedAt <= endOfDay);
            }

            var logs = await query
                .OrderByDescending(al => al.CreatedAt)
                .ToListAsync();

            // Generate CSV
            var csvBuilder = new StringBuilder();
            csvBuilder.AppendLine("Timestamp,User,Action,Entity,Entity ID,Result,IP Address,Note");

            foreach (var log in logs)
            {
                var noteSafe = log.Note.Replace("\"", "\"\"");
                var userSafe = log.UserName.Replace("\"", "\"\"");
                var actionSafe = log.Action.Replace("\"", "\"\"");
                var entitySafe = log.EntityName.Replace("\"", "\"\"");
                var entityIdSafe = log.EntityId.Replace("\"", "\"\"");
                var resultSafe = log.Result.Replace("\"", "\"\"");
                var ipSafe = log.IpAddress.Replace("\"", "\"\"");

                csvBuilder.AppendLine($"\"{log.CreatedAt:yyyy-MM-dd HH:mm:ss}\",\"{userSafe}\",\"{actionSafe}\",\"{entitySafe}\",\"{entityIdSafe}\",\"{resultSafe}\",\"{ipSafe}\",\"{noteSafe}\"");
            }

            // Write an administrative audit log for export action
            var currentUsername = User.Identity?.Name ?? "Unknown";
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";
            var audit = new AuditLog
            {
                Action = "ExportAuditLogs",
                EntityName = "AuditLog",
                EntityId = "All",
                UserName = currentUsername,
                IpAddress = ipAddress,
                CreatedAt = DateTime.UtcNow,
                Result = "Success",
                Note = $"Exported {logs.Count} audit logs to CSV with active filters."
            };
            _context.AuditLogs.Add(audit);
            await _context.SaveChangesAsync();

            var csvBytes = Encoding.UTF8.GetBytes(csvBuilder.ToString());
            return File(csvBytes, "text/csv", $"audit_logs_{DateTime.UtcNow:yyyyMMddHHmmss}.csv");
        }
    }
}
