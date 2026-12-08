using System.Globalization;
using Microsoft.Data.Sqlite;
using SchoolLibrary.Core.Models;
using SchoolLibrary.Core.Services;

namespace SchoolLibrary.Data;

/// <summary>SQLite хранилище. Всяка операция отваря и затваря собствена връзка (проста и безопасна схема).</summary>
public class SqliteLibraryRepository : ILibraryRepository
{
    private const string DateFormat = "yyyy-MM-dd";
    private readonly string _connectionString;

    public SqliteLibraryRepository(string dbPath)
    {
        var dir = Path.GetDirectoryName(Path.GetFullPath(dbPath));
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = dbPath,
            Pooling = false
        }.ToString();

        InitializeSchema();
    }

    // ------------------------------------------------------------ инфраструктура

    private SqliteConnection Open()
    {
        var c = new SqliteConnection(_connectionString);
        c.Open();
        using var pragma = c.CreateCommand();
        pragma.CommandText = "PRAGMA foreign_keys = ON;";
        pragma.ExecuteNonQuery();
        return c;
    }

    private static SqliteCommand Cmd(SqliteConnection c, SqliteTransaction? tx, string sql,
        params (string Name, object? Value)[] ps)
    {
        var cmd = c.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = sql;
        foreach (var (name, value) in ps)
            cmd.Parameters.AddWithValue(name, value ?? DBNull.Value);
        return cmd;
    }

    private List<T> Query<T>(string sql, Func<SqliteDataReader, T> map, params (string, object?)[] ps)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, sql, ps);
        using var r = cmd.ExecuteReader();
        var list = new List<T>();
        while (r.Read()) list.Add(map(r));
        return list;
    }

    private T? QueryOne<T>(string sql, Func<SqliteDataReader, T> map, params (string, object?)[] ps) where T : class
        => Query(sql, map, ps).FirstOrDefault();

    private void Exec(string sql, params (string, object?)[] ps)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, sql, ps);
        cmd.ExecuteNonQuery();
    }

    private int Insert(string sql, params (string, object?)[] ps)
    {
        using var c = Open();
        using var cmd = Cmd(c, null, sql + "; SELECT last_insert_rowid();", ps);
        return Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
    }

    private void InitializeSchema()
    {
        using var c = Open();
        using var cmd = Cmd(c, null, @"
CREATE TABLE IF NOT EXISTS Books(
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Title TEXT NOT NULL,
    Author TEXT NOT NULL,
    Isbn TEXT NULL,
    Year INTEGER NULL);
CREATE UNIQUE INDEX IF NOT EXISTS UX_Books_Isbn ON Books(Isbn) WHERE Isbn IS NOT NULL;

CREATE TABLE IF NOT EXISTS BookCopies(
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    BookId INTEGER NOT NULL REFERENCES Books(Id),
    InventoryNumber TEXT NOT NULL UNIQUE,
    Status INTEGER NOT NULL DEFAULT 0);

CREATE TABLE IF NOT EXISTS Readers(
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    ReaderCode TEXT NOT NULL UNIQUE,
    FullName TEXT NOT NULL,
    ClassName TEXT NULL,
    IsActive INTEGER NOT NULL DEFAULT 1);

CREATE TABLE IF NOT EXISTS Loans(
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    BookCopyId INTEGER NOT NULL REFERENCES BookCopies(Id),
    ReaderId INTEGER NOT NULL REFERENCES Readers(Id),
    LoanDate TEXT NOT NULL,
    DueDate TEXT NOT NULL,
    ReturnDate TEXT NULL);
-- Един екземпляр не може да има два активни заема едновременно.
CREATE UNIQUE INDEX IF NOT EXISTS UX_Loans_ActiveCopy ON Loans(BookCopyId) WHERE ReturnDate IS NULL;
");
        cmd.ExecuteNonQuery();
    }

    // ------------------------------------------------------------------ mappers

    private static string? Str(SqliteDataReader r, int i) => r.IsDBNull(i) ? null : r.GetString(i);
    private static DateTime Date(SqliteDataReader r, int i) =>
        DateTime.ParseExact(r.GetString(i), DateFormat, CultureInfo.InvariantCulture);
    private static string FormatDate(DateTime d) => d.ToString(DateFormat, CultureInfo.InvariantCulture);

    private const string BookCols = "Id, Title, Author, Isbn, Year";
    private static Book MapBook(SqliteDataReader r) => new()
    {
        Id = r.GetInt32(0),
        Title = r.GetString(1),
        Author = r.GetString(2),
        Isbn = Str(r, 3),
        Year = r.IsDBNull(4) ? null : r.GetInt32(4)
    };

    private const string CopyCols = "Id, BookId, InventoryNumber, Status";
    private static BookCopy MapCopy(SqliteDataReader r) => new()
    {
        Id = r.GetInt32(0),
        BookId = r.GetInt32(1),
        InventoryNumber = r.GetString(2),
        Status = (CopyStatus)r.GetInt32(3)
    };

    private const string ReaderCols = "Id, ReaderCode, FullName, ClassName, IsActive";
    private static Reader MapReader(SqliteDataReader r) => new()
    {
        Id = r.GetInt32(0),
        ReaderCode = r.GetString(1),
        FullName = r.GetString(2),
        ClassName = Str(r, 3),
        IsActive = r.GetInt32(4) != 0
    };

    private const string LoanCols = "Id, BookCopyId, ReaderId, LoanDate, DueDate, ReturnDate";
    private static Loan MapLoan(SqliteDataReader r) => new()
    {
        Id = r.GetInt32(0),
        BookCopyId = r.GetInt32(1),
        ReaderId = r.GetInt32(2),
        LoanDate = Date(r, 3),
        DueDate = Date(r, 4),
        ReturnDate = r.IsDBNull(5) ? null : Date(r, 5)
    };

    // -------------------------------------------------------------------- книги

    public List<Book> GetBooks() => Query($"SELECT {BookCols} FROM Books ORDER BY Title", MapBook);

    public Book? GetBook(int id) =>
        QueryOne($"SELECT {BookCols} FROM Books WHERE Id = @id", MapBook, ("@id", id));

    public Book? GetBookByIsbn(string isbn) =>
        QueryOne($"SELECT {BookCols} FROM Books WHERE Isbn = @isbn", MapBook, ("@isbn", isbn));

    public int AddBook(Book b) => Insert(
        "INSERT INTO Books(Title, Author, Isbn, Year) VALUES(@t, @a, @i, @y)",
        ("@t", b.Title), ("@a", b.Author), ("@i", b.Isbn), ("@y", b.Year));

    public void UpdateBook(Book b) => Exec(
        "UPDATE Books SET Title=@t, Author=@a, Isbn=@i, Year=@y WHERE Id=@id",
        ("@t", b.Title), ("@a", b.Author), ("@i", b.Isbn), ("@y", b.Year), ("@id", b.Id));

    // --------------------------------------------------------------- екземпляри

    public List<BookCopy> GetCopies() =>
        Query($"SELECT {CopyCols} FROM BookCopies ORDER BY InventoryNumber", MapCopy);

    public List<BookCopy> GetCopiesByBook(int bookId) =>
        Query($"SELECT {CopyCols} FROM BookCopies WHERE BookId=@b ORDER BY InventoryNumber", MapCopy, ("@b", bookId));

    public BookCopy? GetCopyByInventory(string inventoryNumber) =>
        QueryOne($"SELECT {CopyCols} FROM BookCopies WHERE InventoryNumber=@n", MapCopy, ("@n", inventoryNumber));

    public int AddCopy(BookCopy c) => Insert(
        "INSERT INTO BookCopies(BookId, InventoryNumber, Status) VALUES(@b, @n, @s)",
        ("@b", c.BookId), ("@n", c.InventoryNumber), ("@s", (int)c.Status));

    // ----------------------------------------------------------------- читатели

    public List<Reader> GetReaders() => Query($"SELECT {ReaderCols} FROM Readers ORDER BY FullName", MapReader);

    public Reader? GetReader(int id) =>
        QueryOne($"SELECT {ReaderCols} FROM Readers WHERE Id=@id", MapReader, ("@id", id));

    public Reader? GetReaderByCode(string readerCode) =>
        QueryOne($"SELECT {ReaderCols} FROM Readers WHERE ReaderCode=@c", MapReader, ("@c", readerCode));

    public int AddReader(Reader r) => Insert(
        "INSERT INTO Readers(ReaderCode, FullName, ClassName, IsActive) VALUES(@c, @n, @k, @a)",
        ("@c", r.ReaderCode), ("@n", r.FullName), ("@k", r.ClassName), ("@a", r.IsActive ? 1 : 0));

    public void UpdateReader(Reader r) => Exec(
        "UPDATE Readers SET ReaderCode=@c, FullName=@n, ClassName=@k, IsActive=@a WHERE Id=@id",
        ("@c", r.ReaderCode), ("@n", r.FullName), ("@k", r.ClassName), ("@a", r.IsActive ? 1 : 0), ("@id", r.Id));

    // -------------------------------------------------------------------- заеми

    public List<Loan> GetActiveLoans() =>
        Query($"SELECT {LoanCols} FROM Loans WHERE ReturnDate IS NULL ORDER BY DueDate", MapLoan);

    public List<Loan> GetActiveLoansForReader(int readerId) =>
        Query($"SELECT {LoanCols} FROM Loans WHERE ReaderId=@r AND ReturnDate IS NULL", MapLoan, ("@r", readerId));

    public Loan? GetActiveLoanForCopy(int copyId) =>
        QueryOne($"SELECT {LoanCols} FROM Loans WHERE BookCopyId=@c AND ReturnDate IS NULL", MapLoan, ("@c", copyId));

    public void RegisterLoan(Loan loan)
    {
        using var c = Open();
        using var tx = c.BeginTransaction();
        try
        {
            using (var ins = Cmd(c, tx,
                "INSERT INTO Loans(BookCopyId, ReaderId, LoanDate, DueDate, ReturnDate) " +
                "VALUES(@c, @r, @l, @d, NULL); SELECT last_insert_rowid();",
                ("@c", loan.BookCopyId), ("@r", loan.ReaderId),
                ("@l", FormatDate(loan.LoanDate)), ("@d", FormatDate(loan.DueDate))))
            {
                loan.Id = Convert.ToInt32(ins.ExecuteScalar(), CultureInfo.InvariantCulture);
            }

            using (var upd = Cmd(c, tx, "UPDATE BookCopies SET Status=@s WHERE Id=@id",
                ("@s", (int)CopyStatus.Loaned), ("@id", loan.BookCopyId)))
            {
                upd.ExecuteNonQuery();
            }

            tx.Commit();
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 19) // нарушено ограничение
        {
            throw new LibraryException("Екземплярът вече е зает.");
        }
    }

    public void CompleteLoan(Loan loan)
    {
        if (loan.ReturnDate == null)
            throw new ArgumentException("Липсва дата на връщане.", nameof(loan));

        using var c = Open();
        using var tx = c.BeginTransaction();

        using (var upd = Cmd(c, tx, "UPDATE Loans SET ReturnDate=@d WHERE Id=@id",
            ("@d", FormatDate(loan.ReturnDate.Value)), ("@id", loan.Id)))
        {
            upd.ExecuteNonQuery();
        }

        using (var cp = Cmd(c, tx, "UPDATE BookCopies SET Status=@s WHERE Id=@id",
            ("@s", (int)CopyStatus.Available), ("@id", loan.BookCopyId)))
        {
            cp.ExecuteNonQuery();
        }

        tx.Commit();
    }
}
