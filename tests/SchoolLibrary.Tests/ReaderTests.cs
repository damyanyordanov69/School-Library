using SchoolLibrary.Core.Services;

namespace SchoolLibrary.Tests;

// Спринт 5 – читатели
public class ReaderTests
{
    [Fact]
    public void AddReader_Valid_IsSaved_WithNormalizedCode()
    {
        using var env = new TestEnv();
        var r = env.Service.AddReader(" r0001 ", "  Мария Иванова ", "10А");
        Assert.True(r.Id > 0);
        Assert.Equal("R0001", r.ReaderCode);
        Assert.Equal("Мария Иванова", r.FullName);
        Assert.True(r.IsActive);
        Assert.Single(env.Service.GetReaders());
    }

    [Theory]
    [InlineData("", "Име")]
    [InlineData("R0001", "")]
    [InlineData("R1", "Име")]            // твърде къс номер
    [InlineData("R 0001", "Име")]        // интервал в номера
    public void AddReader_Invalid_IsRejected(string code, string name)
    {
        using var env = new TestEnv();
        Assert.Throws<LibraryException>(() => env.Service.AddReader(code, name, null));
    }

    [Fact]
    public void AddReader_DuplicateCode_IsRejected()
    {
        using var env = new TestEnv();
        env.AddReader("R0001", "Първи");
        var ex = Assert.Throws<LibraryException>(() => env.Service.AddReader("r0001", "Втори", null));
        Assert.Contains("зает", ex.Message);
    }

    [Fact]
    public void UpdateReader_ChangesData()
    {
        using var env = new TestEnv();
        var r = env.AddReader();
        env.Service.UpdateReader(r.Id, "R0001", "Мария Петрова", "11А", true);
        var loaded = env.Service.GetReaders().Single();
        Assert.Equal("Мария Петрова", loaded.FullName);
        Assert.Equal("11А", loaded.ClassName);
    }

    [Fact]
    public void UpdateReader_CodeOfAnotherReader_IsRejected()
    {
        using var env = new TestEnv();
        env.AddReader("R0001", "Първи");
        var second = env.AddReader("R0002", "Втори");
        Assert.Throws<LibraryException>(() => env.Service.UpdateReader(second.Id, "R0001", "Втори", null, true));
    }

    [Fact]
    public void UpdateReader_CannotDeactivate_WhileHasActiveLoan()
    {
        using var env = new TestEnv();
        var reader = env.AddReader();
        env.AddBookWithCopies("INV-1");
        env.Service.BorrowCopy("R0001", "INV-1");
        var ex = Assert.Throws<LibraryException>(
            () => env.Service.UpdateReader(reader.Id, "R0001", reader.FullName, null, false));
        Assert.Contains("деактивиран", ex.Message);
    }
}
