using SchoolLibrary.Core.Models;
using SchoolLibrary.Core.Services;

namespace SchoolLibrary.Tests;

// Спринт 6 – заемане и връщане; Спринт 7 – просрочие (гранични случаи)
public class LoanTests
{
    [Fact]
    public void Borrow_FreeCopy_Succeeds_SetsDueDate_AndMarksCopyLoaned()
    {
        using var env = new TestEnv();
        env.AddReader();
        var book = env.AddBookWithCopies("INV-1");

        var loan = env.Service.BorrowCopy("R0001", "INV-1");

        Assert.Equal(env.Now.Date, loan.LoanDate);
        Assert.Equal(env.Now.Date.AddDays(LibraryService.LoanDays), loan.DueDate);
        Assert.Null(loan.ReturnDate);
        Assert.Equal(CopyStatus.Loaned, env.Service.GetCopies(book.Id).Single().Status);
    }

    [Fact]
    public void Borrow_SameCopyTwice_IsRejected()
    {
        using var env = new TestEnv();
        env.AddReader("R0001", "Първи");
        env.AddReader("R0002", "Втори");
        env.AddBookWithCopies("INV-1");
        env.Service.BorrowCopy("R0001", "INV-1");

        var ex = Assert.Throws<LibraryException>(() => env.Service.BorrowCopy("R0002", "INV-1"));
        Assert.Contains("зает", ex.Message);
        Assert.Single(env.Service.GetActiveLoanViews());
    }

    [Fact]
    public void Database_RejectsSecondActiveLoanOfSameCopy_EvenBypassingService()
    {
        using var env = new TestEnv();
        var r1 = env.AddReader("R0001", "Първи");
        var r2 = env.AddReader("R0002", "Втори");
        var book = env.AddBookWithCopies("INV-1");
        var copy = env.Service.GetCopies(book.Id).Single();

        env.Repo.RegisterLoan(new Loan { BookCopyId = copy.Id, ReaderId = r1.Id, LoanDate = env.Now.Date, DueDate = env.Now.Date.AddDays(14) });
        Assert.Throws<LibraryException>(() =>
            env.Repo.RegisterLoan(new Loan { BookCopyId = copy.Id, ReaderId = r2.Id, LoanDate = env.Now.Date, DueDate = env.Now.Date.AddDays(14) }));
    }

    [Fact]
    public void Borrow_UnknownReader_IsRejected()
    {
        using var env = new TestEnv();
        env.AddBookWithCopies("INV-1");
        var ex = Assert.Throws<LibraryException>(() => env.Service.BorrowCopy("NOPE1", "INV-1"));
        Assert.Contains("читател", ex.Message);
    }

    [Fact]
    public void Borrow_UnknownCopy_IsRejected()
    {
        using var env = new TestEnv();
        env.AddReader();
        var ex = Assert.Throws<LibraryException>(() => env.Service.BorrowCopy("R0001", "MISSING"));
        Assert.Contains("екземпляр", ex.Message);
    }

    [Theory]
    [InlineData("", "INV-1")]
    [InlineData("R0001", "")]
    public void Borrow_EmptyInput_IsRejected(string reader, string inv)
    {
        using var env = new TestEnv();
        Assert.Throws<LibraryException>(() => env.Service.BorrowCopy(reader, inv));
    }

    [Fact]
    public void Borrow_InactiveReader_IsRejected()
    {
        using var env = new TestEnv();
        var r = env.AddReader();
        env.Service.UpdateReader(r.Id, r.ReaderCode, r.FullName, r.ClassName, false);
        env.AddBookWithCopies("INV-1");
        var ex = Assert.Throws<LibraryException>(() => env.Service.BorrowCopy("R0001", "INV-1"));
        Assert.Contains("неактивен", ex.Message);
    }

    [Fact]
    public void Borrow_FourthActiveLoan_IsRejected_ButThreeAreAllowed()
    {
        using var env = new TestEnv();
        env.AddReader();
        env.AddBookWithCopies("INV-1", "INV-2", "INV-3", "INV-4");

        env.Service.BorrowCopy("R0001", "INV-1");
        env.Service.BorrowCopy("R0001", "INV-2");
        env.Service.BorrowCopy("R0001", "INV-3");

        var ex = Assert.Throws<LibraryException>(() => env.Service.BorrowCopy("R0001", "INV-4"));
        Assert.Contains("максимум", ex.Message);
    }

