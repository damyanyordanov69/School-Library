using System.Text.RegularExpressions;
using SchoolLibrary.Core.Models;

namespace SchoolLibrary.Core.Services;

/// <summary>
/// Цялата бизнес логика: книги, екземпляри, читатели, заемане, връщане, просрочия, търсене.
/// Текущата дата се подава отвън (Func), за да може да се тества.
/// </summary>
public class LibraryService
{
    public const int LoanDays = 14;
    public const int MaxActiveLoans = 3;

    private static readonly Regex IsbnRx = new(@"^(\d{9}[\dX]|\d{13})$", RegexOptions.Compiled);
    private static readonly Regex InventoryRx = new(@"^[A-Z0-9\-]{3,20}$", RegexOptions.Compiled);
    private static readonly Regex ReaderCodeRx = new(@"^[A-Z0-9]{3,12}$", RegexOptions.Compiled);

    private readonly ILibraryRepository _repo;
    private readonly Func<DateTime> _now;

    public LibraryService(ILibraryRepository repository, Func<DateTime>? now = null)
    {
        _repo = repository;
        _now = now ?? (() => DateTime.Now);
    }

    private DateTime Today => _now().Date;

    // ---------------------------------------------------------------- Книги

    public Book AddBook(string? title, string? author, string? isbn, int? year)
    {
        var book = ValidateBook(0, title, author, isbn, year);
        book.Id = _repo.AddBook(book);
        return book;
    }

    public Book UpdateBook(int id, string? title, string? author, string? isbn, int? year)
    {
        if (_repo.GetBook(id) == null)
            throw new LibraryException("Книгата не е намерена.");
        var book = ValidateBook(id, title, author, isbn, year);
        _repo.UpdateBook(book);
        return book;
    }

    public Book? GetBook(int id) => _repo.GetBook(id);

    private Book ValidateBook(int id, string? title, string? author, string? isbn, int? year)
    {
        var errors = new List<string>();
        title = (title ?? "").Trim();
        author = (author ?? "").Trim();

        if (title.Length == 0) errors.Add("Заглавието е задължително.");
        else if (title.Length > 200) errors.Add("Заглавието може да е най-много 200 знака.");

        if (author.Length == 0) errors.Add("Авторът е задължителен.");
        else if (author.Length > 150) errors.Add("Авторът може да е най-много 150 знака.");

        string? normIsbn = null;
        if (!string.IsNullOrWhiteSpace(isbn))
        {
            normIsbn = isbn.Replace("-", "").Replace(" ", "").ToUpperInvariant();
            if (!IsbnRx.IsMatch(normIsbn))
                errors.Add("ISBN трябва да е с 10 или 13 знака (цифри; при 10 знака последният може да е X).");
        }

        if (year.HasValue && (year.Value < 1450 || year.Value > Today.Year))
            errors.Add($"Годината трябва да е между 1450 и {Today.Year}.");

        if (errors.Count == 0 && normIsbn != null)
        {
            var dup = _repo.GetBookByIsbn(normIsbn);
            if (dup != null && dup.Id != id)
                errors.Add($"Вече има книга с ISBN {normIsbn}: „{dup.Title}“.");
        }

        ThrowIfAny(errors);
        return new Book { Id = id, Title = title, Author = author, Isbn = normIsbn, Year = year };
    }

    // ----------------------------------------------------------- Екземпляри

    public BookCopy AddCopy(int bookId, string? inventoryNumber)
    {
        if (_repo.GetBook(bookId) == null)
            throw new LibraryException("Изберете книга, към която да добавите екземпляр.");

        var inv = (inventoryNumber ?? "").Trim().ToUpperInvariant();
        if (inv.Length == 0)
            throw new LibraryException("Инвентарният номер е задължителен.");
        if (!InventoryRx.IsMatch(inv))
            throw new LibraryException("Инвентарният номер трябва да е 3–20 знака: букви (латински), цифри и тире.");
        if (_repo.GetCopyByInventory(inv) != null)
            throw new LibraryException($"Инвентарен номер {inv} вече съществува.");

        var copy = new BookCopy { BookId = bookId, InventoryNumber = inv, Status = CopyStatus.Available };
        copy.Id = _repo.AddCopy(copy);
        return copy;
    }

    public List<BookCopy> GetCopies(int bookId) => _repo.GetCopiesByBook(bookId);

    // ------------------------------------------------------------- Читатели

    public Reader AddReader(string? readerCode, string? fullName, string? className)
    {
        var reader = ValidateReader(0, readerCode, fullName, className, true);
        reader.Id = _repo.AddReader(reader);
        return reader;
    }

    public Reader UpdateReader(int id, string? readerCode, string? fullName, string? className, bool isActive)
    {
        if (_repo.GetReader(id) == null)
            throw new LibraryException("Читателят не е намерен.");
        var reader = ValidateReader(id, readerCode, fullName, className, isActive);
        if (!isActive && _repo.GetActiveLoansForReader(id).Count > 0)
            throw new LibraryException("Читател със заети книги не може да бъде деактивиран.");
        _repo.UpdateReader(reader);
        return reader;
    }

    public List<Reader> GetReaders() => _repo.GetReaders().OrderBy(r => r.FullName, StringComparer.CurrentCultureIgnoreCase).ToList();

