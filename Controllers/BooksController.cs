using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SecureBookstore.Mvc.Data;
using SecureBookstore.Mvc.Models;
using SecureBookstore.Mvc.Services;
using SecureBookstore.Mvc.ViewModels;

namespace SecureBookstore.Mvc.Controllers
{
    [Authorize]
    public class BooksController : Controller
    {
        private readonly IBookService _bookService;
        private readonly IFileUploadService _fileUploadService;
        private readonly IAuditLogService _auditLogService;
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;

        public BooksController(
            IBookService bookService,
            IFileUploadService fileUploadService,
            IAuditLogService auditLogService,
            ApplicationDbContext context,
            IWebHostEnvironment env)
        {
            _bookService = bookService;
            _fileUploadService = fileUploadService;
            _auditLogService = auditLogService;
            _context = context;
            _env = env;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? searchString, int? categoryId)
        {
            // Fetch categories for filter dropdown
            ViewBag.Categories = new SelectList(await _context.Categories.AsNoTracking().ToListAsync(), "Id", "Name");

            var query = _context.Books
                .Include(b => b.Category)
                .AsNoTracking();

            if (!string.IsNullOrEmpty(searchString))
            {
                // Safe LINQ query parameterization
                query = query.Where(b => b.Title.ToLower().Contains(searchString.ToLower()) || 
                                         b.Author.ToLower().Contains(searchString.ToLower()));
            }

            if (categoryId.HasValue)
            {
                query = query.Where(b => b.CategoryId == categoryId.Value);
            }

            var books = await query.ToListAsync();

            var listItems = books.Select(b => new BookListItemViewModel
            {
                Id = b.Id,
                Title = b.Title,
                Author = b.Author,
                ISBN = b.ISBN,
                Price = b.Price,
                StockQuantity = b.StockQuantity,
                ImageUrl = b.ImageUrl,
                CategoryName = b.Category?.Name ?? "Unassigned"
            });

            ViewData["CurrentFilter"] = searchString;
            ViewData["CurrentCategory"] = categoryId;

            return View(listItems);
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var book = await _bookService.GetBookByIdAsync(id);
            if (book == null)
            {
                return NotFound();
            }
            return View(book);
        }

        [HttpGet]
        [Authorize(Policy = "CanManageBook")]
        public async Task<IActionResult> Create()
        {
            ViewBag.Categories = new SelectList(await _context.Categories.AsNoTracking().ToListAsync(), "Id", "Name");
            return View();
        }

