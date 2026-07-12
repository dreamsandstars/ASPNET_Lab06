using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SecureBookstore.Mvc.Models;

namespace SecureBookstore.Mvc.Data
{
    public static class DbInitializer
    {
        public static async Task SeedAsync(ApplicationDbContext context, UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager)
        {
            // Ensure DB is migrated
            await context.Database.MigrateAsync();

            // Seed Roles
            var roles = new[] { "Admin", "Staff", "User" };
            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }

            // Seed Users
            var demoUsers = new[]
            {
                new { Email = "admin@bookstore.test", Role = "Admin", Password = "Admin@123" },
                new { Email = "staff@bookstore.test", Role = "Staff", Password = "Staff@123" },
                new { Email = "user@bookstore.test", Role = "User", Password = "User@123" }
            };

            foreach (var u in demoUsers)
            {
                var user = await userManager.FindByEmailAsync(u.Email);
                if (user == null)
                {
                    user = new ApplicationUser
                    {
                        UserName = u.Email,
                        Email = u.Email,
                        EmailConfirmed = true
                    };
                    var result = await userManager.CreateAsync(user, u.Password);
                    if (result.Succeeded)
                    {
                        await userManager.AddToRoleAsync(user, u.Role);
                    }
                }
            }

            // Seed Categories
            if (!context.Categories.Any())
            {
                var categories = new List<Category>
                {
                    new Category { Name = "Technology", Description = "Software engineering, computer science, and coding." },
                    new Category { Name = "Fiction", Description = "Novels, stories, and creative literature." },
                    new Category { Name = "History", Description = "Historical logs, stories of nations, and archaeology." }
                };
                context.Categories.AddRange(categories);
                await context.SaveChangesAsync();
            }

            // Seed Books
            if (!context.Books.Any())
            {
                var techCategory = await context.Categories.FirstAsync(c => c.Name == "Technology");
                var fictionCategory = await context.Categories.FirstAsync(c => c.Name == "Fiction");

                var books = new List<Book>
                {
                    new Book
                    {
                        Title = "Clean Code",
                        Author = "Robert C. Martin",
                        ISBN = "978-0132350884",
                        Price = 39.99m,
                        StockQuantity = 15,
                        CategoryId = techCategory.Id,
                        ImageUrl = "/images/default-book.svg"
                    },
                    new Book
                    {
                        Title = "The Pragmatic Programmer",
                        Author = "David Thomas",
                        ISBN = "978-0135957059",
                        Price = 42.50m,
                        StockQuantity = 8,
                        CategoryId = techCategory.Id,
                        ImageUrl = "/images/default-book.svg"
                    },
                    new Book
                    {
                        Title = "Design Patterns",
                        Author = "Erich Gamma",
                        ISBN = "978-0201633610",
                        Price = 49.99m,
                        StockQuantity = 12,
                        CategoryId = techCategory.Id,
                        ImageUrl = "/images/default-book.svg"
                    },
                    new Book
                    {
                        Title = "The Hobbit",
                        Author = "J.R.R. Tolkien",
                        ISBN = "978-0261102217",
                        Price = 14.99m,
                        StockQuantity = 25,
                        CategoryId = fictionCategory.Id,
                        ImageUrl = "/images/default-book.svg"
                    },
                    new Book
                    {
                        Title = "1984",
                        Author = "George Orwell",
                        ISBN = "978-0451524935",
                        Price = 9.99m,
                        StockQuantity = 30,
                        CategoryId = fictionCategory.Id,
                        ImageUrl = "/images/default-book.svg"
                    }
                };
                context.Books.AddRange(books);
                await context.SaveChangesAsync();
            }

            // Seed a transaction order to satisfy "1 luồng nghiệp vụ nhiều bước có transaction"
            if (!context.Orders.Any())
            {
                using var transaction = await context.Database.BeginTransactionAsync();
                try
                {
                    var book = await context.Books.FirstAsync(b => b.Title == "Clean Code");
                    if (book.StockQuantity >= 2)
                    {
                        var order = new Order
                        {
                            CustomerName = "Alice Seed",
                            OrderDate = DateTime.UtcNow,
                            TotalAmount = book.Price * 2
                        };
                        context.Orders.Add(order);
                        await context.SaveChangesAsync();

                        var orderItem = new OrderItem
                        {
                            OrderId = order.Id,
                            BookId = book.Id,
                            Price = book.Price,
                            Quantity = 2
                        };
                        context.OrderItems.Add(orderItem);

                        // Deduct stock
                        book.StockQuantity -= 2;
                        await context.SaveChangesAsync();

                        // Add audit log
                        var audit = new AuditLog
                        {
                            Action = "CreateOrderTransaction",
                            EntityName = "Order",
                            EntityId = order.Id.ToString(),
                            UserName = "System",
                            IpAddress = "127.0.0.1",
                            Result = "Success",
                            Note = $"Order for 2x '{book.Title}' created successfully. Stock updated."
                        };
                        context.AuditLogs.Add(audit);
                        await context.SaveChangesAsync();

                        await transaction.CommitAsync();
                    }
                }
                catch (Exception)
                {
                    await transaction.RollbackAsync();
                }
            }
        }
    }
}
