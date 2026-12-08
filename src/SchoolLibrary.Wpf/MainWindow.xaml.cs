using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using SchoolLibrary.Core.Models;
using SchoolLibrary.Core.Services;
using SchoolLibrary.Data;

namespace SchoolLibrary.Wpf;

public partial class MainWindow : Window
{
    private readonly LibraryService _library;
    private int? _selectedBookId;
    private int? _selectedReaderId;

    public MainWindow()
    {
        InitializeComponent();
        _library = CreateService();
        Loaded += (_, _) => Run(RefreshAll);
    }

    private static LibraryService CreateService()
    {
        var dbPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "SchoolLibrary", "library.db");
        try
        {
            return new LibraryService(new SqliteLibraryRepository(dbPath));
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Базата данни не може да бъде отворена:\n{dbPath}\n\n{ex.Message}",
                "Критична грешка", MessageBoxButton.OK, MessageBoxImage.Error);
            Environment.Exit(1);
            throw;
        }
    }

    // ------------------------------------------------------------ помощни

    private void Run(Action action)
    {
        try
        {
            action();
            UpdateStats();
        }
        catch (LibraryException ex)
        {
            StatusText.Text = "Операцията е отказана.";
            MessageBox.Show(ex.Message, "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        catch (Exception ex)
        {
            StatusText.Text = "Неочаквана грешка.";
            MessageBox.Show($"Възникна неочаквана грешка:\n{ex.Message}", "Грешка",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private static int? ParseYear(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        if (int.TryParse(text.Trim(), out var year)) return year;
        throw new LibraryException("Годината трябва да е число.");
    }

    private void RefreshAll()
    {
        RefreshBooks();
        RefreshReaders();
        RefreshLoans();
        RefreshOverdue();
    }

    private void Tabs_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        // Събитието "бълбука" от DataGrid-овете вътре в табовете – интересува ни само TabControl.
        if (!ReferenceEquals(e.OriginalSource, Tabs)) return;
        Run(RefreshAll);
    }

    private void UpdateStats()
    {
        var books = _library.SearchBooks(null);
        var loans = _library.GetActiveLoanViews();
        var overdue = loans.Count(l => l.IsOverdue);

        StatBooks.Text = books.Count.ToString();
        StatAvailable.Text = books.Sum(b => b.AvailableCopies).ToString();
        StatLoans.Text = loans.Count.ToString();
        StatOverdue.Text = overdue.ToString();
        StatOverdue.Foreground = overdue > 0
            ? new SolidColorBrush(Color.FromRgb(0xFF, 0xB4, 0xA8))
            : Brushes.White;
    }

    private void SeedDemo_Click(object sender, RoutedEventArgs e) => Run(() =>
    {
        if (DemoData.Seed(_library))
        {
            RefreshAll();
            StatusText.Text = "Демо данните са заредени.";
        }
        else
        {
            MessageBox.Show("Базата вече съдържа данни. Демо данните се зареждат само в празна база.",
                "Демо данни", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    });

    // -------------------------------------------------------------- книги

    private void RefreshBooks()
    {
        var keepId = _selectedBookId;
        var results = _library.SearchBooks(SearchBox.Text);
        BooksGrid.ItemsSource = results;
        EmptyState.Visibility = results.Count == 0 && string.IsNullOrWhiteSpace(SearchBox.Text)
            ? Visibility.Visible
            : Visibility.Collapsed;
        if (keepId != null)
        {
            var item = results.FirstOrDefault(b => b.Id == keepId);
            if (item != null) BooksGrid.SelectedItem = item;
        }
    }

    private void RefreshCopies()
    {
        CopiesGrid.ItemsSource = _selectedBookId == null
            ? null
            : _library.GetCopies(_selectedBookId.Value);
    }

    private void Search_Click(object sender, RoutedEventArgs e) => Run(() =>
    {
        RefreshBooks();
        var count = ((List<BookSearchResult>)BooksGrid.ItemsSource).Count;
        StatusText.Text = count == 0 ? "Няма намерени книги." : $"Намерени книги: {count}.";
    });

    private void ShowAll_Click(object sender, RoutedEventArgs e) => Run(() =>
    {
        SearchBox.Text = "";
        RefreshBooks();
    });

    private void SearchBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) Search_Click(sender, e);
    }

    private void BooksGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (BooksGrid.SelectedItem is BookSearchResult b)
        {
            _selectedBookId = b.Id;
            TitleBox.Text = b.Title;
            AuthorBox.Text = b.Author;
            IsbnBox.Text = b.Isbn ?? "";
            YearBox.Text = b.Year?.ToString() ?? "";
        }
        else
        {
            _selectedBookId = null;
            TitleBox.Text = AuthorBox.Text = IsbnBox.Text = YearBox.Text = "";
        }
        Run(RefreshCopies);
    }

    private void AddBook_Click(object sender, RoutedEventArgs e) => Run(() =>
    {
        var book = _library.AddBook(TitleBox.Text, AuthorBox.Text, IsbnBox.Text, ParseYear(YearBox.Text));
        _selectedBookId = book.Id;
        RefreshBooks();
        StatusText.Text = $"Добавена книга „{book.Title}“. Добавете екземпляри към нея.";
    });

    private void SaveBook_Click(object sender, RoutedEventArgs e) => Run(() =>
    {
        if (_selectedBookId == null)
            throw new LibraryException("Изберете книга от списъка, за да я редактирате.");
        var book = _library.UpdateBook(_selectedBookId.Value,
            TitleBox.Text, AuthorBox.Text, IsbnBox.Text, ParseYear(YearBox.Text));
        RefreshBooks();
        StatusText.Text = $"Промените по „{book.Title}“ са запазени.";
    });

    private void ClearBook_Click(object sender, RoutedEventArgs e)
    {
        _selectedBookId = null;
        BooksGrid.SelectedItem = null;
        TitleBox.Text = AuthorBox.Text = IsbnBox.Text = YearBox.Text = "";
    }

    private void AddCopy_Click(object sender, RoutedEventArgs e) => Run(() =>
    {
        if (_selectedBookId == null)
            throw new LibraryException("Изберете книга, към която да добавите екземпляр.");
        var copy = _library.AddCopy(_selectedBookId.Value, InventoryBox.Text);
        InventoryBox.Text = "";
        RefreshBooks();
        RefreshCopies();
        StatusText.Text = $"Добавен екземпляр {copy.InventoryNumber}.";
    });

    // ----------------------------------------------------------- читатели

    private void RefreshReaders()
    {
        var keepId = _selectedReaderId;
        var readers = _library.GetReaders();
        ReadersGrid.ItemsSource = readers;
        if (keepId != null)
        {
            var item = readers.FirstOrDefault(r => r.Id == keepId);
            if (item != null) ReadersGrid.SelectedItem = item;
        }
    }

    private void ReadersGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ReadersGrid.SelectedItem is Reader r)
        {
            _selectedReaderId = r.Id;
            ReaderCodeBox.Text = r.ReaderCode;
            ReaderNameBox.Text = r.FullName;
            ReaderClassBox.Text = r.ClassName ?? "";
            ReaderActiveBox.IsChecked = r.IsActive;
        }
        else
        {
            _selectedReaderId = null;
        }
    }

    private void AddReader_Click(object sender, RoutedEventArgs e) => Run(() =>
    {
        var reader = _library.AddReader(ReaderCodeBox.Text, ReaderNameBox.Text, ReaderClassBox.Text);
        _selectedReaderId = reader.Id;
        RefreshReaders();
        StatusText.Text = $"Добавен читател {reader.FullName} ({reader.ReaderCode}).";
    });

    private void SaveReader_Click(object sender, RoutedEventArgs e) => Run(() =>
    {
        if (_selectedReaderId == null)
            throw new LibraryException("Изберете читател от списъка, за да го редактирате.");
        var reader = _library.UpdateReader(_selectedReaderId.Value, ReaderCodeBox.Text,
            ReaderNameBox.Text, ReaderClassBox.Text, ReaderActiveBox.IsChecked == true);
        RefreshReaders();
        StatusText.Text = $"Промените по {reader.FullName} са запазени.";
    });

    private void ClearReader_Click(object sender, RoutedEventArgs e)
    {
        _selectedReaderId = null;
        ReadersGrid.SelectedItem = null;
        ReaderCodeBox.Text = ReaderNameBox.Text = ReaderClassBox.Text = "";
        ReaderActiveBox.IsChecked = true;
    }

    // --------------------------------------------- заемане / връщане / просрочие

    private void RefreshLoans() => LoansGrid.ItemsSource = _library.GetActiveLoanViews();

    private void RefreshOverdue()
    {
        var overdue = _library.GetOverdueLoans();
        OverdueGrid.ItemsSource = overdue;
        OverdueSummary.Text = overdue.Count == 0
            ? "Няма просрочени заеми."
            : $"Просрочени заеми: {overdue.Count}";
    }

    private void Borrow_Click(object sender, RoutedEventArgs e) => Run(() =>
    {
        var loan = _library.BorrowCopy(BorrowReaderBox.Text, BorrowInventoryBox.Text);
        BorrowReaderBox.Text = BorrowInventoryBox.Text = "";
        RefreshAll();
        StatusText.Text = $"Заемът е регистриран. Срок за връщане: {loan.DueDate:dd.MM.yyyy}.";
    });

    private void Return_Click(object sender, RoutedEventArgs e) => Run(() =>
    {
        var loan = _library.ReturnCopy(ReturnInventoryBox.Text);
        ReturnInventoryBox.Text = "";
        RefreshAll();
        StatusText.Text = loan.ReturnDate > loan.DueDate
            ? "Книгата е върната (със закъснение)."
            : "Книгата е върната и е отново свободна.";
    });

    private void RefreshOverdue_Click(object sender, RoutedEventArgs e) => Run(RefreshOverdue);
}