    [Fact]
    public void Return_CompletesLoan_AndCopyBecomesAvailable()
    {
        using var env = new TestEnv();
        env.AddReader();
        var book = env.AddBookWithCopies("INV-1");
        env.Service.BorrowCopy("R0001", "INV-1");

        env.Now = env.Now.AddDays(3);
        var loan = env.Service.ReturnCopy("inv-1");

        Assert.Equal(env.Now.Date, loan.ReturnDate);
        Assert.Equal(CopyStatus.Available, env.Service.GetCopies(book.Id).Single().Status);
        Assert.Empty(env.Service.GetActiveLoanViews());
    }

    [Fact]
    public void Return_ThenBorrowAgain_Works()
    {
        using var env = new TestEnv();
        env.AddReader("R0001", "Първи");
        env.AddReader("R0002", "Втори");
        env.AddBookWithCopies("INV-1");

        env.Service.BorrowCopy("R0001", "INV-1");
        env.Service.ReturnCopy("INV-1");
        var second = env.Service.BorrowCopy("R0002", "INV-1");

        Assert.True(second.Id > 0);
        Assert.Single(env.Service.GetActiveLoanViews());
    }

    [Fact]
    public void Return_CopyThatIsNotLoaned_IsRejected()
    {
        using var env = new TestEnv();
        env.AddBookWithCopies("INV-1");
        var ex = Assert.Throws<LibraryException>(() => env.Service.ReturnCopy("INV-1"));
        Assert.Contains("не е зает", ex.Message);
    }

    [Fact]
    public void Return_UnknownCopy_IsRejected()
    {
        using var env = new TestEnv();
        Assert.Throws<LibraryException>(() => env.Service.ReturnCopy("MISSING"));
    }

    // ------------------------------------------------------------ просрочие

    [Fact]
    public void Overdue_OnDueDate_IsNotOverdue()
    {
        using var env = new TestEnv();
        env.AddReader();
        env.AddBookWithCopies("INV-1");
        var loan = env.Service.BorrowCopy("R0001", "INV-1");

        env.Now = loan.DueDate.AddHours(15); // самият краен ден
        Assert.Empty(env.Service.GetOverdueLoans());
    }

    [Fact]
    public void Overdue_DayAfterDueDate_IsOverdue_WithCorrectDays()
    {
        using var env = new TestEnv();
        env.AddReader();
        env.AddBookWithCopies("INV-1");
        var loan = env.Service.BorrowCopy("R0001", "INV-1");

        env.Now = loan.DueDate.AddDays(1);
        var overdue = env.Service.GetOverdueLoans().Single();
        Assert.Equal(1, overdue.DaysOverdue);

        env.Now = loan.DueDate.AddDays(10);
        Assert.Equal(10, env.Service.GetOverdueLoans().Single().DaysOverdue);
    }

    [Fact]
    public void Overdue_BlocksNewLoan_UntilReturned()
    {
        using var env = new TestEnv();
        env.AddReader();
        env.AddBookWithCopies("INV-1", "INV-2");
        var loan = env.Service.BorrowCopy("R0001", "INV-1");

        env.Now = loan.DueDate.AddDays(1);
        var ex = Assert.Throws<LibraryException>(() => env.Service.BorrowCopy("R0001", "INV-2"));
        Assert.Contains("просрочен", ex.Message);

        env.Service.ReturnCopy("INV-1");
        var again = env.Service.BorrowCopy("R0001", "INV-2"); // след връщането блокът пада
        Assert.True(again.Id > 0);
    }

    [Fact]
    public void Overdue_OfOneReader_DoesNotBlockAnotherReader()
    {
        using var env = new TestEnv();
        env.AddReader("R0001", "Първи");
        env.AddReader("R0002", "Втори");
        env.AddBookWithCopies("INV-1", "INV-2");
        var loan = env.Service.BorrowCopy("R0001", "INV-1");

        env.Now = loan.DueDate.AddDays(5);
        var other = env.Service.BorrowCopy("R0002", "INV-2");
        Assert.True(other.Id > 0);
    }

    [Fact]
    public void ActiveLoanViews_ContainReadableData()
    {
        using var env = new TestEnv();
        env.AddReader("R0001", "Мария Иванова");
        env.AddBookWithCopies("INV-1");
        env.Service.BorrowCopy("R0001", "INV-1");

        var view = env.Service.GetActiveLoanViews().Single();
        Assert.Equal("INV-1", view.InventoryNumber);
        Assert.Equal("Мария Иванова", view.ReaderName);
        Assert.Equal("В срок", view.StatusText);
    }
}
