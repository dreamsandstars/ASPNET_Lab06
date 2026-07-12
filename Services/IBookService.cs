using System.Collections.Generic;
using System.Threading.Tasks;
using SecureBookstore.Mvc.Models;

namespace SecureBookstore.Mvc.Services
{
    public interface IBookService
    {
        Task<IEnumerable<Book>> GetAllBooksAsync();
        Task<IEnumerable<Book>> GetDeletedBooksAsync();
        Task<Book?> GetBookByIdAsync(int id);
        Task<Book?> GetBookByIdWithDeletedAsync(int id);
        Task CreateBookAsync(Book book);
        Task UpdateBookAsync(Book book);
        Task SoftDeleteBookAsync(int id);
        Task RestoreBookAsync(int id);
    }
}
