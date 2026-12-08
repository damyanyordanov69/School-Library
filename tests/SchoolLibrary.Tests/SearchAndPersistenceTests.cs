using SchoolLibrary.Core.Models;
using SchoolLibrary.Core.Services;

namespace SchoolLibrary.Tests;

// Спринт 7 – търсене и постоянно съхранение; Спринт 8 – интеграционен сценарий
public class SearchAndPersistenceTests
{
    private static void Seed(TestEnv env)
    {
        var b1 = env.Service.AddBook("Под игото", "Иван Вазов", null, 1894);
        var b2 = env.Service.AddBook("Тютюн", "Димитър Димов", null, 1951);
        var b3 = env.Service.AddBook("Железният светилник", "Димитър Димов", null, 1952);
        env.Service.AddCopy(b1.Id, "PI-1");
        env.Service.AddCopy(b1.Id, "PI-2");
        env.Service.AddCopy(b2.Id, "TY-1");
        // b3 няма екземпляри
    }

    [Fact]
    public void Search_ByTitle_IsCaseInsensitive_AndPartial()
    {
        using var env = new TestEnv();
        Seed(env);
        var result = env.Service.SearchBooks("ПОД игот").Single();
        Assert.Equal("Под игото", result.Title);
    }

    [Fact]
    public void Search_ByAuthor_ReturnsAllBooksOfAuthor()
    {
        using var env = new TestEnv();
        Seed(env);
        var titles = env.Service.SearchBooks("димов").Select(r => r.Title).ToList();
        Assert.Equal(2, titles.Count);
        Assert.Contains("Тютюн", titles);
        Assert.Contains("Железният светилник", titles);
    }

    [Fact]
    public void Search_NoMatch_ReturnsEmptyList()
    {
        using var env = new TestEnv();
        Seed(env);
        Assert.Empty(env.Service.SearchBooks("несъществуваща"));
    }

    [Fact]
    public void Search_EmptyQuery_ReturnsEverything()
    {
        using var env = new TestEnv();
        Seed(env);
        Assert.Equal(3, env.Service.SearchBooks("").Count);
        Assert.Equal(3, env.Service.SearchBooks(null).Count);
    }

    [Fact]
    public void Search_ShowsAvailability_AndUpdatesAfterBorrowAndReturn()
    {
        using var env = new TestEnv();
        Seed(env);
        env.AddReader();

        var before = env.Service.SearchBooks("Под игото").Single();
        Assert.Equal(2, before.TotalCopies);
        Assert.Equal(2, before.AvailableCopies);

        env.Service.BorrowCopy("R0001", "PI-1");
        var during = env.Service.SearchBooks("Под игото").Single();
        Assert.Equal(2, during.TotalCopies);
        Assert.Equal(1, during.AvailableCopies);

        env.Service.ReturnCopy("PI-1");
        Assert.Equal(2, env.Service.SearchBooks("Под игото").Single().AvailableCopies);
    }

    [Fact]
    public void Search_BookWithoutCopies_ShowsZeroZero()
    {
        using var env = new TestEnv();
        Seed(env);
        var r = env.Service.SearchBooks("светилник").Single();
        Assert.Equal(0, r.TotalCopies);
        Assert.Equal(0, r.AvailableCopies);
    }

    [Fact]
    public void Data_SurvivesRestart()
    {
        using var env = new TestEnv();
        Seed(env);
        env.AddReader();
        var loan = env.Service.BorrowCopy("R0001", "PI-1");

        var restarted = env.Reopen(); // нов обект върху същия файл

        Assert.Equal(3, restarted.SearchBooks(null).Count);
        Assert.Single(restarted.GetReaders());
        var view = restarted.GetActiveLoanViews().Single();
        Assert.Equal("PI-1", view.InventoryNumber);
        Assert.Equal(loan.DueDate, view.DueDate);
        Assert.Equal(1, restarted.SearchBooks("Под игото").Single().AvailableCopies);
    }

    [Fact]
    public void Overdue_IsRecomputedAfterRestart_FromCurrentDate()
    {
        using var env = new TestEnv();
        env.AddReader();
        env.AddBookWithCopies("INV-1");
        var loan = env.Service.BorrowCopy("R0001", "INV-1");

        env.Now = loan.DueDate.AddDays(2);
        var restarted = env.Reopen();
        Assert.Equal(2, restarted.GetOverdueLoans().Single().DaysOverdue);
    }

    [Fact]
    public void EndToEnd_MainScenario_Works()
    {
        using var env = new TestEnv();
        var book = env.Service.AddBook("Тютюн", "Димитър Димов", "9789540900001", 1951);
        env.Service.AddCopy(book.Id, "TY-001");
        env.Service.AddReader("R0007", "Георги Петров", "11Б");

        var found = env.Service.SearchBooks("тютюн").Single();
        Assert.Equal(1, found.AvailableCopies);

        env.Service.BorrowCopy("R0007", "TY-001");
        Assert.Equal(0, env.Service.SearchBooks("тютюн").Single().AvailableCopies);

        env.Now = env.Now.AddDays(5);
        env.Service.ReturnCopy("TY-001");
        Assert.Equal(1, env.Service.SearchBooks("тютюн").Single().AvailableCopies);
        Assert.Empty(env.Service.GetActiveLoanViews());
    }

    [Fact]
    public void DemoData_Seeds_OnlyEmptyDatabase()
    {
        using var env = new TestEnv();
        Assert.True(DemoData.Seed(env.Service));
        Assert.False(DemoData.Seed(env.Service));
        Assert.True(env.Service.SearchBooks(null).Count >= 3);
    }
}
