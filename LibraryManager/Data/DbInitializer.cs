using LibraryManager.Models;
using Microsoft.EntityFrameworkCore;

namespace LibraryManager.Data;

public static class DbInitializer
{
    public static void Initialize()
    {
        using var db = new LibraryDbContext();
        db.Database.EnsureCreated();

        if (!db.Authors.Any())
        {
            db.Authors.AddRange(
                new Author { FirstName = "Джордж", LastName = "Оруэлл", BirthDate = new DateTime(1903, 6, 25), Country = "Великобритания" },
                new Author { FirstName = "Агата", LastName = "Кристи", BirthDate = new DateTime(1890, 9, 15), Country = "Великобритания" },
                new Author { FirstName = "Рэй", LastName = "Брэдбери", BirthDate = new DateTime(1920, 8, 22), Country = "США" }
            );
        }

        if (!db.Genres.Any())
        {
            db.Genres.AddRange(
                new Genre { Name = "Фантастика", Description = "Научная фантастика и антиутопии" },
                new Genre { Name = "Детектив", Description = "Расследования и криминальные сюжеты" },
                new Genre { Name = "Классика", Description = "Классическая художественная литература" }
            );
        }

        db.SaveChanges();

        if (!db.Books.Any())
        {
            var orwell = db.Authors.First(x => x.LastName == "Оруэлл");
            var christie = db.Authors.First(x => x.LastName == "Кристи");
            var bradbury = db.Authors.First(x => x.LastName == "Брэдбери");

            var sciFi = db.Genres.First(x => x.Name == "Фантастика");
            var detective = db.Genres.First(x => x.Name == "Детектив");
            var classic = db.Genres.First(x => x.Name == "Классика");

            db.Books.AddRange(
                new Book { Title = "1984", PublishYear = 1949, ISBN = "978-5-17-148765-4", QuantityInStock = 7, AuthorId = orwell.Id, GenreId = sciFi.Id },
                new Book { Title = "Убийство в Восточном экспрессе", PublishYear = 1934, ISBN = "978-5-699-12014-7", QuantityInStock = 4, AuthorId = christie.Id, GenreId = detective.Id },
                new Book { Title = "451° по Фаренгейту", PublishYear = 1953, ISBN = "978-5-699-19873-3", QuantityInStock = 6, AuthorId = bradbury.Id, GenreId = classic.Id }
            );

            db.SaveChanges();
        }
    }
}
