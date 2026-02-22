using System.Windows;
using System.Windows.Controls;
using LibraryManager.Data;
using LibraryManager.Models;
using LibraryManager.Windows;
using Microsoft.EntityFrameworkCore;

namespace LibraryManager;

public partial class MainWindow : Window
{
    private sealed class FilterItem
    {
        public int? Id { get; init; }
        public string Name { get; init; } = string.Empty;
    }

    public MainWindow()
    {
        InitializeComponent();
        LoadFilters();
        LoadBooks();
    }

    private void LoadFilters()
    {
        using var db = new LibraryDbContext();

        var authors = db.Authors
            .OrderBy(x => x.LastName)
            .ThenBy(x => x.FirstName)
            .Select(x => new FilterItem { Id = x.Id, Name = $"{x.FirstName} {x.LastName}" })
            .ToList();

        var genres = db.Genres
            .OrderBy(x => x.Name)
            .Select(x => new FilterItem { Id = x.Id, Name = x.Name })
            .ToList();

        AuthorFilterCombo.ItemsSource = new[] { new FilterItem { Id = null, Name = "Все авторы" } }.Concat(authors).ToList();
        GenreFilterCombo.ItemsSource = new[] { new FilterItem { Id = null, Name = "Все жанры" } }.Concat(genres).ToList();

        AuthorFilterCombo.SelectedIndex = 0;
        GenreFilterCombo.SelectedIndex = 0;
    }

    private void LoadBooks()
    {
        using var db = new LibraryDbContext();

        var query = db.Books
            .Include(x => x.Author)
            .Include(x => x.Genre)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(SearchTextBox.Text))
        {
            query = query.Where(x => x.Title.Contains(SearchTextBox.Text.Trim()));
        }

        var authorFilter = AuthorFilterCombo.SelectedItem as FilterItem;
        if (authorFilter?.Id is int authorId)
        {
            query = query.Where(x => x.AuthorId == authorId);
        }

        var genreFilter = GenreFilterCombo.SelectedItem as FilterItem;
        if (genreFilter?.Id is int genreId)
        {
            query = query.Where(x => x.GenreId == genreId);
        }

        var books = query
            .OrderBy(x => x.Title)
            .ToList();

        BooksDataGrid.ItemsSource = books;
        SummaryText.Text = $"Найдено книг: {books.Count} | Экземпляров в наличии: {books.Sum(x => x.QuantityInStock)}";
    }

    private void AddBook_Click(object sender, RoutedEventArgs e)
    {
        var window = new BookWindow();
        if (window.ShowDialog() == true)
        {
            LoadBooks();
        }
    }

    private void EditBook_Click(object sender, RoutedEventArgs e)
    {
        if (BooksDataGrid.SelectedItem is not Book selectedBook)
        {
            MessageBox.Show("Выберите книгу для редактирования.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var window = new BookWindow(selectedBook.Id);
        if (window.ShowDialog() == true)
        {
            LoadBooks();
        }
    }

    private void DeleteBook_Click(object sender, RoutedEventArgs e)
    {
        if (BooksDataGrid.SelectedItem is not Book selectedBook)
        {
            MessageBox.Show("Выберите книгу для удаления.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var result = MessageBox.Show($"Удалить книгу \"{selectedBook.Title}\"?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (result != MessageBoxResult.Yes)
        {
            return;
        }

        using var db = new LibraryDbContext();
        var book = db.Books.FirstOrDefault(x => x.Id == selectedBook.Id);
        if (book is null)
        {
            return;
        }

        db.Books.Remove(book);
        db.SaveChanges();
        LoadBooks();
    }

    private void Authors_Click(object sender, RoutedEventArgs e)
    {
        var window = new AuthorsWindow();
        window.ShowDialog();
        LoadFilters();
        LoadBooks();
    }

    private void Genres_Click(object sender, RoutedEventArgs e)
    {
        var window = new GenresWindow();
        window.ShowDialog();
        LoadFilters();
        LoadBooks();
    }

    private void Filter_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded)
        {
            return;
        }

        LoadBooks();
    }

    private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (!IsLoaded)
        {
            return;
        }

        LoadBooks();
    }

    private void ResetFilters_Click(object sender, RoutedEventArgs e)
    {
        SearchTextBox.Text = string.Empty;
        AuthorFilterCombo.SelectedIndex = 0;
        GenreFilterCombo.SelectedIndex = 0;
        LoadBooks();
    }

    private void Refresh_Click(object sender, RoutedEventArgs e)
    {
        LoadFilters();
        LoadBooks();
    }
}
