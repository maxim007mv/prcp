using System.Windows;
using LibraryManager.Data;
using LibraryManager.Models;

namespace LibraryManager.Windows;

public partial class BookWindow : Window
{
    private sealed class LookupItem
    {
        public int Id { get; init; }
        public string Name { get; init; } = string.Empty;
    }

    private readonly int? _bookId;

    public BookWindow(int? bookId = null)
    {
        InitializeComponent();
        _bookId = bookId;

        LoadLookups();

        if (_bookId.HasValue)
        {
            HeaderText.Text = "Редактирование книги";
            LoadBookData(_bookId.Value);
        }
    }

    private void LoadLookups()
    {
        using var db = new LibraryDbContext();

        AuthorCombo.ItemsSource = db.Authors
            .OrderBy(x => x.LastName)
            .ThenBy(x => x.FirstName)
            .Select(x => new LookupItem { Id = x.Id, Name = $"{x.FirstName} {x.LastName}" })
            .ToList();

        GenreCombo.ItemsSource = db.Genres
            .OrderBy(x => x.Name)
            .Select(x => new LookupItem { Id = x.Id, Name = x.Name })
            .ToList();
    }

    private void LoadBookData(int bookId)
    {
        using var db = new LibraryDbContext();
        var book = db.Books.FirstOrDefault(x => x.Id == bookId);
        if (book is null)
        {
            return;
        }

        TitleTextBox.Text = book.Title;
        PublishYearTextBox.Text = book.PublishYear.ToString();
        IsbnTextBox.Text = book.ISBN;
        QuantityTextBox.Text = book.QuantityInStock.ToString();

        SelectLookupById(AuthorCombo, book.AuthorId);
        SelectLookupById(GenreCombo, book.GenreId);
    }

    private static void SelectLookupById(System.Windows.Controls.ComboBox comboBox, int id)
    {
        foreach (var item in comboBox.Items)
        {
            if (item is LookupItem lookup && lookup.Id == id)
            {
                comboBox.SelectedItem = item;
                break;
            }
        }
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TitleTextBox.Text) ||
            string.IsNullOrWhiteSpace(IsbnTextBox.Text) ||
            AuthorCombo.SelectedItem is not LookupItem selectedAuthor ||
            GenreCombo.SelectedItem is not LookupItem selectedGenre ||
            !int.TryParse(PublishYearTextBox.Text, out var publishYear) ||
            !int.TryParse(QuantityTextBox.Text, out var quantity))
        {
            MessageBox.Show("Заполните все поля корректно.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (publishYear < 1000 || publishYear > DateTime.Now.Year)
        {
            MessageBox.Show("Некорректный год публикации.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (quantity < 0)
        {
            MessageBox.Show("Количество не может быть отрицательным.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        using var db = new LibraryDbContext();

        Book book;
        if (_bookId.HasValue)
        {
            book = db.Books.First(x => x.Id == _bookId.Value);
        }
        else
        {
            book = new Book();
            db.Books.Add(book);
        }

        book.Title = TitleTextBox.Text.Trim();
        book.ISBN = IsbnTextBox.Text.Trim();
        book.PublishYear = publishYear;
        book.QuantityInStock = quantity;
        book.AuthorId = selectedAuthor.Id;
        book.GenreId = selectedGenre.Id;

        db.SaveChanges();
        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
