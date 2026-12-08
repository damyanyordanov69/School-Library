using SchoolLibrary.Core.Models;
using SchoolLibrary.Core.Services;

namespace SchoolLibrary.Tests;

// Спринт 5 – книги и екземпляри
public class BookTests
{
    [Fact]
    public void AddBook_ValidData_IsSavedAndCanBeRead()
    {
        using var env = new TestEnv();
        var book = env.Service.AddBook("  Под игото ", "Иван Вазов", "978-954-09-0000-1", 1894);

        Assert.True(book.Id > 0);
        var loaded = env.Service.GetBook(book.Id);
        Assert.NotNull(loaded);
        Assert.Equal("Под игото", loaded!.Title);           // изрязани интервали
        Assert.Equal("9789540900001", loaded.Isbn);          // нормализиран ISBN
    }

    [Theory]
    [InlineData("", "Автор")]
    [InlineData("   ", "Автор")]
    [InlineData("Заглавие", "")]
    public void AddBook_MissingRequiredField_IsRejected(string title, string author)
    {
        using var env = new TestEnv();
        Assert.Throws<LibraryException>(() => env.Service.AddBook(title, author, null, null));
    }

    [Fact]
    public void AddBook_ReportsAllErrorsTogether()
    {
        using var env = new TestEnv();
        var ex = Assert.Throws<LibraryException>(() => env.Service.AddBook("", "", "abc", 3000));
        Assert.Contains("Заглавието", ex.Message);
        Assert.Contains("Авторът", ex.Message);
        Assert.Contains("ISBN", ex.Message);
        Assert.Contains("Годината", ex.Message);
    }

    [Fact]
    public void AddBook_DuplicateIsbn_IsRejected()
    {
        using var env = new TestEnv();
        env.Service.AddBook("Първа", "А", "9789540900001", null);
        var ex = Assert.Throws<LibraryException>(() => env.Service.AddBook("Втора", "Б", "978-954-09-0000-1", null));
        Assert.Contains("ISBN", ex.Message);
    }

    [Fact]
    public void UpdateBook_ChangesData_AndKeepsOwnIsbn()
    {
        using var env = new TestEnv();
        var b = env.Service.AddBook("Стара", "А", "9789540900001", 2000);
        env.Service.UpdateBook(b.Id, "Нова", "А", "9789540900001", 2001); // същият ISBN на същата книга е позволен
        var loaded = env.Service.GetBook(b.Id)!;
        Assert.Equal("Нова", loaded.Title);
        Assert.Equal(2001, loaded.Year);
    }

    [Fact]
    public void UpdateBook_IsbnOfAnotherBook_IsRejected()
    {
        using var env = new TestEnv();
        env.Service.AddBook("Първа", "А", "9789540900001", null);
        var second = env.Service.AddBook("Втора", "Б", "9789540900002", null);
        Assert.Throws<LibraryException>(() => env.Service.UpdateBook(second.Id, "Втора", "Б", "9789540900001", null));
    }

    [Fact]
    public void UpdateBook_Unknown_IsRejected()
    {
        using var env = new TestEnv();
        Assert.Throws<LibraryException>(() => env.Service.UpdateBook(999, "X", "Y", null, null));
    }

    [Fact]
    public void AddCopy_ValidInventory_IsSaved_AndAvailable()
    {
        using var env = new TestEnv();
        var book = env.AddBook();
        var copy = env.Service.AddCopy(book.Id, " pi-001 ");
        Assert.Equal("PI-001", copy.InventoryNumber);
        Assert.Equal(CopyStatus.Available, copy.Status);
        Assert.Single(env.Service.GetCopies(book.Id));
    }

    [Fact]
    public void AddCopy_DuplicateInventory_IsRejected_EvenForAnotherBook()
    {
        using var env = new TestEnv();
        var b1 = env.AddBook("Първа", "А");
        var b2 = env.AddBook("Втора", "Б");
        env.Service.AddCopy(b1.Id, "INV-1");
        var ex = Assert.Throws<LibraryException>(() => env.Service.AddCopy(b2.Id, "inv-1"));
        Assert.Contains("съществува", ex.Message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("A")]
    [InlineData("с кирилица")]
    [InlineData("ИМА ИНТЕРВАЛ")]
    public void AddCopy_InvalidInventory_IsRejected(string inv)
    {
        using var env = new TestEnv();
        var book = env.AddBook();
        Assert.Throws<LibraryException>(() => env.Service.AddCopy(book.Id, inv));
    }

    [Fact]
    public void AddCopy_ForMissingBook_IsRejected()
    {
        using var env = new TestEnv();
        Assert.Throws<LibraryException>(() => env.Service.AddCopy(12345, "INV-1"));
    }
}
