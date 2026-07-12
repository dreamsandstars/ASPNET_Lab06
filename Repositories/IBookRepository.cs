using System.Collections.Generic;
using System.Threading.Tasks;
using SecureBookstore.Mvc.Models;

namespace SecureBookstore.Mvc.Repositories
{
    public interface IBookRepository
    {
        Task<IEnumerable<Book>> GetAllAsync();
        Task<IEnumerable<Book>> GetAllWithDeletedAsync();
        Task<Book?> GetByIdAsync(int id);
        Task<Book?> GetByIdWithDeletedAsync(int id);
        Task AddAsync(Book book);
        Task UpdateAsync(Book book);
        Task DeleteAsync(Book book); // Soft delete
        Task RestoreAsync(Book book);
    }
}