    private Reader ValidateReader(int id, string? code, string? fullName, string? className, bool isActive)
    {
        var errors = new List<string>();
        code = (code ?? "").Trim().ToUpperInvariant();
        fullName = (fullName ?? "").Trim();
        className = string.IsNullOrWhiteSpace(className) ? null : className.Trim();

        if (code.Length == 0) errors.Add("Номерът на читателя е задължителен.");
        else if (!ReaderCodeRx.IsMatch(code))
            errors.Add("Номерът на читателя трябва да е 3–12 знака: латински букви и цифри.");

        if (fullName.Length == 0) errors.Add("Името е задължително.");
        else if (fullName.Length < 2 || fullName.Length > 100) errors.Add("Името трябва да е между 2 и 100 знака.");

        if (className != null && className.Length > 10) errors.Add("Класът може да е най-много 10 знака.");

        if (errors.Count == 0)
        {
            var dup = _repo.GetReaderByCode(code);
            if (dup != null && dup.Id != id)
                errors.Add($"Номер {code} вече е зает от {dup.FullName}.");
        }

        ThrowIfAny(errors);
        return new Reader { Id = id, ReaderCode = code, FullName = fullName, ClassName = className, IsActive = isActive };
    }

    // ----------------------------------------------------- Заемане / връщане

    public Loan BorrowCopy(string? readerCode, string? inventoryNumber)
    {
        var code = (readerCode ?? "").Trim().ToUpperInvariant();
        var inv = (inventoryNumber ?? "").Trim().ToUpperInvariant();
        if (code.Length == 0) throw new LibraryException("Въведете номер на читател.");
        if (inv.Length == 0) throw new LibraryException("Въведете инвентарен номер.");

        var reader = _repo.GetReaderByCode(code)
            ?? throw new LibraryException($"Няма читател с номер {code}.");
        if (!reader.IsActive)
            throw new LibraryException($"Читателят {reader.FullName} е неактивен и не може да заема.");

        var copy = _repo.GetCopyByInventory(inv)
            ?? throw new LibraryException($"Няма екземпляр с инвентарен номер {inv}.");
        if (copy.Status == CopyStatus.Loaned || _repo.GetActiveLoanForCopy(copy.Id) != null)
            throw new LibraryException($"Екземпляр {inv} вече е зает.");

        var active = _repo.GetActiveLoansForReader(reader.Id);
        var overdue = active.Count(l => l.DueDate < Today);
        if (overdue > 0)
            throw new LibraryException(
                $"{reader.FullName} има {overdue} просрочен(и) заем(и). Новото заемане е блокирано до връщането им.");
        if (active.Count >= MaxActiveLoans)
            throw new LibraryException(
                $"{reader.FullName} вече има {MaxActiveLoans} заети книги (максимум).");

        var loan = new Loan
        {
            BookCopyId = copy.Id,
            ReaderId = reader.Id,
            LoanDate = Today,
            DueDate = Today.AddDays(LoanDays)
        };
        _repo.RegisterLoan(loan);
        return loan;
    }

    public Loan ReturnCopy(string? inventoryNumber)
    {
        var inv = (inventoryNumber ?? "").Trim().ToUpperInvariant();
        if (inv.Length == 0) throw new LibraryException("Въведете инвентарен номер.");

        var copy = _repo.GetCopyByInventory(inv)
            ?? throw new LibraryException($"Няма екземпляр с инвентарен номер {inv}.");
        var loan = _repo.GetActiveLoanForCopy(copy.Id)
            ?? throw new LibraryException($"Екземпляр {inv} не е зает.");

        loan.ReturnDate = Today;
        _repo.CompleteLoan(loan);
        return loan;
    }

    // ----------------------------------------------------- Просрочие, търсене

    public List<LoanView> GetActiveLoanViews()
    {
        var books = _repo.GetBooks().ToDictionary(b => b.Id);
        var copies = _repo.GetCopies().ToDictionary(c => c.Id);
        var readers = _repo.GetReaders().ToDictionary(r => r.Id);
        var today = Today;

        var result = new List<LoanView>();
        foreach (var loan in _repo.GetActiveLoans())
        {
            var copy = copies[loan.BookCopyId];
            var book = books[copy.BookId];
            var reader = readers[loan.ReaderId];
            result.Add(new LoanView
            {
                LoanId = loan.Id,
                InventoryNumber = copy.InventoryNumber,
                BookTitle = book.Title,
                ReaderCode = reader.ReaderCode,
                ReaderName = reader.FullName,
                LoanDate = loan.LoanDate,
                DueDate = loan.DueDate,
                DaysOverdue = Math.Max(0, (today - loan.DueDate).Days)
            });
        }
        return result.OrderBy(v => v.DueDate).ThenBy(v => v.BookTitle).ToList();
    }

    public List<LoanView> GetOverdueLoans() => GetActiveLoanViews().Where(v => v.IsOverdue).ToList();

    public List<BookSearchResult> SearchBooks(string? query)
    {
        var q = (query ?? "").Trim();
        var copies = _repo.GetCopies().ToLookup(c => c.BookId);

        return _repo.GetBooks()
            .Where(b => q.Length == 0
                        || b.Title.Contains(q, StringComparison.OrdinalIgnoreCase)
                        || b.Author.Contains(q, StringComparison.OrdinalIgnoreCase))
            .OrderBy(b => b.Title, StringComparer.CurrentCultureIgnoreCase)
            .Select(b => new BookSearchResult
            {
                Id = b.Id,
                Title = b.Title,
                Author = b.Author,
                Isbn = b.Isbn,
                Year = b.Year,
                TotalCopies = copies[b.Id].Count(),
                AvailableCopies = copies[b.Id].Count(c => c.Status == CopyStatus.Available)
            })
            .ToList();
    }

    private static void ThrowIfAny(List<string> errors)
    {
        if (errors.Count > 0)
            throw new LibraryException(string.Join(Environment.NewLine, errors));
    }
}
