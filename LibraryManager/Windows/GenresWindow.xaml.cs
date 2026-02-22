using System.Windows;
using System.Windows.Controls;
using LibraryManager.Data;
using LibraryManager.Models;

namespace LibraryManager.Windows;

public partial class GenresWindow : Window
{
    public GenresWindow()
    {
        InitializeComponent();
        LoadGenres();
    }

    private void LoadGenres()
    {
        using var db = new LibraryDbContext();
        GenresGrid.ItemsSource = db.Genres
            .OrderBy(x => x.Name)
            .ToList();
    }

    private void Add_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetGenreData(out var name, out var description))
        {
            return;
        }

        using var db = new LibraryDbContext();
        db.Genres.Add(new Genre
        {
            Name = name,
            Description = description
        });
        db.SaveChanges();

        LoadGenres();
        ClearInputs();
    }

    private void Update_Click(object sender, RoutedEventArgs e)
    {
        if (GenresGrid.SelectedItem is not Genre selectedGenre)
        {
            MessageBox.Show("Выберите жанр для обновления.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (!TryGetGenreData(out var name, out var description))
        {
            return;
        }

        using var db = new LibraryDbContext();
        var genre = db.Genres.FirstOrDefault(x => x.Id == selectedGenre.Id);
        if (genre is null)
        {
            return;
        }

        genre.Name = name;
        genre.Description = description;

        db.SaveChanges();
        LoadGenres();
    }

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (GenresGrid.SelectedItem is not Genre selectedGenre)
        {
            MessageBox.Show("Выберите жанр для удаления.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var result = MessageBox.Show(
            "Удалить жанр? Все книги этого жанра также будут удалены (каскадное удаление).",
            "Подтверждение",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (result != MessageBoxResult.Yes)
        {
            return;
        }

        using var db = new LibraryDbContext();
        var genre = db.Genres.FirstOrDefault(x => x.Id == selectedGenre.Id);
        if (genre is null)
        {
            return;
        }

        db.Genres.Remove(genre);
        db.SaveChanges();

        LoadGenres();
        ClearInputs();
    }

    private void Clear_Click(object sender, RoutedEventArgs e)
    {
        ClearInputs();
    }

    private void GenresGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (GenresGrid.SelectedItem is not Genre selectedGenre)
        {
            return;
        }

        NameBox.Text = selectedGenre.Name;
        DescriptionBox.Text = selectedGenre.Description;
    }

    private bool TryGetGenreData(out string name, out string description)
    {
        name = NameBox.Text.Trim();
        description = DescriptionBox.Text.Trim();

        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(description))
        {
            MessageBox.Show("Заполните название и описание жанра.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }

        return true;
    }

    private void ClearInputs()
    {
        NameBox.Text = string.Empty;
        DescriptionBox.Text = string.Empty;
        GenresGrid.SelectedItem = null;
    }
}
