using System.Windows;
using System.Windows.Controls;
using LibraryManager.Data;
using LibraryManager.Models;

namespace LibraryManager.Windows;

public partial class AuthorsWindow : Window
{
    public AuthorsWindow()
    {
        InitializeComponent();
        LoadAuthors();
    }

    private void LoadAuthors()
    {
        using var db = new LibraryDbContext();
        AuthorsGrid.ItemsSource = db.Authors
            .OrderBy(x => x.LastName)
            .ThenBy(x => x.FirstName)
            .ToList();
    }

    private void Add_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetAuthorData(out var firstName, out var lastName, out var country, out var birthDate))
        {
            return;
        }

        using var db = new LibraryDbContext();
        db.Authors.Add(new Author
        {
            FirstName = firstName,
            LastName = lastName,
            Country = country,
            BirthDate = birthDate
        });
        db.SaveChanges();

        LoadAuthors();
        ClearInputs();
    }

    private void Update_Click(object sender, RoutedEventArgs e)
    {
        if (AuthorsGrid.SelectedItem is not Author selectedAuthor)
        {
            MessageBox.Show("Выберите автора для обновления.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (!TryGetAuthorData(out var firstName, out var lastName, out var country, out var birthDate))
        {
            return;
        }

        using var db = new LibraryDbContext();
        var author = db.Authors.FirstOrDefault(x => x.Id == selectedAuthor.Id);
        if (author is null)
        {
            return;
        }

        author.FirstName = firstName;
        author.LastName = lastName;
        author.Country = country;
        author.BirthDate = birthDate;

        db.SaveChanges();
        LoadAuthors();
    }

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (AuthorsGrid.SelectedItem is not Author selectedAuthor)
        {
            MessageBox.Show("Выберите автора для удаления.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var result = MessageBox.Show(
            "Удалить автора? Все его книги также будут удалены (каскадное удаление).",
            "Подтверждение",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (result != MessageBoxResult.Yes)
        {
            return;
        }

        using var db = new LibraryDbContext();
        var author = db.Authors.FirstOrDefault(x => x.Id == selectedAuthor.Id);
        if (author is null)
        {
            return;
        }

        db.Authors.Remove(author);
        db.SaveChanges();

        LoadAuthors();
        ClearInputs();
    }

    private void Clear_Click(object sender, RoutedEventArgs e)
    {
        ClearInputs();
    }

    private void AuthorsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (AuthorsGrid.SelectedItem is not Author selectedAuthor)
        {
            return;
        }

        FirstNameBox.Text = selectedAuthor.FirstName;
        LastNameBox.Text = selectedAuthor.LastName;
        CountryBox.Text = selectedAuthor.Country;
        BirthDatePicker.SelectedDate = selectedAuthor.BirthDate;
    }

    private bool TryGetAuthorData(out string firstName, out string lastName, out string country, out DateTime birthDate)
    {
        firstName = FirstNameBox.Text.Trim();
        lastName = LastNameBox.Text.Trim();
        country = CountryBox.Text.Trim();
        birthDate = BirthDatePicker.SelectedDate ?? DateTime.MinValue;

        if (string.IsNullOrWhiteSpace(firstName) ||
            string.IsNullOrWhiteSpace(lastName) ||
            string.IsNullOrWhiteSpace(country) ||
            birthDate == DateTime.MinValue)
        {
            MessageBox.Show("Заполните все поля автора.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }

        return true;
    }

    private void ClearInputs()
    {
        FirstNameBox.Text = string.Empty;
        LastNameBox.Text = string.Empty;
        CountryBox.Text = string.Empty;
        BirthDatePicker.SelectedDate = DateTime.Today;
        AuthorsGrid.SelectedItem = null;
    }
}
