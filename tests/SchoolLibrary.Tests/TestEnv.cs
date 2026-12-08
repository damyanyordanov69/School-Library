using Microsoft.Data.Sqlite;
using SchoolLibrary.Core.Models;
using SchoolLibrary.Core.Services;
using SchoolLibrary.Data;

namespace SchoolLibrary.Tests;

/// <summary>Изолирана среда за тест: собствена SQLite база във временен файл и управляема дата.</summary>
public sealed class TestEnv : IDisposable
{
    public string DbPath { get; }
    public DateTime Now { get; set; } = new DateTime(2026, 1, 10, 10, 0, 0);
    public SqliteLibraryRepository Repo { get; }
    public LibraryService Service { get; }

    public TestEnv()
    {
        DbPath = Path.Combine(Path.GetTempPath(), $"library_test_{Guid.NewGuid():N}.db");
        Repo = new SqliteLibraryRepository(DbPath);
        Service = new LibraryService(Repo, () => Now);
    }

    /// <summary>Нов екземпляр на услугата върху същия файл – симулира рестартиране на приложението.</summary>
    public LibraryService Reopen() => new(new SqliteLibraryRepository(DbPath), () => Now);

    public Book AddBook(string title = "Под игото", string author = "Иван Вазов", string? isbn = null)
        => Service.AddBook(title, author, isbn, 1894);

    /// <summary>Книга с по един екземпляр за всеки подаден инвентарен номер.</summary>
    public Book AddBookWithCopies(params string[] inventoryNumbers)
    {
        var book = AddBook($"Книга {Guid.NewGuid():N}".Substring(0, 12), "Автор Тестов");
        foreach (var inv in inventoryNumbers) Service.AddCopy(book.Id, inv);
        return book;
    }

    public Reader AddReader(string code = "R0001", string name = "Мария Иванова")
        => Service.AddReader(code, name, "10А");

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        try { File.Delete(DbPath); } catch { /* не е критично */ }
    }
}
