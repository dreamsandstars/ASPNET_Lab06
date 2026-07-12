using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SecureBookstore.Mvc.Models;
using SecureBookstore.Mvc.Repositories;

namespace SecureBookstore.Mvc.Services
{
    public class BookService : IBookService
    {
        private readonly IBookRepository _repository;

        public BookService(IBookRepository repository)
        {
            _repository = repository;
        }

        public async Task<IEnumerable<Book>> GetAllBooksAsync()
        {
            return await _repository.GetAllAsync();
        }

        public async Task<IEnumerable<Book>> GetDeletedBooksAsync()
        {
            return await _repository.GetAllWithDeletedAsync();
        }

        public async Task<Book?> GetBookByIdAsync(int id)
        {
            return await _repository.GetByIdAsync(id);
        }

        public async Task<Book?> GetBookByIdWithDeletedAsync(int id)
        {
            return await _repository.GetByIdWithDeletedAsync(id);
        }

        public async Task CreateBookAsync(Book book)
        {
            await _repository.AddAsync(book);
        }

        public async Task UpdateBookAsync(Book book)
        {
            await _repository.UpdateAsync(book);
        }

        public async Task SoftDeleteBookAsync(int id)
        {
            var book = await _repository.GetByIdAsync(id);
            if (book != null)
            {
                await _repository.DeleteAsync(book);
            }
        }

        public async Task RestoreBookAsync(int id)
        {
            var book = await _repository.GetByIdWithDeletedAsync(id);
            if (book != null && book.IsDeleted)
            {
                await _repository.RestoreAsync(book);
            }
        }
    }
}
