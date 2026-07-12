using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SecureBookstore.Mvc.Data;
using SecureBookstore.Mvc.Models;

namespace SecureBookstore.Mvc.Controllers
{
    [Authorize]
    public class OrdersController : Controller
    {
        private readonly ApplicationDbContext _context;

        public OrdersController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        [Authorize(Roles = "Admin,Staff")]
        public async Task<IActionResult> Index()
        {
            var orders = await _context.Orders
                .AsNoTracking()
                .ToListAsync();

            return View(orders);
        }

        [HttpGet]
        [Authorize(Roles = "Admin,Staff")]
        public async Task<IActionResult> Details(int id)
        {
            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Book)
                .AsNoTracking()
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
            {
                return NotFound();
            }

            return View(order);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(int bookId, int quantity = 1)
        {
            var username = User.Identity?.Name ?? "Unknown";
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";

            if (quantity <= 0)
            {
                TempData["OrderError"] = "Quantity must be at least 1.";
                return RedirectToAction("Details", "Books", new { id = bookId });
            }

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var book = await _context.Books.FirstOrDefaultAsync(b => b.Id == bookId);
                if (book == null)
                {
                    return NotFound();
                }

                if (book.StockQuantity < quantity)
                {
                    TempData["OrderError"] = $"Insufficient stock. Only {book.StockQuantity} units available.";
                    return RedirectToAction("Details", "Books", new { id = bookId });
                }

                // 1. Create Order
                var order = new Order
                {
                    CustomerName = username,
                    OrderDate = DateTime.UtcNow,
                    TotalAmount = book.Price * quantity
                };
                _context.Orders.Add(order);
                await _context.SaveChangesAsync();

                // 2. Create OrderItem
                var orderItem = new OrderItem
                {
                    OrderId = order.Id,
                    BookId = book.Id,
                    Price = book.Price,
                    Quantity = quantity
                };
                _context.OrderItems.Add(orderItem);

                // 3. Deduct stock
                book.StockQuantity -= quantity;
                await _context.SaveChangesAsync();

                // 4. Create Audit Log
                var audit = new AuditLog
                {
                    Action = "CreateOrderTransaction",
                    EntityName = "Order",
                    EntityId = order.Id.ToString(),
                    UserName = username,
                    IpAddress = ipAddress,
                    Result = "Success",
                    Note = $"Order #{order.Id} for {quantity}x '{book.Title}' created successfully via transaction."
                };
                _context.AuditLogs.Add(audit);
                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                TempData["OrderSuccess"] = $"Purchase successful! Order #{order.Id} created.";
                return RedirectToAction("Details", "Books", new { id = bookId });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();

                // Log failure to database
                var audit = new AuditLog
                {
                    Action = "CreateOrderTransaction",
                    EntityName = "Order",
                    EntityId = "New",
                    UserName = username,
                    IpAddress = ipAddress,
                    Result = "Failure",
                    Note = $"Transaction failed: {ex.Message}"
                };
                _context.AuditLogs.Add(audit);
                await _context.SaveChangesAsync();

                TempData["OrderError"] = "An error occurred while processing your order. Please try again.";
                return RedirectToAction("Details", "Books", new { id = bookId });
            }
        }

        [HttpPost]
        [Authorize(Roles = "Admin,Staff")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var username = User.Identity?.Name ?? "Unknown";
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var order = await _context.Orders
                    .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.Book)
                    .FirstOrDefaultAsync(o => o.Id == id);

                if (order == null)
                {
                    return NotFound();
                }

                if (order.CustomerName.StartsWith("[Cancelled]"))
                {
                    TempData["CancelError"] = "Order is already cancelled.";
                    return RedirectToAction(nameof(Index));
                }

                // Restore stock for each book in the order
                foreach (var item in order.OrderItems)
                {
                    if (item.Book != null)
                    {
                        item.Book.StockQuantity += item.Quantity;
                    }
                }

                // Update Order state by prefixing CustomerName
                order.CustomerName = "[Cancelled] " + order.CustomerName;

                await _context.SaveChangesAsync();

                // Create Audit Log
                var audit = new AuditLog
                {
                    Action = "CancelOrderTransaction",
                    EntityName = "Order",
                    EntityId = order.Id.ToString(),
                    UserName = username,
                    IpAddress = ipAddress,
                    Result = "Success",
                    Note = $"Order #{order.Id} cancelled by {username}. Stock returned."
                };
                _context.AuditLogs.Add(audit);
                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                TempData["CancelSuccess"] = $"Order #{order.Id} cancelled and stock returned successfully.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();

                // Log failure to database
                var audit = new AuditLog
                {
                    Action = "CancelOrderTransaction",
                    EntityName = "Order",
                    EntityId = id.ToString(),
                    UserName = username,
                    IpAddress = ipAddress,
                    Result = "Failure",
                    Note = $"Cancel transaction failed: {ex.Message}"
                };
                _context.AuditLogs.Add(audit);
                await _context.SaveChangesAsync();

                TempData["CancelError"] = "An error occurred while cancelling the order.";
                return RedirectToAction(nameof(Index));
            }
        }
    }
}
