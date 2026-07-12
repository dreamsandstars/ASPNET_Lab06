using System.Collections.Generic;
using SecureBookstore.Mvc.Models;

namespace SecureBookstore.Mvc.ViewModels
{
    public class DashboardViewModel
    {
        public int TotalBooks { get; set; }
        public int TotalOrders { get; set; }
        public int TotalAuditLogs { get; set; }

        public IEnumerable<AuditLog> LatestAuditLogs { get; set; } = new List<AuditLog>();

        // Security metrics for Feature 3
        public int AccessDeniedToday { get; set; }
        public int SensitiveActionsToday { get; set; }
        public int RejectedUploadsToday { get; set; }
    }
}
