using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SecureBookstore.Mvc.Data;
using SecureBookstore.Mvc.ViewModels;

namespace SecureBookstore.Mvc.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var totalBooks = await _context.Books.CountAsync();
            var totalOrders = await _context.Orders.CountAsync();
            var totalAuditLogs = await _context.AuditLogs.CountAsync();

            // Latest 4 audit logs
            var latestAuditLogs = await _context.AuditLogs
                .OrderByDescending(al => al.CreatedAt)
                .Take(4)
                .AsNoTracking()
                .ToListAsync();

            // Compute security metrics for Feature 3 (today UTC)
            var today = DateTime.UtcNow.Date;

            var accessDeniedToday = await _context.AuditLogs
                .AsNoTracking()
                .Where(al => al.CreatedAt >= today && al.Action == "AccessDenied")
                .CountAsync();

            var sensitiveActions = new[] { "Create", "Edit", "Delete", "Restore", "Upload", "ReplaceBookCover", "AdjustStock" };
            var sensitiveActionsToday = await _context.AuditLogs
                .AsNoTracking()
                .Where(al => al.CreatedAt >= today && sensitiveActions.Contains(al.Action))
                .CountAsync();

            var rejectedUploadsToday = await _context.AuditLogs
                .AsNoTracking()
                .Where(al => al.CreatedAt >= today && 
                             (al.Action == "Upload" || al.Action == "ReplaceBookCover" || al.Action == "UploadBookCover") && 
                             al.Result == "Failure")
                .CountAsync();

            var viewModel = new DashboardViewModel
            {
                TotalBooks = totalBooks,
                TotalOrders = totalOrders,
                TotalAuditLogs = totalAuditLogs,
                LatestAuditLogs = latestAuditLogs,
                AccessDeniedToday = accessDeniedToday,
                SensitiveActionsToday = sensitiveActionsToday,
                RejectedUploadsToday = rejectedUploadsToday
            };

            return View(viewModel);
        }

        [Authorize(Policy = "CanViewAuditLog")]
        public async Task<IActionResult> SystemHealth()
        {
            bool dbHealthy = false;
            try
            {
                dbHealthy = await _context.Database.CanConnectAsync();
            }
            catch
            {
                dbHealthy = false;
            }

            ViewData["DbHealthy"] = dbHealthy;
            ViewData["Title"] = "System Health";
            return View();
        }
    }
}