        [HttpPost]
        [Authorize(Policy = "CanManageBook")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(BookCreateViewModel model)
        {
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";
            var username = User.Identity?.Name ?? "Unknown";

            if (!ModelState.IsValid)
            {
                ViewBag.Categories = new SelectList(await _context.Categories.AsNoTracking().ToListAsync(), "Id", "Name", model.CategoryId);
                return View(model);
            }

            string imageUrl = "/images/default-book.svg";
            if (model.ImageFile != null)
            {
                var uploadResult = await _fileUploadService.UploadBookCoverAsync(model.ImageFile);
                if (uploadResult.IsSuccess)
                {
                    imageUrl = uploadResult.FileUrlOrError;
                }
                else
                {
                    // Log upload failure
                    await _auditLogService.LogAsync("Upload", "Book", "New", username, ipAddress, "Failure", $"File upload failed: {uploadResult.FileUrlOrError}");
                    ModelState.AddModelError("ImageFile", uploadResult.FileUrlOrError);
                    ViewBag.Categories = new SelectList(await _context.Categories.AsNoTracking().ToListAsync(), "Id", "Name", model.CategoryId);
                    return View(model);
                }
            }

            var book = new Book
            {
                Title = model.Title,
                Author = model.Author,
                ISBN = model.ISBN,
                Price = model.Price,
                StockQuantity = model.StockQuantity,
                CategoryId = model.CategoryId,
                ImageUrl = imageUrl
            };

            try
            {
                await _bookService.CreateBookAsync(book);

                await _auditLogService.LogAsync(
                    action: "Create",
                    entityName: "Book",
                    entityId: book.Id.ToString(),
                    username: username,
                    ipAddress: ipAddress,
                    result: "Success",
                    note: $"Book '{book.Title}' created successfully."
                );

                TempData["SuccessMessage"] = $"Book '{book.Title}' created successfully.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                await _auditLogService.LogAsync("Create", "Book", "New", username, ipAddress, "Failure", $"Database write failed: {ex.Message}");
                ModelState.AddModelError(string.Empty, "An error occurred while creating the book.");
                ViewBag.Categories = new SelectList(await _context.Categories.AsNoTracking().ToListAsync(), "Id", "Name", model.CategoryId);
                return View(model);
            }
        }

        [HttpGet]
        [Authorize(Policy = "CanManageBook")]
        public async Task<IActionResult> Edit(int id)
        {
            var book = await _bookService.GetBookByIdAsync(id);
            if (book == null)
            {
                return NotFound();
            }

            var model = new BookEditViewModel
            {
                Id = book.Id,
                Title = book.Title,
                Author = book.Author,
                ISBN = book.ISBN,
                Price = book.Price,
                StockQuantity = book.StockQuantity,
                ImageUrl = book.ImageUrl,
                CategoryId = book.CategoryId,
                RowVersion = book.RowVersion
            };

            ViewBag.Categories = new SelectList(await _context.Categories.AsNoTracking().ToListAsync(), "Id", "Name", book.CategoryId);
            return View(model);
        }

        [HttpPost]
        [Authorize(Policy = "CanManageBook")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(BookEditViewModel model)
        {
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";
            var username = User.Identity?.Name ?? "Unknown";

            if (!ModelState.IsValid)
            {
                ViewBag.Categories = new SelectList(await _context.Categories.AsNoTracking().ToListAsync(), "Id", "Name", model.CategoryId);
                return View(model);
            }

            var book = await _bookService.GetBookByIdAsync(model.Id);
            if (book == null)
            {
                return NotFound();
            }

            // Bind values
            book.Title = model.Title;
            book.Author = model.Author;
            book.ISBN = model.ISBN;
            book.Price = model.Price;
            book.StockQuantity = model.StockQuantity;
            book.CategoryId = model.CategoryId;

            // Enforce concurrency original rowversion
            _context.Entry(book).Property("RowVersion").OriginalValue = model.RowVersion;

            try
            {
                await _bookService.UpdateBookAsync(book);

                await _auditLogService.LogAsync(
                    action: "Edit",
                    entityName: "Book",
                    entityId: book.Id.ToString(),
                    username: username,
                    ipAddress: ipAddress,
                    result: "Success",
                    note: $"Book '{book.Title}' updated successfully."
                );

                TempData["SuccessMessage"] = $"Book '{book.Title}' updated successfully.";
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateConcurrencyException)
            {
                await _auditLogService.LogAsync("Edit", "Book", book.Id.ToString(), username, ipAddress, "Failure", "Concurrency conflict detected during Edit.");
                ModelState.AddModelError(string.Empty, "Another administrator modified this record while you were editing. Please refresh the page.");
                ViewBag.Categories = new SelectList(await _context.Categories.AsNoTracking().ToListAsync(), "Id", "Name", model.CategoryId);
                return View(model);
            }
            catch (Exception ex)
            {
                await _auditLogService.LogAsync("Edit", "Book", book.Id.ToString(), username, ipAddress, "Failure", $"Database write failed: {ex.Message}");
                ModelState.AddModelError(string.Empty, "An error occurred while updating the book.");
                ViewBag.Categories = new SelectList(await _context.Categories.AsNoTracking().ToListAsync(), "Id", "Name", model.CategoryId);
                return View(model);
            }
        }

        [HttpPost]
        [Authorize(Policy = "CanManageBook")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";
            var username = User.Identity?.Name ?? "Unknown";

            var book = await _bookService.GetBookByIdAsync(id);
            if (book == null)
            {
                return NotFound();
            }

            try
            {
                await _bookService.SoftDeleteBookAsync(id);

                await _auditLogService.LogAsync(
                    action: "Delete",
                    entityName: "Book",
                    entityId: id.ToString(),
                    username: username,
                    ipAddress: ipAddress,
                    result: "Success",
                    note: $"Book '{book.Title}' soft-deleted."
                );

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                await _auditLogService.LogAsync("Delete", "Book", id.ToString(), username, ipAddress, "Failure", $"Soft delete failed: {ex.Message}");
                return BadRequest("Failed to delete product.");
            }
        }

        [HttpGet]
        [Authorize(Policy = "CanManageBook")]
        public async Task<IActionResult> Trash()
        {
            var deletedBooks = await _bookService.GetDeletedBooksAsync();
            return View(deletedBooks);
        }

        [HttpPost]
        [Authorize(Policy = "CanManageBook")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Restore(int id)
        {
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";
            var username = User.Identity?.Name ?? "Unknown";

            try
            {
                await _bookService.RestoreBookAsync(id);

                await _auditLogService.LogAsync(
                    action: "Restore",
                    entityName: "Book",
                    entityId: id.ToString(),
                    username: username,
                    ipAddress: ipAddress,
                    result: "Success",
                    note: "Book restored from trash."
                );

                return RedirectToAction(nameof(Trash));
            }
            catch (Exception ex)
            {
                await _auditLogService.LogAsync("Restore", "Book", id.ToString(), username, ipAddress, "Failure", $"Restore failed: {ex.Message}");
                return BadRequest("Failed to restore product.");
            }
        }

        // Feature 1: Adjust Stock GET
        [HttpGet]
        [Authorize(Policy = "CanAdjustStock")]
        public async Task<IActionResult> AdjustStock(int id)
        {
            var book = await _bookService.GetBookByIdAsync(id);
            if (book == null)
            {
                return NotFound();
            }

            var model = new BookAdjustStockViewModel
            {
                Id = book.Id,
                Title = book.Title,
                CurrentStock = book.StockQuantity,
                RowVersion = book.RowVersion
            };

            return View(model);
        }

        // Feature 1: Adjust Stock POST
        [HttpPost]
        [Authorize(Policy = "CanAdjustStock")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AdjustStock(BookAdjustStockViewModel model)
        {
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";
            var username = User.Identity?.Name ?? "Unknown";

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var book = await _bookService.GetBookByIdAsync(model.Id);
            if (book == null)
            {
                return NotFound();
            }

            var finalStock = book.StockQuantity + model.Adjustment;
            if (finalStock < 0)
            {
                ModelState.AddModelError("Adjustment", "Adjustment would result in negative stock quantity.");
                model.Title = book.Title;
                model.CurrentStock = book.StockQuantity;
                return View(model);
            }

            // Update only stock
            book.StockQuantity = finalStock;
            _context.Entry(book).Property("RowVersion").OriginalValue = model.RowVersion;

            try
            {
                await _bookService.UpdateBookAsync(book);

                await _auditLogService.LogAsync(
                    action: "AdjustStock",
                    entityName: "Book",
                    entityId: book.Id.ToString(),
                    username: username,
                    ipAddress: ipAddress,
                    result: "Success",
                    note: $"Adjusted stock of book '{book.Title}' by {model.Adjustment} to {finalStock}."
                );

                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateConcurrencyException)
            {
                await _auditLogService.LogAsync("AdjustStock", "Book", book.Id.ToString(), username, ipAddress, "Failure", "Concurrency conflict detected during AdjustStock.");
                ModelState.AddModelError(string.Empty, "Another administrator modified stock while you were adjusting. Please refresh the page.");
                model.Title = book.Title;
                model.CurrentStock = book.StockQuantity;
                return View(model);
            }
            catch (Exception ex)
            {
                await _auditLogService.LogAsync("AdjustStock", "Book", book.Id.ToString(), username, ipAddress, "Failure", $"Database write failed: {ex.Message}");
                ModelState.AddModelError(string.Empty, "An error occurred while saving the stock adjustment.");
                model.Title = book.Title;
                model.CurrentStock = book.StockQuantity;
                return View(model);
            }
        }

        // Feature 2: Replace Book Cover
        [HttpPost]
        [Authorize(Policy = "CanUploadBookCover")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReplaceBookCover(int id, IFormFile ImageFile)
        {
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";
            var username = User.Identity?.Name ?? "Unknown";

            var book = await _bookService.GetBookByIdAsync(id);
            if (book == null)
            {
                return NotFound();
            }

            if (ImageFile == null || ImageFile.Length == 0)
            {
                TempData["UploadError"] = "No file selected.";
                return RedirectToAction(nameof(Edit), new { id = book.Id });
            }

            // Save new file safely
            var uploadResult = await _fileUploadService.UploadBookCoverAsync(ImageFile);
            if (!uploadResult.IsSuccess)
            {
                await _auditLogService.LogAsync("ReplaceBookCover", "Book", book.Id.ToString(), username, ipAddress, "Failure", $"Replacement image failed: {uploadResult.FileUrlOrError}");
                TempData["UploadError"] = uploadResult.FileUrlOrError;
                return RedirectToAction(nameof(Edit), new { id = book.Id });
            }

            var newImageUrl = uploadResult.FileUrlOrError;
            var oldImageUrl = book.ImageUrl;

            // Bind new cover path
            book.ImageUrl = newImageUrl;

            try
            {
                // Update database
                await _bookService.UpdateBookAsync(book);

                // Success audit
                await _auditLogService.LogAsync(
                    action: "ReplaceBookCover",
                    entityName: "Book",
                    entityId: book.Id.ToString(),
                    username: username,
                    ipAddress: ipAddress,
                    result: "Success",
                    note: $"Cover image of book '{book.Title}' replaced successfully."
                );

                // Safe clean: delete old image file from disk only AFTER DB update succeeds
                if (!string.IsNullOrEmpty(oldImageUrl) && 
                    !oldImageUrl.Equals("/images/default-book.svg", StringComparison.OrdinalIgnoreCase) &&
                    !oldImageUrl.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase) == false)
                {
                    var oldFilePath = Path.Combine(_env.WebRootPath, oldImageUrl.TrimStart('/'));
                    if (System.IO.File.Exists(oldFilePath))
                    {
                        try
                        {
                            System.IO.File.Delete(oldFilePath);
                        }
                        catch
                        {
                            // Silent swallow for file IO errors
                        }
                    }
                }

                TempData["UploadSuccess"] = "Cover image updated successfully.";
                return RedirectToAction(nameof(Edit), new { id = book.Id });
            }
            catch (Exception ex)
            {
                // Rollback new file on database update failure
                var newFilePath = Path.Combine(_env.WebRootPath, newImageUrl.TrimStart('/'));
                if (System.IO.File.Exists(newFilePath))
                {
                    try
                    {
                        System.IO.File.Delete(newFilePath);
                    }
                    catch { }
                }

                await _auditLogService.LogAsync("ReplaceBookCover", "Book", book.Id.ToString(), username, ipAddress, "Failure", $"Database write failed during image replacement: {ex.Message}");
                TempData["UploadError"] = "Failed to update cover image in database.";
                return RedirectToAction(nameof(Edit), new { id = book.Id });
            }
        }
    }
}
