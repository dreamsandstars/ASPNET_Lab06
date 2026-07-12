using System;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SecureBookstore.Mvc.Data;

namespace SecureBookstore.Mvc.Controllers
{
    [ApiController]
    [Route("api/books")]
    public class ApiBooksController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public ApiBooksController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var book = await _context.Books
                .Include(b => b.Category)
                .AsNoTracking()
                .FirstOrDefaultAsync(b => b.Id == id);

            if (book == null)
            {
                var traceId = Activity.Current?.Id ?? HttpContext.TraceIdentifier;
                return NotFound(new ProblemDetails
                {
                    Title = "Book Not Found",
                    Status = 404,
                    Detail = $"Book with ID {id} does not exist in our catalog.",
                    Instance = HttpContext.Request.Path,
                    Extensions =
                    {
                        ["errorCode"] = "BOOK_NOT_FOUND",
                        ["traceId"] = traceId
                    }
                });
            }

            return Ok(new
            {
                book.Id,
                book.Title,
                book.Author,
                book.ISBN,
                book.Price,
                book.StockQuantity,
                book.ImageUrl,
                Category = book.Category?.Name ?? "Unassigned"
            });
        }

        [HttpGet("search")]
        public async Task<IActionResult> Search([FromQuery] string? keyword)
        {
            var traceId = Activity.Current?.Id ?? HttpContext.TraceIdentifier;

            if (string.IsNullOrWhiteSpace(keyword))
            {
                ModelState.AddModelError("keyword", "Keyword parameter cannot be empty.");
                return ValidationProblem(new ValidationProblemDetails(ModelState)
                {
                    Title = "Invalid Search Query",
                    Status = 400,
                    Detail = "One or more validation errors occurred.",
                    Instance = HttpContext.Request.Path
                });
            }

            if (keyword.Length > 100)
            {
                ModelState.AddModelError("keyword", "Keyword cannot exceed 100 characters.");
                return ValidationProblem(new ValidationProblemDetails(ModelState)
                {
                    Title = "Invalid Search Query",
                    Status = 400,
                    Detail = "One or more validation errors occurred.",
                    Instance = HttpContext.Request.Path
                });
            }

            // Safe parameterized LINQ query
            var books = await _context.Books
                .AsNoTracking()
                .Where(b => b.Title.ToLower().Contains(keyword.ToLower()) || 
                             b.Author.ToLower().Contains(keyword.ToLower()))
                .Select(b => new
                {
                    b.Id,
                    b.Title,
                    b.Author,
                    b.ISBN,
                    b.Price,
                    b.StockQuantity,
                    b.ImageUrl
                })
                .ToListAsync();

            if (!books.Any())
            {
                return NotFound(new ProblemDetails
                {
                    Title = "No Results Found",
                    Status = 404,
                    Detail = $"No books matched the search keyword: '{keyword}'.",
                    Instance = HttpContext.Request.Path,
                    Extensions =
                    {
                        ["errorCode"] = "NO_BOOKS_FOUND",
                        ["traceId"] = traceId
                    }
                });
            }

            return Ok(books);
        }
    }
}
