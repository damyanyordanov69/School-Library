namespace SchoolLibrary.Core.Models;

/// <summary>Заглавие (библиографски запис). Физическите бройки са BookCopy.</summary>
public class Book
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Author { get; set; } = "";
    public string? Isbn { get; set; }
    public int? Year { get; set; }
}

public enum CopyStatus
{
    Available = 0,
    Loaned = 1
}

/// <summary>Физически екземпляр с уникален инвентарен номер.</summary>
public class BookCopy
{
    public int Id { get; set; }
    public int BookId { get; set; }
    public string InventoryNumber { get; set; } = "";
    public CopyStatus Status { get; set; } = CopyStatus.Available;

    public string StatusText => Status == CopyStatus.Available ? "Свободен" : "Зает";
}

public class Reader
{
    public int Id { get; set; }
    /// <summary>Уникален идентификатор на читателя (напр. номер на картата).</summary>
    public string ReaderCode { get; set; } = "";
    public string FullName { get; set; } = "";
    public string? ClassName { get; set; }
    public bool IsActive { get; set; } = true;
}

public class Loan
{
    public int Id { get; set; }
    public int BookCopyId { get; set; }
    public int ReaderId { get; set; }
    public DateTime LoanDate { get; set; }
    public DateTime DueDate { get; set; }
    public DateTime? ReturnDate { get; set; }

    public bool IsActive => ReturnDate == null;
}

/// <summary>Ред от резултата на търсенето: книга + наличност.</summary>
public class BookSearchResult
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Author { get; set; } = "";
    public string? Isbn { get; set; }
    public int? Year { get; set; }
    public int TotalCopies { get; set; }
    public int AvailableCopies { get; set; }
}

/// <summary>Удобен за показване активен заем.</summary>
public class LoanView
{
    public int LoanId { get; set; }
    public string InventoryNumber { get; set; } = "";
    public string BookTitle { get; set; } = "";
    public string ReaderCode { get; set; } = "";
    public string ReaderName { get; set; } = "";
    public DateTime LoanDate { get; set; }
    public DateTime DueDate { get; set; }
    public int DaysOverdue { get; set; }
    public bool IsOverdue => DaysOverdue > 0;
    public string StatusText => IsOverdue ? $"Просрочен ({DaysOverdue} дни)" : "В срок";
}
