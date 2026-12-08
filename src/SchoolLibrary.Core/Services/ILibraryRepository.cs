using SchoolLibrary.Core.Models;

namespace SchoolLibrary.Core.Services;

/// <summary>Абстракция на хранилището. Реализацията (SQLite) е в проекта SchoolLibrary.Data.</summary>
public interface ILibraryRepository
{
    // Книги
    List<Book> GetBooks();
    Book? GetBook(int id);
    Book? GetBookByIsbn(string isbn);
    int AddBook(Book book);
    void UpdateBook(Book book);

    // Екземпляри
    List<BookCopy> GetCopies();
    List<BookCopy> GetCopiesByBook(int bookId);
    BookCopy? GetCopyByInventory(string inventoryNumber);
    int AddCopy(BookCopy copy);

    // Читатели
    List<Reader> GetReaders();
    Reader? GetReader(int id);
    Reader? GetReaderByCode(string readerCode);
    int AddReader(Reader reader);
    void UpdateReader(Reader reader);

    // Заеми
    List<Loan> GetActiveLoans();
    List<Loan> GetActiveLoansForReader(int readerId);
    Loan? GetActiveLoanForCopy(int copyId);

    /// <summary>Атомарно: записва заема и маркира екземпляра като зает.</summary>
    void RegisterLoan(Loan loan);

    /// <summary>Атомарно: записва датата на връщане и освобождава екземпляра.</summary>
    void CompleteLoan(Loan loan);
}
